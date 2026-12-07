# Vendor URP Shader Recovery

## Root cause

The current checkout has an uncommitted deletion of the original `Assets/Imported/Holotna` tree. The retained copy is `Assets/Imported/JapaneseStylized`. Its 14 `.mat` files referenced shader GUIDs that were not present in the project, so Unity resolved them as `Hidden/InternalErrorShader`. The vendor URP package itself was still present at `Assets/Imported/JapaneseStylized/Mountain/_URP/URP.unitypackage` and contained the original graphs.

## Recovery

The package's four factory graphs were restored at `Assets/Imported/JapaneseStylized/Mountain/Shaders` with their package GUIDs:

- `VegetationMultiColor.shadergraph`: leaves, bushes and flowers
- `VegetationSingleColor.shadergraph`: grass and trunks
- `PropMultiColor.shadergraph`: bridge
- `DetailWorldSpace.shadergraph`: rocks

Existing material assets were rebound to these graphs in place. Base/Albedo textures, material values, alpha clipping and prefab references were retained. No full-project Render Pipeline Converter run was performed. StylizedBoundaryFog, Spline River and Night Vision shaders were not changed.

## Evidence

Unity 6.6 / URP 17.6 resolved all 14 affected materials to the four factory graph shaders. ShaderUtil returned no compiler messages. Every current JapaneseStylized mountain prefab (15 prefabs, each with one LODGroup) had zero null or `Hidden/InternalErrorShader` renderer materials. The open `Assets/Scenes/Final Scenes/Level1_Final.unity` scene scan covered 493 renderers and found zero error-shader materials.

The original Holotna deletion remains untouched because it is an existing uncommitted user change. Manual rendered checks are still required for wind animation, visual parity, LOD transitions and mobile performance.
