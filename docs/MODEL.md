# Mournvale Safe Works

[Previews](#previews) · [Design](#design) · [Rig](#rig) · [Motion](#motion) · [Loading](#loading) · [Rebuild](#rebuild) · [Verification](#verification)

## Previews

[Closed](preview/closed.png) · [Open](preview/open.png) · [Dial at 1 m](preview/dial.png) · [Side and 1.80 m reference](preview/side.png) · [Flashlight](preview/flashlight.png)

![Closed cast-iron safe with the triangular index above zero](preview/closed.png)

## Design

Mournvale Safe Works is a fictional maker. The winged skull, serial 0013 and overdue estate papers hint at the fate of the last owner. Dark green enamel, a stepped crown, iron feet and chipped gold rules frame the brass controls. A matte black dial with pale numerals keeps the combination readable under a narrow light.

The hollow case has a burgundy lining, quilted back, one shelf, scattered dust, invoices and a wax-sealed letter. The three bolts and their connecting bar move with the door. Their tips are retracted so they clear the jamb without a sixth node.

The case measures 0.816 m across the raised panels, 0.988 m to the crown and 0.738 m deep at the crown. The closed assembly, including the lamp and controls, spans the following Unity coordinates in metres.

| Axis | Minimum | Maximum |
|---|---:|---:|
| X | −0.408 | 0.408 |
| Y | 0 | 1.084 |
| Z | −0.366 | 0.51064 |

The slab is 0.604 × 0.790 × 0.090 m (width, height, thickness). Leave room in front for the open door. Its free edge reaches approximately Z = 1.02 m from the floor origin during the swing.

## Rig

Use the following **local positions** in metres. All rest rotations are identity and all scales are one. BMV1 already stores each vertex relative to its own pivot. The hierarchy and pivot translations are supplied by the loader.

| Node | Parent | Blender XYZ | Unity XYZ | Triangles |
|---|---|---|---|---:|
| Body | Safe root | (0, 0, 0) | (0, 0, 0) | 4,082 |
| Door | Body | (−0.31, 0.40, 0.50) | (−0.31, 0.50, 0.40) | 3,124 |
| Dial | Door | (0.32, 0.05, 0.12) | (0.32, 0.12, 0.05) | 1,936 |
| Handle | Door | (0.48, 0.05, −0.12) | (0.48, −0.12, 0.05) | 1,132 |
| Lamp | Body | (0.28, 0.30, 1.02) | (0.28, 1.02, 0.30) | 196 |
| **Total** | | | | **10,470** |

Closed, the dial centre is (0.01, 0.45, 0.62) in Blender and (0.01, 0.62, 0.45) in Unity. The handle centre is (0.17, 0.45, 0.38) in Blender and (0.17, 0.38, 0.45) in Unity. The safe faces Blender +Y and Unity +Z. Looking directly at that face with up vertical, negative X is on the viewer’s right. The hinge uses the specified negative X coordinate, so it appears on the right in the front preview.

## Motion

- **Door** opens outward through **+105° about Blender Z** or **−105° about Unity local Y**. A point 0.612 m along the closed slab from the hinge lands at approximately (−0.4684, 0.5000, 0.9911) in Unity.
- **Dial** has 100 ticks at 3.6° intervals around a 0.160 m wheel. The fixed brass triangle belongs to Door. At rest 0 is at twelve o’clock and the printed values increase clockwise. Rotate the wheel counterclockwise to advance the number under the triangle. For value `n`, use +3.6° × n about Blender Y or −3.6° × n about Unity local Z. For example, −36° in Unity selects 10.
- **Handle** is a three-spoke wheel. The open preview uses +90° about Blender Y, equivalent to −90° about Unity local Z.
- **Lamp** contains only neutral grey glass. The brass cage and socket stay on Body. Tint the lamp independently with a property block or separate material. Emission, if wanted, is controlled at runtime.

Example Unity rotations for the three moving children, with `openFraction` and `turnFraction` in [0, 1] and `value` in [0, 99].

```csharp
door.localRotation = Quaternion.AngleAxis(-105f * openFraction, Vector3.up);
dial.localRotation = Quaternion.AngleAxis(-3.6f * value, Vector3.forward);
handle.localRotation = Quaternion.AngleAxis(-90f * turnFraction, Vector3.forward);
```

## Loading

Use the Casino Heist reader with resource stem `safe` and five nodes. Both files are gzip streams. All numeric fields use little-endian order.

- [safe_mesh.bin.gz](../assets/safe_mesh.bin.gz) starts with ASCII `BMV1` and an Int32 node count. Each node has an Int32 UTF-8 byte length, name bytes, Int32 vertex count and Int32 index count. Read eight Float32 values per vertex (position XYZ, normal XYZ, UV), followed by Int32 indices. Positions, normals and winding already use Unity conventions. Keep the supplied normals.
- [safe_atlas.bin.gz](../assets/safe_atlas.bin.gz) starts with ASCII `BMA1`, Int32 size 1024 and 1,048,576 sRGB RGB triples in bottom-up order. Expand to opaque RGBA and upload directly via `SetPixels32`. The atlas includes geometric ambient occlusion, six texels of edge padding and a dedicated dial field. Use mipmaps, trilinear filtering and low gloss (about 0.21). The Casino Heist settings of anisotropy 12 and mip bias −0.65 suit the lettering.

## Rebuild

Run from the SafeCracking folder in PowerShell. The existing Blender environment supplies Python 3.13, bpy 5.3.1 and NumPy. The painter can also find Pillow in the base Python installation. The lettering uses the Windows fonts `georgiab.ttf` and `arialbd.ttf`.

```powershell
$py = 'E:\Projects\_Tools\blender-venv\Scripts\python.exe'
New-Item -ItemType Directory -Force -Path .\_tmp | Out-Null
$prior = $env:TEMP, $env:TMP, $env:BLENDER_USER_RESOURCES
$env:TEMP = $env:TMP = (Resolve-Path .\_tmp).Path
$env:BLENDER_USER_RESOURCES = Join-Path $env:TEMP 'blender'
Push-Location .\_tmp
try {
    foreach ($script in 'bake.py', 'verify.py', 'render.py') {
        & $py -B "..\tools\blender\$script"
        if ($LASTEXITCODE -ne 0) { throw "$script failed" }
    }
} finally {
    Pop-Location
    $env:TEMP, $env:TMP, $env:BLENDER_USER_RESOURCES = $prior
}
```

[model.py](../tools/blender/model.py) creates the castings and rig in metres. [paint.py](../tools/blender/paint.py) lays out the artwork. [bake.py](../tools/blender/bake.py) traces local occlusion against the case and lock separately so the closed door leaves no shadow over the open interior. Large panels use sampled AO maps and smaller fittings use shaded swatches. [render.py](../tools/blender/render.py) reads the compressed exports. Pass `--only dial` for one view or `--draft` for half-size checks in `_tmp`.

## Verification

[verify.py](../tools/blender/verify.py) checks stream lengths, node order, counts, finite values, UV bounds, unit normals, winding, the 100 light runs around the dial and neutral glass. It checks the three moving meshes against Body at 1° intervals through the opening and both controls against Door at 3° intervals. All checks passed. The five previews are Cycles renders of the decoded files. The silhouette, lights and corridor are preview scenery. In-game material appearance, input and collisions remain to be checked in Unity.
