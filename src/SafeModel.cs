using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace SafeCracking
{
    /// <summary>
    /// Loads the baked safe (BMV1 meshes + BMA1 atlas, embedded) made in Blender, or builds a plain
    /// stand-in from primitives if the files are missing. Node pivots are in Unity metres from the
    /// safe's floor centre, front facing +Z.
    /// </summary>
    internal static class SafeModel
    {
        // Pivots (see docs/MODEL.md). Dial and Handle are relative to the Door pivot.
        internal static Vector3 DoorPivot = new Vector3(-.31f, .50f, .40f);
        internal static Vector3 DialPivot = new Vector3(.32f, .12f, .05f);
        internal static Vector3 HandlePivot = new Vector3(.48f, -.12f, .05f);
        internal static Vector3 LampPivot = new Vector3(.28f, 1.02f, .30f);
        /// <summary>Door yaw when fully open (negative swings the free edge out toward the front).</summary>
        internal const float DoorOpenYaw = -105f;
        /// <summary>Dial roll per number: reading R shows when the dial's local Z rotation is R * DialStep.</summary>
        internal const float DialStep = -3.6f;

        static readonly Dictionary<string, (Mesh mesh, Material mat)> Parts = new Dictionary<string, (Mesh, Material)>();
        static bool tried;
        static Shader shader;
        internal static bool Baked => Parts.Count > 0;

        internal static Shader Lit
        {
            get
            {
                if (shader) return shader;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shader = cube.GetComponent<Renderer>().sharedMaterial.shader;
                UnityEngine.Object.DestroyImmediate(cube);
                return shader;
            }
        }

        static BinaryReader Open(string key)
        {
            var stream = typeof(Plugin).Assembly.GetManifestResourceStream("SafeCracking." + key + ".bin.gz");
            return stream == null ? null : new BinaryReader(new GZipStream(stream, CompressionMode.Decompress));
        }

        static void Load()
        {
            if (tried) return;
            tried = true;
            try
            {
                using var atlas = Open("safe_atlas");
                using var r = Open("safe_mesh");
                if (atlas == null || r == null) { Plugin.Log.LogWarning("Baked safe model not embedded, using the stand-in."); return; }
                if (Encoding.ASCII.GetString(atlas.ReadBytes(4)) != "BMA1") throw new InvalidDataException("atlas");
                int size = atlas.ReadInt32();
                var pixels = new Color32[size * size];
                byte[] bytes = atlas.ReadBytes(pixels.Length * 3);
                for (int i = 0, j = 0; i < pixels.Length; i++) pixels[i] = new Color32(bytes[j++], bytes[j++], bytes[j++], 255);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "SafeAtlas", hideFlags = HideFlags.HideAndDontSave };
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 12;
                tex.mipMapBias = -.65f;
                tex.SetPixels32(pixels);
                tex.Apply(true, true);
                var mat = new Material(Lit) { mainTexture = tex, hideFlags = HideFlags.HideAndDontSave };
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .21f);
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMV1") throw new InvalidDataException("mesh");
                int nodes = r.ReadInt32();
                for (int g = 0; g < nodes; g++)
                {
                    string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int n = r.ReadInt32(), count = r.ReadInt32();
                    var pos = new Vector3[n]; var norms = new Vector3[n]; var uv = new Vector2[n]; var tris = new int[count];
                    Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int j = 0; j < n; j++) { pos[j] = V(); norms[j] = V(); uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                    for (int j = 0; j < count; j++) tris[j] = r.ReadInt32();
                    var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                    if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = pos; mesh.normals = norms; mesh.uv = uv; mesh.triangles = tris;
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    var m = mat;
                    if (name == "Dial" || name == "Handle")
                    {
                        m = new Material(mat) { hideFlags = HideFlags.HideAndDontSave };
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .55f);
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", .35f);
                    }
                    Parts[name] = (mesh, m);
                }
            }
            catch (Exception e)
            {
                Parts.Clear();
                Plugin.Log.LogError("Could not load the safe model, using the stand-in: " + e);
            }
        }

        /// <summary>Builds the visual nodes under <paramref name="root"/>. Returns Door, Dial, Handle, Lamp.</summary>
        internal static (Transform door, Transform dial, Transform handle, Renderer lamp) Build(Transform root)
        {
            Load();
            var body = Node("Body", root, Vector3.zero);
            var door = Node("Door", root, DoorPivot);
            var dial = Node("Dial", door, DialPivot);
            var handle = Node("Handle", door, HandlePivot);
            var lamp = Node("Lamp", root, LampPivot);
            if (!Baked)
            {
                var iron = Mat(new Color(.16f, .22f, .18f), .2f);
                var brass = Mat(new Color(.72f, .55f, .22f), .6f);
                Box(body, new Vector3(0, .55f, 0), new Vector3(.8f, .9f, .75f), iron);
                Box(body, new Vector3(0, .05f, 0), new Vector3(.7f, .1f, .65f), Mat(new Color(.08f, .08f, .08f), .1f));
                Box(door, new Vector3(.31f, 0, .02f), new Vector3(.62f, .8f, .07f), iron);
                Box(door, new Vector3(.32f, .23f, .06f), new Vector3(.025f, .03f, .01f), brass); // index mark
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Strip(d); d.transform.SetParent(dial, false);
                d.transform.localRotation = Quaternion.Euler(90, 0, 0);
                d.transform.localScale = new Vector3(.16f, .02f, .16f);
                d.GetComponent<Renderer>().sharedMaterial = brass;
                Box(dial, new Vector3(0, .065f, .022f), new Vector3(.012f, .03f, .006f), Mat(Color.black, .1f)); // zero mark
                Box(handle, Vector3.zero, new Vector3(.2f, .03f, .03f), brass);
                Box(handle, Vector3.zero, new Vector3(.03f, .2f, .03f), brass);
                var l = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Strip(l); l.transform.SetParent(lamp, false);
                l.transform.localScale = Vector3.one * .07f;
                l.GetComponent<Renderer>().sharedMaterial = Mat(Color.gray, .8f);
            }
            var lampRenderer = lamp.GetComponentInChildren<Renderer>();
            if (lampRenderer)
            {
                var m = new Material(lampRenderer.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                m.EnableKeyword("_EMISSION");
                lampRenderer.sharedMaterial = m;
            }
            return (door, dial, handle, lampRenderer);
        }

        static Transform Node(string key, Transform parent, Vector3 pivot)
        {
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivot;
            if (Parts.TryGetValue(key, out var p))
            {
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = p.mat;
            }
            return go.transform;
        }

        static Material Mat(Color c, float gloss)
        {
            var m = new Material(Lit) { color = c, hideFlags = HideFlags.HideAndDontSave };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            return m;
        }

        static void Strip(GameObject go) => UnityEngine.Object.Destroy(go.GetComponent<Collider>());

        static void Box(Transform parent, Vector3 at, Vector3 size, Material m)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Strip(b);
            b.transform.SetParent(parent, false);
            b.transform.localPosition = at;
            b.transform.localScale = size;
            b.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
