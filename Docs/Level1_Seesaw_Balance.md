# E04 seesaw balance and collision tests

## Crate transition diagnostics

Four controlled Play Mode attempts used the real Level1_Final, Monkey's existing input path and a Medium crate placed at an approach for diagnosis. One attempt had no advancing frames. The original right approach slid laterally without tilt and did not reach deck support. The updated right attempt also missed support. At the lowered left approach the box advanced about 0.21 m, with Terrain normal approximately (0.05, 1.00, 0.06), zero spin and no deck support. These samples do not identify the specific contact driving the reported jerk after boarding. No full run or 10-entry series passed.

The E04 grab range now covers the longer ramp. Drive acceleration blends across approach/deck support, and a bounded tangent brake can stabilize a fully supported, released crate relative to the deck. A crate without support continues falling under Rigidbody physics. No collider changes in this pass.

## Collision-only crate entry

The box collider's square end is about 0.41 m thick before tilt. Terrain overlap at the underside does not bury the entire end face. The existing controller now generates an invisible convex ramp at each tip, with 0.55 m outward run, 0.04 m overlap, 0.10 m extra toe drop and a 0.025 m toe lip. The ramps use the same deck friction and attach to the existing Woodplank Rigidbody. This keeps the support and slope-drive paths able to recognize the transition. Tune Entry Bevel Length on the existing component. Direct solver contact with a player-pushed crate and full traversal remain unverified.

## Final gameplay polish

The user accepted the existing gameplay rules as the regression baseline. Preserve weights, torque evaluation, balance, counterweights, empty-state memory and authority. Live Terrain raycasts across the left underside at +27.2° measured about 0.13–0.15 m overlap; +30.2° increased it to 0.56–0.61 m. Keep +27.2° and -27° pending a separately approved geometry adjustment. No entrance collider was added.

Level1_Final response uses a 1.4× time-scale tuning: torque multiplier 120 → 235.2, max speed 30 → 42°/s, spring 40 → 78.4, damping 12 → 16.8, and max acceleration 160 → 313.6°/s². Inertia stays 1. A constant-moment numerical probe traversed 27.2° in 3.48 s before and 2.48 s after. For crate entry, activate the existing bounded slope drive while the crate is supported and its leading probe sees the deck, using the blended surface normal until the deck is actual center support. Flat-only drive and post-release friction remain.

## Level1_Final equal-load envelope

On the prior implementation, live Level1_Final frame 4968 registered two Medium (Weight 2) actors: Fox at -7.386 m with -1.364 normalized effort and Monkey at +8.573 m with +1.626. The residual +0.262 classified the board as unbalanced and held the +27.2° solved pose. Neither rider was missing.

Equal gameplay weight on opposite sides now uses the leveling spring within an Equal-load Maximum Tilt of 4°. Exact or tolerated balance targets 0°; outside tolerance, equal-weight imbalance can target a small signed tilt. Existing displacement outside the envelope recovers smoothly; motion cannot accrue more outward tilt. Unequal weight with sufficient signed moment still permits the grounded endpoints. The saved scene's Center Dead Zone override is 0.12 m, not the component's 0.38 m default. The measured High Seesaw Landing top is Y 15.85. The authored board pivot Y is 12.81, the half-length is approximately 9.492 m, and the standard jump height is 1.2 m. At the equal-load cap a static centerline tip estimate including the board top is Y ~13.68; adding jump height reaches ~14.88, below the landing. This estimate does not cover alternate terrain, moving-board launches, single-sided loading, or transient unloading.

## Dual-load balance regression

The former 0.01 torque dead zone also gated two-sided leveling. For Medium Weight 2 and the 9.492 m arm this is roughly 5 cm of horizontal lever mismatch. The new dual-load tolerance is 0.18 normalized torque, with 0.10 additional hysteresis while leveling. Fixed-step priority is empty memory, balanced dual loads, single-sided end-stop retention, then signed torque drive. The inspector reports the authoritative controller's state, left/right counts and moment totals. Historical physical shortcut tests below concern the original hinge and cannot establish that today's Woodplank prevents a crate-free shortcut. If a current traversal proves a shortcut, prefer a local E04 exit condition tied to verified crate support and the solved pose, after design approval.

## Torque integration and crate stabilization

The previous torque-to-angle curve is superseded. In distance mode the signed normalized moment is Weight × clamp(dot(cross(contact − pivot, down), world hinge axis) / arm length, −1, 1). Net moment drives angular acceleration using Torque Multiplier 120, Angular Inertia 1 and existing damping 12. The existing 30°/s cap and endpoint limits apply. Use Balance Threshold as the torque dead zone. The existing spring controls explicitly balanced opposing loads and completion of an unloaded retained endpoint.

For a supported crate, the reference heading is captured on engagement with the deck and projected onto its smoothed support plane. A quaternion orientation error drives bounded angular velocity, including yaw, while the crate remains dynamic. The E04 tangent push/pull force still acts at the center of mass, and contact/friction still supports the crate.

## Current Level1_Final refinement — 2026-12-08

The authored Woodplank uses controlled distance-weighted motion. The hinge-based values and trials below are historical. Enable Grounded Side Retention holds an already-reached stop while a load approaches the pivot from the grounded side. Center Dead Zone is 0.38 m (4% of the 9.492 m arm). Pivot Crossing Threshold adds 0.08 m for a lone crossing, so it releases at 0.46 m. Both sides loaded outside the dead zone use the original torque mapping. Empty still remembers the last side.

Slope Drive Acceleration limits the active on-deck tangent motor to 28 m/s². The motor compares crate velocity relative to the moving board, preserves the desired tangent speed and counters gravity and damping only during the active drive. Existing deck friction and alignment remain active. The rest estimate at 27° is about 0.089 m/s gravity plus up to 0.140 m/s friction per 20 ms step, already near the old 0.24 m/s drive limit before drag. Actual contact friction depends on the solver.

Updated 2026-12-02. The current playable scene was backed up before the change in `Temp/Level1BeforeSeesawBalance.unity`. The earlier [DeathZone and seesaw correction](Level1_DeathZone_Seesaw.md) documents the initial centered hinge and its reproducible single-load shortcut.

## Diagnosis

- Both animals apply Weight 2 at the supported contact point using 1 kg of effective mass per Weight. Each Weight 2 crate contributes its dynamic Rigidbody contact once. The hinge has no motor or spring. The pin and the two 9.10 m arms were centered throughout the trials.
- On the old open tail, the rear animal could apply about +150.3 N·m. Either animal could act as that counterweight while the other sprinted, jumped at 23.92° and landed on `High Seesaw Landing`. A crate against the far end produced a comparable shortcut.
- During tests of the shorter load bay, a rear controller caught under the rising deck. A contact query measured penetration with Monkey and the board stalled near 21° with a frontward moment still applied. The support path now carries and clears riders before resampling weight. It checks the grounded capsule footprint at the lip and drops support on jump. The extended P2 lip also removes the controller step shortcut when a single load can almost reach the ledge.

## Saved local configuration

- The pivot is still at (3.023, 12.250, −141.600), along +X. Plank remains 18.20 × 2.75 × 0.35 m. Two rigid loading wings widen only the tail bay to 4 m. The `Counterweight Tail Guard` has its front at board-local Z +4.90 m. A crate pushed against it settles at about +4.24 m at its center. The physical enclosure blocks the old far-tail stance for both actors and crates.
- The side loading ramp is 2.20 m wide. Toe (−7.977, 8.310, −137.580), top (0.883, 10.948, −137.580). Push the first box across the bay and park it on the east side, then park the second on the west. Approach the forward plank from the clear side of the bay. The existing basin and bridge crate-return route remain open.
- Pitch inertia 26 → 12 kg·m² and axle resistance 42 → 18 N·m·s/rad. Rigidbody mass is 10 kg, center of mass is (0, −2.00, +0.90) m, native angular damping is 0.10 and hinge limits are −14° to +24.1°. Empty board settled at 23.92° with the tail underside at Y 8.401, touching the floor. Fox, Monkey and crate weights, character speed, jump height and gravity are unchanged.
- The P2 approach sill is at X 5.56, spans Z −156.50 to −142.50, and tops out at Y 17.24. The added approach shelf starts behind the sill. No geometry of the main high platform or the P1 bank was moved.

## Unity Play Mode measurements

Support points and gravity moments were sampled from the real physics scene. The temporary debug rays marked the contact positions. Angular velocity was read from the Rigidbody. The signed gravity moment shown here includes the beam center-of-mass term and omits constraint reaction and damping.

| Trial | Load and angular reading near launch | Observed landing |
| --- | --- | --- |
| Solo Fox, fast run | At local Z −6.8, front −132.6 N·m, 6.33°, −0.735 rad/s. Near local Z −8.7, angle fell to −9.70°. | Tested forward and side attempts stayed below both exits. |
| Monkey at the tail guard, Fox advancing | Rear +86.3 N·m, front −158.6 N·m, total −57.2 N·m, 20.18°, −0.299 rad/s at local Z −8.7. | Fox reached P1. Early, outer-edge, late, straight lateral and diagonal P2 attempts failed. |
| Fox at the tail guard, Monkey advancing | Same +86.3/−158.6 N·m and 20.18° with roles swapped. | Monkey reached P1. Outer-edge and late P2 attempts failed. |
| One crate, ordinary bay position | About +77.3 N·m against −162.5 N·m. Roughly 18.30° and −0.310 rad/s in the Fox run. | Fox and then Monkey reached P1 with the same crate left in place. |
| One crate pushed against the physical guard | +83.7 to +84.1 N·m. Tested launch angles 21.06°, 20.59° and 20.07°. Tallest tested side-jump feet peak was Y 16.88. | No tested edge or tip jump reached P2. |
| Two crates pushed up the side ramp | +82.7 and +80.6 N·m against −154.5 N·m for Fox. Net +10.1 N·m, 23.88° and −0.009 rad/s. Monkey launched at 23.89° with both crates still loaded. | Fox and then Monkey crossed the sill and landed on Geometry/42, the main high cliff. |

These were controlled CharacterController and Rigidbody Play Mode probes using the shipped move speed, gravity, jump height, colliders and push code. The dual-crate trial used actual floor-to-bay pushing. Extreme player positions were reached by walking into the physical guard. Probes began in the E04 area and do not cover a full playthrough from the start of Level 1 or network play.
