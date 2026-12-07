# Level 1 Night Forest environment

## Open and play

Open `Assets/Scenes/Final Scenes/level1_prototype.unity` and enter Play Mode. The scene opens directly to the online room UI. One player selects **Create Room** and **Copy Code**. The other opens the same scene/build, enters the code and selects **Join Room**. The room uses the existing Unity Multiplayer Services Sessions and Relay configuration. In the Editor or a Development Build, **T** toggles Developer Lights and **Y** toggles Fox Vision A/B locally. Neither control adds a screen button. The original `Level1_DetailedPlayableGreybox.unity` remains the local split-screen baseline.

The standalone Windows x64 Development package is `Builds/TwoTails-Level1-NightForest-Windows-Development.zip`. Extract the whole archive and open `TwoTails.exe`. When testing two copies on one PC, launch them with separate `-authProfile nightforest_host` and `-authProfile nightforest_client` flags. The profile names only separate stored identities. Either copy can create the room. The build includes the final scene as its startup scene. The repository's default Windows build entry stays in place.

## Environment and source assets

The scene started as a copy of the saved playable greybox with its 73 blockout markers at repository baseline `a6a8b57`. Source geometry, collider and gameplay references were read in Unity. No standalone Level 1 blueprint JSON was found in the project. The [Level & Puzzle Design Handoff](https://app.notion.com/p/4240be84637f81ffa0c3d10663e843c9), art direction notes and supplied concept image guided placement and palette. For marker-to-object references, imported asset paths and substitutes, see `Level1_NightForest_AssetMap.txt`.

| Area | Scene treatment |
| --- | --- |
| E01 Sanctuary | Timber gatehouse, stone approach, amber lanterns and trees. The new scene starts at the authored Sanctuary spawn markers. |
| E02 Jump the Gap | Individually skinned jump stones, irregular rock beneath their walkable tops, deep ravine and water. |
| E03 Switch the Platform | Rock-sided stepping platforms, timber lift treatment, wooded islands and river accents. |
| E04 Seesaw Basin | Stained plank treatment on the existing seesaw, matching wooden crate shells, wheel dressing under the original moving rotor and a basin marker light. |
| E05 Bridge for Two | Timber bridge treatment follows the existing hinge. Exterior rock dressing frames the authored cave. |
| E06 Otter Pond | Repeated cedar logs are lashed into a ferry visual on the original mover. The pond surface is environmental art. The Otter route uses the existing ferry and collision. |
| E07 Pattern Match | Stone ribs frame the actual climbing face and keep the moving logs and symbols at their gameplay locations. |
| E08 Logging Overlook | Rail, lantern, felled stumps and stored logs below the viewpoint. |
| E09 Lead the Way | Cedar bark, canopy and branch silhouettes frame the existing vines, cable and trolley. |
| E10 Beaver Summit | Warm timber shelter, stacked cedar and summit vegetation. |

Source art comes from 19 imported models in the project's rock, tree and gameplay asset library under `Assets/Prefabs/Scenes`. A cedar-log assembly replaces the unavailable exact-name Otter rescue log. The waterwheel uses timber dressing on the existing rotor. Procedural water, foam and cascades provide water dressing where a dedicated asset did not fit. The panorama was generated for this scene. No source importers were changed.

## Editing and regeneration

- The scene's **Night Forest Environment** root contains the environment groups. They contain saved visuals without colliders. Moving gameplay-linked dressing stays under that object's existing transform.
- Generated meshes, materials and the night sky are saved in `Assets/Art/Level1NightForest`. UVs follow world scale. The builder extracts and welds source mesh boundary edges to extend selected cliff faces beneath the authored surfaces. This is mesh terrain, so it uses no TerrainData.
- Water and foam have their own saved materials. Adjust color and visibility there. `Level1WaterDrift` drives visual flow. The original river and pond gameplay volumes stay authoritative.
- Local light color, range and intensity are editable on the scene Light components. The scene's `PrototypeNightEnvironment` owns night visibility, the Fox sky and local keyboard diagnostics. The existing URP quality configuration was retained.
- The authoring code is under `Assets/Scripts/Level1/Editor`. The delivered scene is already built and configured. Use the saved scene for subsequent hand editing.

## Gameplay and rendering checks

- Unity 6000.6.8f1 loaded the saved scene in Play Mode. The initial local validation loaded both characters at the Sanctuary spawns. The saved online scene contained 1,418 objects, zero Missing Scripts, 52 serialized shared transforms and three authoritative rigidbodies.
- The online scene creates a real Relay room, reaches **Connected** after the local player connects and presents **Copy Code** and **Leave Room**. The Copy Code button wrote the current invite to the system clipboard in the Editor. The Host view had one active camera and no Developer Lights button. In a separate Editor Input System test, T changed Developer Lights from false to true and Y changed Fox Vision from true to false.
- The final Windows x64 Development build succeeded with zero errors. In two independent Windows players with separate profiles, Host created a room, copied the code, and the Client pasted it and joined. Both showed 2/2 with Fox on the Host, Monkey on the Client, and visibly different night ranges. Client Leave Room removed Monkey and returned Host to 1/2. Host Leave Room returned it to the room panel. This was a same-PC Relay test. A Windows keyboard press injected through window automation did not provide conclusive visual evidence of the toggle. Physical keyboard retest in the build remains open.
- An initial standalone test exposed a stripped runtime-only Unlit shader and repeated guide light errors. The final scene explicitly references a guide bulb material. The final two-player logs showed no recurrence. Unity did report existing greybox collision warnings, a disabled token NetworkTransform during spawn, and unrelated telemetry timeouts. Build used Unity 6000.6.8f1, URP 17.6.0, NGO 2.13.3, Transport 6.6.0 and Multiplayer Services 2.4.1.
- Unity render captures are saved under `Builds/Level1NightForestPreview`. They include the overview, area inspection views and a Fox/Monkey camera comparison.
- Both scenes have 254 serialized colliders. Comparing names, types, flags, transforms and box sizes showed only the two intended CharacterController spawn relocations. The environment adds zero colliders under its root. One Play Mode inventory counted about 623,000 scene triangles before view culling. GPU timing and frame-rate measurements remain pending.
- The original greybox's local split-screen path started with Fox on the left, Monkey on the right and one enabled AudioListener.
- An E04 controlled physics probe produced the same result in the saved source greybox and the Night Forest scene. Empty angle was 22.97°. Neither box reached the deck through the tested loading path, the seesaw tipped to -14°, and both automated side jumps landed below the target. This run did not verify E04 completion or the maximum reachable landing with two correctly placed crates. It differs from the earlier successful probe in `Level1_Seesaw_Balance.md`. Recheck the current greybox ramp and load placement before accepting the complete route.
- Complete a manual E01–E10 run covering lift travel, both Seesaw load cases, both crate returns through the bridge and waterwheel, Otter ferry arrival, Pattern Match, the vines and trolley, and the Beaver shelter. Check the 5 m fall rule, death volumes and checkpoint recovery. One test should move and reset a crate from the Client side, then rejoin so both views can be compared.
- Visual follow-up should focus on additional skyline and cliff silhouettes, river-edge foam, the shelter approach and inspection of vegetation and camera clearance along the entire route. Measure draw calls, CPU and GPU timings in a standalone build before tuning detail density.
