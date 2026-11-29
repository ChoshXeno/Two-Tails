# Tutorial Phase 1 playable graybox

Open `Assets/Scenes/Greybox/Level 0 (Tutorial)/Tutorial_PlayableGreybox.unity` and enter Play Mode. This uses the existing development SplitScreen setup. Fox uses WASD, mouse orbit and Space. Monkey uses arrows, numpad camera controls, Enter and 0 to interact. **Reset Phase 1** resets both players and the trunk.

The copy was saved from the latest live Tutorial scene with Save As Copy while the source had unsaved work. The source remained dirty. The copy retains its ProBuilder meshes and design annotations. The [source audit](Tutorial_Phase1_Marker_Audit.txt) records the source qualified IDs, GUIDs, transforms, notes, mesh bounds and collider types, including unregistered mesh objects. The Notion handoff was read and used for event order and visibility rules.

| Event | Source marker → gameplay object | Implemented in the copy |
| --- | --- | --- |
| 1 | Tutorial/Spawn/1 → P1 Fox; Tutorial/Spawn/2 → P2 Monkey | Used marker world pose and assigned by route proximity. Both start blank for role in the source. Route checkpoints 9–16 have role 2 but some notes say Fox; confirm this is Monkey's route. Checkpoints remain design metadata. Existing static log Colliders retained. |
| 2 | Tutorial/DarkZone/1–3 → DarkZone 1–3 under Dark Zones and Death Volumes | Reuses existing night shaders and animal behavior. Only a camera following a player in one of the authored volumes uses the night mask. Zone membership samples 1 m above the feet. The source directional light remains available outdoors. |
| 3 | Tutorial/ClimbableSurface/1 and /3 → same-named collision faces under Phase 1 Level Systems | Collider dimensions come from the plane marker and its scale. Existing Monkey attach and mantle drive landing anchors sampled against actual platform faces. Landing height is 7.87 m and 5.04 m respectively. /2 remains design-only. Center and 1–2 m front/back samples returned the lower pathway at 1.06 m or no floor; confirm its intended top surface and the connection between climbs. |
| 4 | Tutorial/PuzzlePlaceholder/1 → P01 Trunk Bridge, source Cylinder (1) as visual | A Monkey Interact near the log, facing it with clear sight, initiates a controlled slide and accelerating drop. A single BoxCollider follows the visual and remains stable at the seat. The seat is provisional, derived from the lower platforms and tested at (35.55, 2.94, -3.56). |
| Failure | Tutorial/DeathZone/1–2 → same-named trigger volumes | Local individual reset uses PrototypeMotor.ResetToSpawn. An unsettled trunk resets on a fall. A settled bridge remains available after individual respawn. WaterZone and vegetation remain design metadata. |

The orange/gray environmental geometry and route elevations were preserved. Near the provisional bridge centerline, platform renderer bounds end/start at approximately X 33.58 / 36.28 (a 2.70 m bounds gap). Bounds describe extents rather than a continuous usable edge. The source log mesh extends about 6.31 m along X. The playable root uses a 6.30 × 0.72 × 0.94 m BoxCollider; the original log's MeshCollider is disabled in the copy. Inspect the clearance during the animated slide/drop and the bridge approach in a normal run. No automatic geometry redesign is suggested until that playtest.

Inspector controls: `TutorialTrunkBridge` has Monkey, Drop Edge, Bridge Seat, Interact Distance (2 m), Slide Seconds (0.6), Drop Seconds (0.75). `TutorialPhaseOne` binds players, death volumes and trunk. `PrototypeClimbSurface` uses its Front and Landing, with collider dimensions determining the usable face. `PrototypeNightEnvironment` has Restrict Vision To Zones and the Dark Zones list. Existing Prototype scenes retain their whole-scene default.

## Observed Play Mode checks

- Opened the saved copy through the Editor play start override. Fox and Monkey each had a live Animator, grounded on separate spawn surfaces, and followed by the correct half-screen camera. Console error count was zero when sampled.
- The night system reported both spawns outside the dark zones and the sampled cave point inside. The test checked the zone decision and scene bindings. Rendered cave/exterior contrast and camera occlusion were not evaluated.
- Controlled calls using the actual controllers verified Fox rejected attachment and Monkey attached to surfaces 1 and 3. Driving the actual mantle step left Monkey within 0.01 m of each landing.
- A scripted valid Monkey interaction settled the trunk. Fox's CharacterController moved across at Z -3.56 from X 32.20 to X 38.20 with gravity steps, ending above the far platform. Reset restored the initial trunk pose and state, and DeathZone 2 returned Fox to Spawn 1.

## Pending acceptance

- Walk and jump both complete routes from the marked spawns. Confirm the intended role labels, camera clearance in all cave sections, and whether the second climb marker is required to get to the trunk from the starting route.
- Push the trunk during an uninterrupted keyboard playthrough. Confirm visual clearance along its slide and fall and cross the bridge again after **Reset Phase 1**. Check the fallback height reset and both marked Death Zones from normal movement.
- Verify divergent Fox/Monkey views when only one player is inside a Dark Zone. Full regression of the other Prototype scenes and touch input was not run.
- Online Tutorial is incomplete. The scene currently starts offline split screen. It does not instantiate the existing Network Session or replicate the new trunk/respawn rules. Host/Client compatibility, independent network cameras and synchronized solve/reset were not tested. The existing Prototype networking path is separate.
