# Stylized Spline River

## Production Editor menu

Daily tools are organized under **Tools > Two Tails**:

- **Blockout Toolkit** opens the existing Editor-only blockout window.
- **Environment > Create Spline River** creates an empty, selected river using the existing Spline River workflow. Draw the path with Unity's native Spline tools, then use the river Inspector to rebuild or bake it.
- **Environment > Create River Material Presets** creates the existing Calm Creek, Flowing River and River Rapids material assets when they do not already exist.
- **Build & Export > Build Android APK**, **Export iOS Project**, and **Build Windows** use enabled production scenes from Build Settings. Prototype, Archive, SampleScene and SplineRiverDemo paths are excluded. Android is forced to APK for the operation; the prior active target and Android bundle setting are restored afterward. iOS export produces an Xcode project folder only; signing and IPA creation still require macOS/Xcode.

The old prototype setup and demo-generation scripts remain in the repository for their underlying implementation, but their early-stage Tools menu registrations are hidden from daily production use. The prior GameObject river creation aliases remain available for compatibility.

## Mesh generation and creation workflow — 2026-12-07

The reported Rebuild failure was in the Editor path: `Rebuild Mesh` called `Generate`, but kept the result only in a Gizmo preview dictionary. It did not assign `MeshFilter.sharedMesh`; that preview was also skipped whenever a baked mesh was assigned. `Clear Generated Mesh` therefore exposed an empty MeshFilter that Rebuild could not refill. The old `Spline.Changed` comparison watched only Spline 0, and generation sampled only that spline.

Use **GameObject > Two Tails > Environment > Create Spline River**. The new object starts with an empty Spline Container, Spline River, MeshFilter, MeshRenderer, the default river material and Auto Rebuild on. Draw an open spline with at least two distinct knots using Unity's Spline Draw tool. The surface appears after the short Editor debounce. Moving, adding and deleting knots, including changing Y, updates the surface. **Rebuild Mesh** forces generation from the current knots. Geometry fields queue a rebuild; appearance fields update the renderer without rebuilding geometry.

Each valid open spline in the container produces a separate strip in one mesh. U runs across its width and V starts at zero and accumulates metres along that spline; no triangle connects separate splines. Spline 0 uses **Width Overrides**; Spline 1 and later use **Additional Spline Widths**. Zero width entries use Default Width. Scene View width handles currently edit only Spline 0; use the Inspector for additional splines. Closed splines are skipped.

The editable result is a transient, per-river mesh assigned to MeshFilter. **Clear Generated Mesh** removes that assignment without deleting an asset; **Rebuild Mesh** creates a fresh result. **Bake Mesh** writes a new unique asset, keeps its reference on Spline River, and assigns it to MeshFilter. Choosing an existing path creates a distinct numbered asset rather than overwriting it. After editing a baked river, the Inspector warns that the baked asset is outdated; bake again before a player build. At runtime a baked river always restores its `bakedMesh`; an unbaked river generates one in `SplineRiver.OnEnable` from the current open splines, so baking is recommended for build-time determinism but is no longer required for Play Mode. Runtime-generated meshes are non-persistent and destroyed with their river, preventing play-session asset leakage. Duplicate rivers regenerate separate editable meshes. The Demo's original `SplineRiverDemoMesh.asset` GUID is unchanged.

## Level 1 runtime rendering fix (2026-12-07)

`PrototypeNightEnvironment` previously replaced every `MeshRenderer` with a reduced `Level 1 runtime` material clone. That included `SplineRiver`, so the custom river shader and its MaterialPropertyBlock values (flow, waves, foam, reflection and transparency) were lost. River renderers are now excluded from that generic conversion; `SplineRiver.ApplyAppearance` remains the single owner of their shared material and per-river overrides. The river shader still includes `AnimalVisibility`/`AnimalFinish`, so the existing per-camera Fox and ordinary-animal night rules remain active.

## Runtime depth for intersection foam (2026-12-07)

The Android/Mobile URP asset deliberately has `m_RequireDepthTexture: 0`, while the Level 1 gameplay cameras were serialized as `Use Pipeline Settings`. The river shader therefore sampled an unavailable scene depth texture in Play Mode. `SplineRiver` now requests `CameraOverrideOption.On` only for cameras that render a river with intersection foam. It configures existing cameras once at startup and handles cameras created later (split-screen/network) through `OnWillRenderObject`; it does not add cameras or render passes. The demo's existing editor camera depth override remains intact. Edge foam continues to use the baked/runtime mesh UV0 and does not depend on scene depth.

Live Unity 6000.6.8f1 checks: an empty river gained 36 vertices/34 triangles after two knots; Auto Rebuild assigned 30 vertices after its debounce. Moving a knot to Y=2 produced mesh Y=2.03; adding and removing a knot changed counts 36→66→36. A second spline 20m away produced a combined 68-vertex/64-triangle mesh. Clear then Rebuild restored 36 vertices. Undo restored a changed endpoint from Y=3.03 to 0.03. A disposable bake stayed at Y=0.03 while its edited preview moved to Y=2.03, and a duplicate received a distinct mesh. A disposable baked scene reopened with its mesh; a saved edited preview automatically regenerated after reopening. The Demo retained its 152-vertex bake in Play Mode after its legacy reference was restored in memory. Compilation passed. Interactive Spline Draw dragging, Redo, rendered flow/foam comparisons, split screen and mobile performance were not tested in this pass.

## V3 material and lighting — 2026-12-07

The renderer assigned the shared material and then filled a MaterialPropertyBlock with every river appearance field. This is why edits to DefaultSplineRiver.mat did not change the existing demo river. The component now offers **Use Material Settings**, which clears that block and reads the shared asset, and **Override Per River**, which preserves the existing serialized river values and applies a per-renderer block. Existing rivers default to Override. Copy Settings from Material copies the current material properties into the component and activates Override. Reset Overrides switches to Use Material Settings. Mesh geometry and UVs are independent of the mode.

The original Bitgem graph exposes Glossiness and Metallic and samples a scrolling normal texture, with PBR surface shading. The river now uses the same waves_n texture in two river-UV layers. Its tangent-space normal drives a main-light specular term, a Fresnel rim, and optional environment-probe sampling. Wave Frequency scales normal-map density, Wave Strength changes the perturbed normal, Wave Animation Speed advances wave phases along V independently from downstream Flow Speed, and Wave Stretch changes the V/U texture ratio. Surface Pattern Scale retains the previous normal-detail multiplier. Smoothness controls highlight sharpness; Specular Intensity, Fresnel Strength and Power, and Environment Reflection Intensity control their named contributions. Reflection probes or skybox are sampled through URP's existing environment reflection path. There is no planar camera.

Three shared presets are in Assets/Shaders/Environment as CalmCreek.mat, FlowingRiver.mat and RiverRapids.mat. Use Material Settings to edit one preset and update its river users together. Use Override Per River for independent rivers. The DefaultSplineRiver.mat identity and user colors remain intact; its previously empty Wave Normal slot now references Bitgem's waves_n. A PropertyBlock can reduce SRP Batcher efficiency, so prefer Use Material Settings for many rivers with identical appearance. The effect uses three normal-texture reads plus a foam-noise read, scene depth for intersection foam, and one optional environment reflection lookup. Disable Environment Reflection Intensity and Intersection Foam on lower quality tiers if profiling calls for it.

Controlled Unity checks found that Use Material Settings clears the property block, Copy Settings restores independent flow, and the renderer retains the shared material. ShaderUtil reported zero shader messages. Live animation, lighting direction, rendered split-screen, mobile performance and subjective comparison remain to be accepted. The historical material self-parent error did not appear in this check; old Console history alone cannot establish its original source.

## Water refinement — 2026-12-07

The river shader now adapts Bitgem's imported waves_n normal texture, its two-scale normal blend and example-water-02 shallow/deep palette to river UV flow. Both normal layers follow V. The earlier sine-product crests caused small rice-shaped highlights. Its only foam term used distance to the U edge and could not detect objects. Bitgem WaterVolumeBase explicitly writes red vertex colors to selected tile edges; the river strip has no such color data. The imported graph also uses scene depth and screen color, plus position splits for its original planar sampling. The graph and original materials are retained.

New controls include Deep Water Color, Water Opacity (0.8), Surface Pattern Scale (1), Surface Pattern Intensity (0.4), Enable Intersection Foam, Foam Width (0.35 eye-space metres), Foam Animation Speed (0.4), Foam Softness (0.25), Enable River Edge Foam, Edge Foam Width (0.035 across U) and Edge Foam Intensity (0.35). Water Color is the shallow color. Existing Foam Scale controls texture noise frequency and Foam Intensity controls the overall foam contribution. Flow Speed is metres per second before UV tiling, and Reverse Flow negates it.

Intersection uses the opaque scene depth reconstructed to world space and compares eye-space depth against the water fragment. It updates during rendering, including moving opaque objects. Transparent objects that do not write depth cannot produce intersection foam. Screen-space distance varies with camera angle and may show shoreline bands over shallow beds. Disable Intersection Foam for low quality, and disable depth on that camera only when no other effect needs it. PC URP already requests depth. Mobile URP does not, so cameras rendering this effect must request depth using their URP camera settings. Only the demo camera received this override. No opaque texture requirement was added.

Observed validation includes a saved/reopened demo, successful direct camera render showing object and bank foam, and ShaderUtil reporting zero shader errors. The capture is Builds/RiverRefinement/final.png. The YouTube reference could not be accessed. Animated flow direction, moving-object foam disappearance, additional camera angles, live Play Mode, night-vision and independent split-screen rendering, mobile cost and subjective Bitgem parity remain pending. No three-way rendered comparison was completed.

The legacy **GameObject > Two Tails > Environment > Spline River** item remains as an alias. The existing Demo contains its original flat headwater, bend, narrowing, descent and lower reach. To locate or create it, use **Tools > Two Tails > Create Spline River Demo**.

| Inspector field | Effect |
| --- | --- |
| Default Width | Full width in metres. |
| Sampling Distance | Target spacing in metres, using the Bézier control polygon to estimate subdivisions. Start at 0.6–1 m for mobile. |
| Surface Offset | Vertical offset in metres for separating the water from the authored bed. |
| Auto Rebuild | Queues an Edit Mode preview after spline or Inspector edits settle. |
| Width Overrides | Width in knot order. Zero uses Default Width. Check this array after inserting or removing a knot. |
| Water Material | Shared river material. Use the included river shader for the appearance settings below. |
| Water Color / Foam Color | River surface and crest/bank colors. |
| Flow Speed / Reverse Flow | Metres per second and direction along the increasing path distance. |
| UV Tiling | Repetitions across the width and per metre downstream. |
| Foam Intensity / Foam Scale | Contrast and frequency of the procedural crest and bank patterns. |
| Show Flow Direction Gizmos | Shows the selected river's path, direction arrows, endpoint labels and width handles. |

**Reset Settings** restores defaults while retaining the spline and material.

The strip uses two vertices per sample and accumulates 3D distance for V. Each cross-section is horizontal in world space. Tight bends locally narrow the strip. Avoid self-crossing paths, vertical runs, abrupt reversals and radii narrower than the intended river. Width settings are positional rather than attached to permanent knot IDs. The system supports independent open splines on each container. Bake before entering Play Mode or building a player.

Bitgem's WaterVolume URP graph has UV inputs as well as Scene Color, Scene Depth and screen-position nodes. These inputs do not establish that its final flow follows river V on bends and slopes, and its screen sampling introduces extra render dependencies. The separate river shader animates procedural foam in mesh UVs and uses the existing per-camera animal visibility functions. It uses a single opaque pass without depth/opaque texture sampling or generated material instances. Profile fill cost on target mobile hardware with both viewports visible. Flow speed is uniform per river. A future waterfall can start at the downstream endpoint and use its tangent without changing river geometry or gameplay water volumes.
