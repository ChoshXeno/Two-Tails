# Level 1 Night Forest detailed graybox

For the current scene after the December 2 playtest, see [Playtest Feedback Pass](Level1_Playtest_Feedback.md). Its marker mapping, motion and fall rules supersede the initial assembly described below.

Open `Assets/Scenes/Greybox/Level 1 (Night Level)/Level1_DetailedPlayableGreybox.unity` and press Play in the Editor. The scene uses the project’s development-only local split-screen entry. Fox uses WASD, E and Space. Monkey uses arrows, 0 and Enter, with the existing swing and camera inputs. The test HUD includes **Reset Crate Puzzle**.

Source inputs were the clean saved Level1_Greybox, schema 2 `Level1_Greybox.blueprint.json` from the reference pack, and the [Level & Puzzle Design Handoff](https://app.notion.com/p/4240be84637f81ffa0c3d10663e843c9), v1.0 dated 2026-12-02. The playable copy was saved through Unity Editor APIs. Existing meshes and elevations were retained, with the platform, collision, and moving-object additions described below. Event IDs were written onto matching marker metadata in the copy.

| Event | Source marker IDs (Forest prefix) | Playable pass and open checks |
| --- | --- | --- |
| E01 | Spawn/1–2, RouteCheckpoint/1, Geometry/1 | Original spawn positions, provisional facing toward the descent, existing local cameras and night shader, warm point lamps near Sanctuary. Check fade as both leave the light. |
| E02 | PuzzleZone/1, Geometry/1 and /3 | Nine offset descending pads between authored cliffs. The first jump was reproduced with the actual controller. Remaining pads and cliff-to-pad and pad-to-bank launches need a continuous run. |
| E03 | PuzzleZone/2, PuzzlePlaceholder/1–2, ClimbableSurface/1, Geometry/4–11 | Added a Fox spiral route, Monkey climb face, alternating river stones and an initial lift return. The river uses a stepping-stone path. Intended scattered tree islands and river rope weave, and the connected Fox reunion route are incomplete. |
| E04 | PuzzlePlaceholder/3–4, Geometry/12–15 | Added a tilting beam at the authored seesaw location with distinct intermediate and high targets, and a loose first crate at its marker. The moving beam is a controlled approximation. Its axis and pivot height are adjustable in the copy. |
| E05 | PuzzlePlaceholder/5–9, Geometry/13, /16–21, WaterZone/2–4 | Upper, near and far plates. Bridge lowers with any two occupied and rises slowly after release. Added tree face, passage decking, loading apron and a crate-only trajectory from wheel intake to near bank. The wheel has no physical carrier for a player. The upper plate approach, continuous box movement across deck seams, and Monkey return still need a full playtest. |
| E06 | EventTrigger/1, WaterZone/1 and /5, Geometry/15 | Existing Otter visual, both players in the rescue area and two inputs within 2 s, then both board the same moving float for the far-bank trip. The underlying pond platform is preserved. Boarding, release and unintended walk-around routes are unverified. |
| E07 | PuzzleZone/3, PuzzlePlaceholder/10, /12–13, ClimbableSurface/3, Geometry/22, /24–26, /30 | Two three-symbol control sets and seven moving steps. Repeat symbols share control groups. Provisional group placements and the reverse-role route need clearance and timing validation. |
| E08 | Geometry/28–29 | The existing logging overlook is marked and preserved. Vista framing still needs visual acceptance. |
| E09 | PuzzleZone/4, PuzzlePlaceholder/14, Geometry/31–34 | Spiral canopy approach, six offset swing anchors using the existing rope component, and trolley call and return when Fox boards. Real release trajectories and both boarding edges are unverified. |
| E10 | RouteCheckpoint/2, Geometry/35 | Beaver visual and a two-player summit completion check after Otter rescue. Sanctuary transfer and progression save are not implemented. |

The provisional graybox adds walkable surfaces and moving objects only in the copy. The source geometry is left unchanged on disk. The rough seesaw visual, near/far plate cubes, crate cubes and wheel placeholder are hidden where replaced by functional graybox objects. The bridge mesh retains its shape and is reparented to a far-bank hinge. RouteCheckpoint and Respawn objects are retained as design data. Mechanism landing names and the mapping above identify the current routes. Authored level checkpoints have not been wired. Fall recovery uses the existing player spawn reset.

## Play Mode evidence

- Unity compiled the scene and scripts with no errors when tested. The saved copy entered Play Mode with Fox at approximately (-1.73, 16.12, 1.67) and Monkey at (1.72, 16.12, 1.67). The sampled frame was 2, so spawn grounding and interactive split-screen movement were not independently established. Current Console had zero errors when sampled.
- A scripted probe of the running physics/controller drove the first E02 pad-to-pad jump with speed 4 m/s, jump height 1.2 m and gravity 24 m/s². It landed at (-9.58, 13.82, -19.15). The nominal same-height horizontal range is about 2.53 m. The first-step result is stronger evidence than the nominal range alone. Full route jump coverage remains open.
- A six-metre drop with the real CharacterController landed and triggered the existing spawn reset. Threshold checks passed at 4.99, 5.00 and 5.01 m, with only the last treated as lethal.
- The E04/E05 probe positioned actors and crates and stepped the actual rule component. Observed plate counts were 2 for P1+P2, 1 after leaving P2, 2 after using crate 2 on P3, then 2 with crate 1 on P2 while crate 2 was removed. Crate 1 was kinematic and collision-free during transport and arrived at (-12.40, 12.65, -156.80). Tail count reached two, and the reset method was called. These checks used controlled positioning, so they do not establish complete physical crate retrieval or absence of softlocks.

## User acceptance checklist

- Start both players, leave Sanctuary, compare visibility, jump all E02 landings, then confirm the failed landing recovery.
- Run the complete river timing and reunion. Confirm intended tree access, where swinging is needed, and the lift endpoints.
- Walk E04 with a player on the tail, then with one crate. Lower the E05 bridge using P1+P2 and time the crossing. Recover crate 2 to P3, retrieve crate 1 via the nearby wheel, replace P2 occupancy, then physically return both to the seesaw. Try a missed crate, falls, late pickup and Reset. Confirm that the waterwheel never carries a player and agree on Monkey’s safe return from P1.
- Complete the Otter push and ferry, Pattern Match in both roles, the vista, swing transfers, trolley boarding and summit together. Check natural camera clearance and retained gaps.
- Online setup and authoritative synchronization for Level 1 are not implemented. Host/Client, device input, player builds and the Sanctuary return remain unverified.
