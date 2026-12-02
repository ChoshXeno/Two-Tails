# Level 1 Playtest Feedback Pass

For current elevator, trolley, bridge and Pattern Match settings, see the [Round 3 handoff](Level1_Playtest_Round3.md).

Source: December 2 Level 1 feedback in [Level & Puzzle Design Handoff](https://app.notion.com/p/4240be84637f81ffa0c3d10663e843c9) and the user's detailed implementation notes. The current scene was edited in place after capturing its unsaved state as a recovery copy at `Temp/Level1BeforeFeedback.unity`. No runtime user-selected geometry was copied from the older blueprint. No production prefabs were edited.

## Wiring

Use `Level1_DetailedPlayableGreybox` in Editor Play Mode. Local Fox uses E and Monkey uses 0. Scene marker prefix is `28c8b29765724df5a6389fd1cd55332e`. Numbers below are current scene sequences.

| Event | Current markers / controls | Main Inspector settings |
| --- | --- | --- |
| E03 | PuzzlePlaceholder/15 Fox stone switch, /16 Monkey elevator call. Geometry/37 and /38 bank bounds, /52 actual elevator, /53 existing suspension bridge. Four added islands and two separate E03 ropes. | Stones 1.5 m/s and 1.6 m/s², 2.4 m stroke. Elevator 2.5 m/s, 2 m/s². River stone and tree coordinates are in [Level1_River_Coordinates.csv](Level1_River_Coordinates.csv). Water plane reference is inferred at 0.55 m below the measured bank tops. |
| E04 | PuzzlePlaceholder/26 basin pivot. Existing walkable beam under Seesaw Pivot. | Fixed fulcrum, mass 8, local center of mass (0, −0.45, 0), inertia 90, angular damping 32, spring 48, limits −10° and 27°. Player weight and crate Rigidbody mass contribute torque only on physical contact with the beam. Crate target speed 2.6 → 3.35 m/s, response per contact 0.18 → 0.95 m/s, dynamic/static friction 0.04/0.08. |
| E04/E05 | PuzzlePlaceholder/27 waterwheel, existing low intake and high exit. | Continually rotates at −45°/s about local +X, opposite prior +100°/s (clockwise looking toward the axle from the +X side). One stable captive crate rides the visible guided pallet for 4 s, rising first and sliding to the upper apron, then becoming dynamic again. Pallet has no player collider. |
| E05 | PuzzlePlaceholder/17, /22, /23 for upper, near and far plates. Geometry/59 is the four-sided climb tree. | Three trigger-based stations, decorative plate tops no longer block crates. Two stations open bridge. Angular acceleration 48°/s², open limit 65°/s, close limit 5°/s. Nonzero angular velocity is retained on reversal. |
| E06 | Existing Otter/ferry, Geometry/69 shore. | 1.4 s of simultaneous Interact, 0.6 m release, both CharacterControllers must be aboard the deck to depart. Ferry 2 m/s and 1.4 m/s². A missing passenger before arrival causes recovery toward boarding. Otter uses existing push/idle Animator states. |
| E07 | PuzzlePlaceholder/20 low Triangle, /21 low Circle, /18 high Square. Three matching plates on Geometry/43 overlook. Start from Geometry/44, cliff Geometry/66. | Seven retractable logs **Triangle, Circle, Triangle, Square, Circle, Square, Triangle**. Move toward world −X to extend. Shared symbol groups, 2.6 s release delay, 2.6 m/s extension cap, 0.5 m/s retraction cap, 3 m/s². Rise of the higher consecutive generated steps is about 1.14 m. |
| E09 | PuzzlePlaceholder/19 Monkey call at far platform, Geometry/70 trolley; Geometry/48 and /49 boarding bounds. | 3.2 m/s, 1.8 m/s², automatic return after Fox is aboard. Only trolley alignment changed. |
| E10 | Existing Beaver at summit. | Either player can Interact within 2.4 m for one English dialogue. `BeaverInteractionComplete` is the future progression hook. No transition. |
| Lighting, fall, gravity | Moonlight on existing night environment, PuzzleZone/5–8. | Directional moon 0.075, existing editable color/rotation. Serialized view radius 2 m plus 3 m fade, unchanged. Five-metre rule tests actual landing in an authored volume, with strict greater-than threshold. CharacterController integrates gravity and free crates use Rigidbody gravity. Wheel cargo is kinematic during transfer. |

## Observed Play Mode results

- Saved working scene loaded with zero current Console errors when sampled. Both serialized movement speeds remained 6 m/s. All nine E02 landing transforms and all four current E09 vine transforms and lengths matched the backup.
- Fox input handler switched the field. Monkey elevator controller reached the upper stop with 0.005 m residual. A controlled trolley trip reached both stops within 0.009 m, detected Fox aboard, and carried him back. Boarding from the normal tree route was not performed.
- On the bridge, reversal retained positive velocity (5 → 4.04°/s in one step), then became negative after braking. Measured torque at 1 m and 4 m for a 2-unit load was 19.62 and 78.48 N·m. This verifies force math and bridge motion, not crate loading or seesaw puzzle solvability.
- Waterwheel stepped for 17 simulated seconds at −45°/s, over two revolutions. The crate entered kinematic cargo mode, unloaded exactly at the target and could be loaded again. These probes positioned the crate at intake; physical pushing and a second complete unloaded cycle still need playtest.
- Simulated keyboard inputs through the existing Input System. Solo Otter hold did not rescue, both held inputs did, one occupant did not depart and two did. A scripted ferry trip reached Geometry/69 within 0.009 m with both riders still within 0.58 m of deck center. Those tests preceded the final short release movement and animator adjustment. Beaver interaction set its test state and symbol sequence matched the specification.
- A spot inside the authored fall volume qualified; the Sanctuary spawn did not. Exactly 5.00 m was nonlethal and 5.01 m lethal in the threshold method. Real consecutive jumps and physical landings in and out of these volumes were not rerun this pass.
- The final river uses 31 stones and four islands. A planar AABB reach graph using 4.1 m edge allowance initially found an A-only ordinary-jump shortcut. Removing three A stones and changing two crossover stones to B eliminated that path in the model. The combined group route still connects if the two island-to-island vine transitions are included. This is a layout check, not a demonstrated swing or timing solution.
- A physical CharacterController and Rigidbody test pushed a crate onto far plate P3. Before adjusting contact, it moved only 0.19 m and activated zero plates. With the final response and friction, the same setup moved it 2.53 m and activated P3. This check covers the far plate approach, not loaded seesaw or bridge seams. The final Unity compile completed with no errors.

## User acceptance checklist

- Replay Jump the Gap and the unchanged E09 swings. In the river, cross from near bank via the left-hand route using both stone groups and a vine. Inspect alternative routes, land on each island, and have Fox ride down from the far suspension platform and join Monkey.
- Push both crates from their authored starts. Test all load thresholds, using one then two crates, the bevel and tail travel, pressure plates, repeatable intake and unloading, bridge crossings, and the whole return loop after a failed attempt. The fixed pivot and deck can still need clearance or balance tuning. Two-crate completion and absence of softlocks have not been proven.
- Attach to the tree from four faces and use the cave exit to the upper plate. Validate the corner transitions, landing on top and safe Monkey return.
- Time Actuation/retraction in both Pattern Match directions. Verify all jumps, seated collision on moving logs and final overlook landing. Check Otter's visual pose and getting on/off the ferry, including recovery with a missed rider.
- Check actual moonlit renders from both viewports and physical 5 m landings inside and outside puzzle areas. Test device input. Level 1 still uses a local split-screen scene and the new mechanisms have no independent NGO authority/replication. Host/Client results are unavailable.
