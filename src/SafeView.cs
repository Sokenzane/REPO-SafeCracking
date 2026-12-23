using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SafeCracking
{
    /// <summary>Marks the safe's colliders so the look check can find which safe it is.</summary>
    internal sealed class SafeTag : MonoBehaviour { public int Id; }

    /// <summary>Everything a player sees and hears of one safe. Built on every machine.</summary>
    internal sealed class SafeView
    {
        readonly GameObject root;
        readonly Transform door, dial, handle;
        readonly Renderer lamp;
        readonly AudioSource shot, loop, dialAudio;
        readonly Light alarm, glint, lampLight;
        readonly List<Transform> puffs = new List<Transform>();
        float open, shownDial, glintUntil;
        int lastNumber = -1;
        Effect playing = Effect.None;

        internal Transform Dial => dial;
        internal Vector3 DialPos => dial.position;
        internal Vector3 IndexPos => dial.position + door.up * .105f;
        internal float Reading { get; private set; }
        internal bool LocalControl;

        public SafeView(Safe s)
        {
            root = new GameObject("SafeCracking.Safe" + s.Id);
            root.transform.SetPositionAndRotation(s.Pos, s.Rot);
            (door, dial, handle, lamp) = SafeModel.Build(root.transform);

            // Solid case and door, on the Default layer like level props.
            var tag = root.AddComponent<SafeTag>(); tag.Id = s.Id;
            var body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0, .5f, -.02f); body.size = new Vector3(.8f, 1f, .72f);
            var doorBox = door.gameObject.AddComponent<BoxCollider>();
            doorBox.center = new Vector3(.30f, 0, -.04f); doorBox.size = new Vector3(.64f, .79f, .17f);
            door.gameObject.AddComponent<SafeTag>().Id = s.Id;
            var dialBox = dial.gameObject.AddComponent<BoxCollider>();
            dialBox.center = new Vector3(0, 0, .02f); dialBox.size = new Vector3(.2f, .2f, .05f);
            dial.gameObject.AddComponent<SafeTag>().Id = s.Id;
            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0, .5f, 0); obstacle.size = new Vector3(.9f, 1f, .85f);
            obstacle.carving = true;

            shot = Audio(root.transform, new Vector3(0, .6f, .4f), 2f, 30f);
            loop = Audio(root.transform, new Vector3(0, 1f, .3f), 3f, 40f);
            loop.loop = true;
            dialAudio = Audio(dial, Vector3.zero, .5f, 8f);

            alarm = MakeLight(root.transform, new Vector3(0, 1.4f, .5f), new Color(1f, .08f, .05f), 0, 9f);
            lampLight = MakeLight(lamp ? lamp.transform : root.transform, Vector3.zero, Color.white, 0, 1.2f);
            glint = MakeLight(door, Vector3.zero, new Color(1f, .78f, .35f), 0, .5f);
        }

        static AudioSource Audio(Transform parent, Vector3 at, float min, float max)
        {
            var go = new GameObject("Sound");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var a = go.AddComponent<AudioSource>();
            a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = min; a.maxDistance = max;
            a.playOnAwake = false; a.dopplerLevel = 0;
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) a.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup;
            return a;
        }

        static Light MakeLight(Transform parent, Vector3 at, Color c, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            l.enabled = false;
            return l;
        }

        static float Vol => ModConfig.Volume.Value;

        public void Play(Cue cue)
        {
            switch (cue)
            {
                case Cue.Clonk: shot.pitch = Random.Range(.92f, 1.05f); shot.PlayOneShot(Sfx.Clonk, 1f * Vol); break;
                case Cue.Bolt: shot.pitch = 1; shot.PlayOneShot(Sfx.Bolt, .9f * Vol); break;
                case Cue.Open: shot.pitch = 1; shot.PlayOneShot(Sfx.Bolt, 1f * Vol); shot.PlayOneShot(Sfx.Creak, .8f * Vol); break;
                case Cue.Rattle: dialAudio.pitch = Random.Range(.9f, 1.1f); dialAudio.PlayOneShot(Sfx.Rattle, .8f * Vol); break;
                case Cue.Groan:
                    shot.pitch = Random.Range(.48f, .6f); shot.PlayOneShot(Sfx.Creak, 1f * Vol);
                    dialAudio.pitch = Random.Range(.6f, .7f); dialAudio.PlayOneShot(Sfx.Rattle, .6f * Vol); break;
            }
        }

        /// <summary>Local cracker: turns the dial and plays the tick for each number passed.</summary>
        public void SetDial(float reading, bool tick)
        {
            Reading = Mathf.Repeat(reading, 100f);
            shownDial = Reading;
            if (tick) Tick();
        }

        void Tick()
        {
            dialAudio.pitch = Random.Range(.95f, 1.08f);
            dialAudio.PlayOneShot(Sfx.Tick, .7f * Vol);
        }

        public void Click()
        {
            dialAudio.pitch = Random.Range(.97f, 1.03f);
            dialAudio.PlayOneShot(Sfx.Click, .9f * Vol);
            if (ModConfig.VisualCue.Value) glintUntil = Time.time + .18f;
        }

        public void Tick(Safe s)
        {
            if (!root) return;
            // Door and handle.
            float target = s.Open ? 1 : 0;
            open = Mathf.MoveTowards(open, target, Time.deltaTime / (s.Open ? 1.4f : .3f));
            float e = open * open * (3 - 2 * open);
            float handleTurn = Mathf.Clamp01(open * 4f);
            door.localRotation = Quaternion.Euler(0, SafeModel.DoorOpenYaw * Mathf.Clamp01((e - .15f) / .85f), 0);
            handle.localRotation = Quaternion.Euler(0, 0, -90f * handleTurn);

            // Dial: local control, or follow the player cracking it.
            if (!LocalControl && s.Cracker != 0 && !s.Open)
            {
                float diff = Mathf.DeltaAngle(shownDial * 3.6f, s.RemoteDial * 3.6f) / 3.6f;
                shownDial = Mathf.Repeat(shownDial + diff * Mathf.Min(1, Time.deltaTime * 12f), 100f);
                int n = Mathf.RoundToInt(shownDial) % 100;
                if (n != lastNumber && lastNumber >= 0) Tick();
                lastNumber = n;
                Reading = shownDial;
            }
            dial.localRotation = Quaternion.Euler(0, 0, shownDial * SafeModel.DialStep);
            glint.enabled = Time.time < glintUntil;
            if (glint.enabled) { glint.transform.position = IndexPos + door.forward * .03f; glint.intensity = 2.2f; }

            // Lamp: dim amber idle, bright amber while someone works it, green open, red alarm.
            bool alarmOn = s.Effect == Effect.Alarm && Net.Clock < s.EffectEnd;
            Color c = s.Open ? new Color(.25f, 1f, .35f) : s.Cracker != 0 ? new Color(1f, .62f, .15f) : new Color(.5f, .32f, .1f);
            float glow = s.Open ? 1.4f : s.Cracker != 0 ? 1.2f : .35f;
            if (alarmOn) { bool on = (Time.time * 3f) % 1f < .5f; c = new Color(1f, .1f, .06f); glow = on ? 2.5f : .2f; }
            if (lamp)
            {
                var m = lamp.sharedMaterial;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * glow);
            }
            lampLight.enabled = glow > .3f;
            lampLight.color = c; lampLight.intensity = glow * .6f;
            alarm.enabled = alarmOn && (Time.time * 3f) % 1f < .5f;
            alarm.intensity = 3.5f;

            // Looping effect sound and gas.
            var effect = Net.Clock < s.EffectEnd ? s.Effect : Effect.None;
            if (effect != playing)
            {
                playing = effect;
                loop.Stop();
                if (effect == Effect.Alarm) { loop.clip = Sfx.Siren; loop.volume = .9f * Vol; loop.Play(); }
                if (effect == Effect.Gas) { loop.clip = Sfx.Hiss; loop.volume = .8f * Vol; loop.Play(); }
                if (effect == Effect.Gas && puffs.Count == 0) MakeGas();
            }
            Gas(s, effect == Effect.Gas);
        }

        void MakeGas()
        {
            var shader = Shader.Find("Sprites/Default") ?? SafeModel.Lit;
            var mat = new Material(shader) { color = new Color(.45f, .95f, .25f, .35f), hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < 14; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(p.GetComponent<Collider>());
                p.GetComponent<Renderer>().sharedMaterial = mat;
                p.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.transform.SetParent(root.transform, false);
                p.SetActive(false);
                puffs.Add(p.transform);
            }
        }

        void Gas(Safe s, bool on)
        {
            for (int i = 0; i < puffs.Count; i++)
            {
                var p = puffs[i];
                p.gameObject.SetActive(on);
                if (!on) continue;
                float t = Time.time * .6f + i * .37f;
                float r = .3f + (t % 1f) * 1.6f;
                float a = i * 2.4f + Time.time * .3f;
                p.localPosition = new Vector3(Mathf.Cos(a) * r * .9f, .2f + (t % 1f) * 1.3f, 1.0f + Mathf.Sin(a) * r * .7f);
                p.localScale = Vector3.one * (.45f + (t % 1f) * .9f);
            }
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root);
        }
    }
}
