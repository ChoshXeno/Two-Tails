# Stylized Spline River

## Water refinement — 2026-12-07

The river shader now adapts Bitgem's imported waves_n normal texture, its two-scale normal blend and example-water-02 shallow/deep palette to river UV flow. Both normal layers follow V. The earlier sine-product crests caused small rice-shaped highlights. Its only foam term used distance to the U edge and could not detect objects. Bitgem WaterVolumeBase explicitly writes red vertex colors to selected tile edges; the river strip has no such color data. The imported graph also uses scene depth and screen color, plus position splits for its original planar sampling. The graph and original materials are retained.

New controls include Deep Water Color, Water Opacity (0.8), Surface Pattern Scale (1), Surface Pattern Intensity (0.4), Enable Intersection Foam, Foam Width (0.35 eye-space metres), Foam Animation Speed (0.4), Foam Softness (0.25), Enable River Edge Foam, Edge Foam Width (0.035 across U) and Edge Foam Intensity (0.35). Water Color is the shallow color. Existing Foam Scale controls texture noise frequency and Foam Intensity controls the overall foam contribution. Flow Speed is metres per second before UV tiling, and Reverse Flow negates it.

Intersection uses the opaque scene depth reconstructed to world space and compares eye-space depth against the water fragment. It updates during rendering, including moving opaque objects. Transparent objects that do not write depth cannot produce intersection foam. Screen-space distance varies with camera angle and may show shoreline bands over shallow beds. Disable Intersection Foam for low quality, and disable depth on that camera only when no other effect needs it. PC URP already requests depth. Mobile URP does not, so cameras rendering this effect must request depth using their URP camera settings. Only the demo camera received this override. No opaque texture requirement was added.

Observed validation includes a saved/reopened demo, successful direct camera render showing object and bank foam, and ShaderUtil reporting zero shader errors. The capture is Builds/RiverRefinement/final.png. The YouTube reference could not be accessed. Animated flow direction, moving-object foam disappearance, additional camera angles, live Play Mode, night-vision and independent split-screen rendering, mobile cost and subjective Bitgem parity remain pending. No three-way rendered comparison was completed.

Use **GameObject > Two Tails > Environment > Spline River**. Select its Spline Container and use Unity's spline tools to add, move or remove knots. Use the river component's numbered Width Overrides or drag its width handles in the Scene View. The default path includes a flat headwater, bend, narrowing, descent and a lower flat reach. To create or locate the isolated demo, use **Tools > Two Tails > Create Spline River Demo**.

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

**Rebuild Mesh** refreshes the transient preview. **Bake Mesh** saves the geometry and assigns the asset to the MeshFilter. Choose the same assigned asset when rebaking to retain its GUID. A baked surface remains visible until rebaked. **Clear Generated Mesh** clears the preview and assigned reference without deleting the asset. **Reset Settings** restores defaults while retaining the spline and material.

The strip uses two vertices per sample and accumulates 3D distance for V. Each cross-section is horizontal in world space. Tight bends locally narrow the strip. Avoid self-crossing paths, vertical runs, abrupt reversals and radii narrower than the intended river. Width settings are positional rather than attached to permanent knot IDs. The system uses the first open spline on each container. Bake before entering Play Mode or building a player.

Bitgem's WaterVolume URP graph has UV inputs as well as Scene Color, Scene Depth and screen-position nodes. These inputs do not establish that its final flow follows river V on bends and slopes, and its screen sampling introduces extra render dependencies. The separate river shader animates procedural foam in mesh UVs and uses the existing per-camera animal visibility functions. It uses a single opaque pass without depth/opaque texture sampling or generated material instances. Profile fill cost on target mobile hardware with both viewports visible. Flow speed is uniform per river. A future waterfall can start at the downstream endpoint and use its tangent without changing river geometry or gameplay water volumes.
