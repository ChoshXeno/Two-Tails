# E04 seesaw balance and collision tests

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
