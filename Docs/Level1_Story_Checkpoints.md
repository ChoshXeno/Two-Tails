# Level 1 dialogue, ending, and checkpoints

`Level1_Final` contains the split-screen scene integration. `Level1_Final_Online` is a separate scene using the existing Sessions and Relay entry, with both actors simulated on the host. In both scenes, select **Level 1 Story** to inspect the runtime event areas, checkpoint assignments, and Beaver ending settings. The original Blockout Markers are the authoring reference. The runtime copies use scene-saved box colliders and have no dependency on the Editor-only marker component.

## Dialogue bindings

| Marker | Sequence | Condition |
| --- | --- | --- |
| 9 | E02_01_JourneyStart | First player enters while leaving the starting area. |
| 10 | E02_02_RavineApproach | First player enters the ravine approach. |
| 11 | E03_01_RavineCleared | Both unique actors have entered beyond the ravine. |
| 12 | E03_02_RiverApproach | Either player enters. |
| 13 | E03_03_RiverBank | Either player enters. |
| 14 | E03_04_FirstStoneSwap | Fox operates the stone lever and the stones settle in a changed switch state. The marker volume cannot play this line. |
| 15 | E03_05_MonkeyCrossedRiver | Monkey enters the far bank area. |
| 16 | E04_01_SeesawIntroduction | Either player enters. |
| 17 | E04_02_FirstAnimalReachedPlatform and E04_03_SeesawCleared | First unique arrival sets the dynamic speaker. The other actor's arrival queues phase two even after the first has left. Same-frame arrivals are processed in seat order. |
| 18 | E04_04_GiantPineTree | Monkey enters the area. |
| 19 | E04_05_PressurePlateDiscovery | Either player enters. |
| Gameplay | E04_06_BridgeFirstActivated | Two plates are active and the bridge reaches its lowered angle. |
| 20 | E04_07_CrateHint | Fox enters the far bridge area. |
| 21 | E05_01_PondNoise | Either player enters the pond approach. |
| 22 | E06_01_OtterRescued | The two-player rescue hold completes in the existing Otter flow. |
| 23 | E06_02_OtterTransportCompleted | The ferry reaches its destination with both actors aboard. |
| 24 | E08_01_LoggingDiscovery | Either player enters the logging overlook. |
| 25 | E09_01_VineCrossing | Either player enters the vine approach. |
| 26 | E09_02_LeverDiscovery | Monkey enters the far lever area. |
| 27 | E10_01_BeaverFound | Both active, non-recovering actors are concurrently at **Both Players at Beaver Summit**. The existing summit volume is used because marker 27 is about 7 m before it. Marker 27's original bounds are retained on the approach. |

Pattern Cliff has no dialogue. The text in `Level1DialogueLines.cs` is copied from the supplied brief. The active line and its typewriter progress are independent of queued triggers, checkpoints, and deaths. Accepted IDs are recorded at enqueue time. A full scene restart clears the run state.

Interact advances the shared panel with **E** for local Fox and **0** for local Monkey. Gameplay has priority when a lever, crate pull, rope, or rescue interaction is available, so step out of the interaction range to advance the dialogue if needed. The online scene uses the existing Interact action and touch control. The host owns the queue and ready state. Clients receive the line, speaker assignment, and ending phase and submit presses stamped with the displayed revision.

## Checkpoints

Players activate only their own checkpoint. Progress only advances, and the checkpoint system uses the existing motor's warp and recovery path. Death does not clear dialogue or reset puzzle progress. Before an eligible checkpoint, the existing start-spawn behavior remains in use.

| Checkpoint | Marker | Eligible players | Fox anchor | Monkey anchor |
| --- | --- | --- | --- | --- |
| CP01 | 10 | Both | (-1.26, 21.32, -10.60) | (0.09, 21.35, -10.15) |
| CP02_Fox | 12 | Fox | (-27.21, 4.76, -46.88) | |
| CP02_Monkey | 13 | Monkey | | (-24.32, 4.52, -56.24) |
| CP03 | 19 | Both | (-6.03, 12.73, -197.37) | (-5.57, 12.73, -195.63) |
| CP04 | 21 | Both | (6.46, 15.67, -149.90) | (8.24, 16.02, -150.14) |
| CP05 | 23 | Both, after ferry completion | (29.59, 16.06, -166.36) | (31.37, 16.06, -166.60) |
| CP06 | 24 | Both | (36.43, 25.91, -136.36) | (38.23, 25.91, -136.34) |
| CP07 | 25 | Both | (46.43, 40.91, -152.91) | (48.23, 40.91, -152.89) |

Move or rotate the anchors under **Level 1 Story → Checkpoints** to tune respawns. The **Bind Dialogue and Checkpoints** Editor action updates the runtime box bounds and preserves existing anchor poses. Its initial placement checks ground slope, foot support, capsule clearance, death zones, and moving geometry. Select **Level 1 Story** to see the area and facing gizmos. Full puzzle continuation from each anchor still needs a route playthrough.

## Ending and return

Under **Level 1 Story → Beaver Ending**, move **Cinematic Shot Anchor** and **Beaver Look-at** to frame the shot. On the **Level1Story** Inspector, adjust **Transition Duration**, **Dialogue Start Delay**, **Camera Easing**, **Camera Offset**, and optional **Cinematic Fov**. The camera retains collision checks and restores the normal orbit and lighting policy after the ending. The close-of-dialogue input leaves both players unready. Each seat toggles independently, and both ready states start a single fade and return.

The repository contains the Level 1 Sanctuary starting area and a Sanctuary blockout profile. It does not contain a dedicated playable Sanctuary scene or a level-completion save system to bind to. The fade returns both actors to the authored Sanctuary starting area in the current scene, so the existing session and rescued/puzzle state remain in memory. Separate-scene loading and persistent animal unlocks are pending project assets and rules.

## Implementation

- `Level1Story.cs` and `Level1DialogueLines.cs` contain the run state, queue, completion UI, and authored dialogue.
- `Level1Traversal.cs` reports settled stone swaps and successful rescue/ferry milestones. `Level1CrateLoop.cs` reports the first fully lowered bridge.
- `Level1OnlinePlay.cs` synchronizes dialogue and ending state via NGO. The host validates input seat and revision. The client acknowledges its camera transition.
- `PrototypeLocalInput.cs`, `PrototypeMotor.cs`, `PrototypeFollowCamera.cs`, and `PrototypeNightEnvironment.cs` bridge existing interaction, respawn, camera, and visibility systems.
- `BindLevel1Story.cs`, `Level1StoryInspector.cs`, and `ConfigureNightForestOnline.cs` provide scene wiring and Inspector diagnostics. The saved scenes include two completion portrait assets from the existing character prefabs.

## Acceptance evidence

| Check | Result | Scope |
| --- | --- | --- |
| Runtime scene binding | PASS | All 19 authoring boxes copied, 14 eligible checkpoints assigned anchors, original marker objects kept in place. |
| FIFO and duplicate suppression | PASS | Controlled split-screen Play Mode probe retained the active sequence and started queued lines in order. Duplicate enqueue was ignored. |
| Marker 17 | PASS | Both arrival orders, same actor repeats, remembered first arrival, and same-frame two-actor occupancy checked through the runtime phase handler. A collider-count probe and a full seesaw traversal are pending. |
| Stone and bridge gameplay state | PASS | Nearness alone did not trigger the stone line. Actual switch movement reached its target and queued the line. The bridge state did not trigger with one plate and did trigger at the lowered angle with two. |
| Checkpoint respawns | PASS | Actual actor warps, activation, and death recovery checked for CP01, CP02 Fox, CP02 Monkey, CP03, CP04, CP06, and CP07. |
| Ferry and CP05 gate | PASS | Both actor checkpoints were rejected before transport. In a controlled ferry destination test, both aboard set completion and both anchors activated. A normal boarding-to-disembark playthrough is pending. |
| Local ending | PASS | Single actor and departure cancellation, queue drain, two cinematic cameras, stale advance rejection, final line with zero ready, per-seat toggle through the local input callbacks, fade, and same-scene Sanctuary return verified with Play Mode probes. Visually reviewed the dialogue and completion UI. |
| Background keyboard injection | FAIL | Injected keyboard events were not delivered while the Editor lacked Game view focus. The local readiness state machine was tested through its input handler. Physical keyboard acceptance is pending. |
| Online host smoke test | PASS | The saved online scene started a loopback host and bound its story controller to the scene actor. |
| Online client and two-player network acceptance | NOT TESTED | Independent client, simultaneous host/client Interact, ready synchronization, disconnect, and Relay were not verified. |
| Full Level 1 route, softlocks, build, and mobile | NOT TESTED | No complete uninterrupted playthrough, shipped build, or physical-device test ran. |
