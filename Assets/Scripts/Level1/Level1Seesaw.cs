using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Level1
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(HingeJoint))]
    public sealed class Level1Seesaw : MonoBehaviour
    {
        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private Collider loadingRamp;
        [SerializeField] private Vector3 localCenterOfMass = new(0f, -2.1f, 1f);
        [SerializeField, Min(.01f)] private float massPerWeight = 1f;
        [SerializeField] private float unloadedTilt = 23.1f;
        [SerializeField, Min(0f)] private float angularResistance = 75f;

        private Rigidbody beam;
        private Vector3 anchor;
        private Quaternion restRotation, previousRotation;
        private bool[] riders;

        private void Awake()
        {
            beam = GetComponent<Rigidbody>();
            anchor = beam.position;
            restRotation = beam.rotation;
            beam.centerOfMass = localCenterOfMass;
            riders = new bool[players.Length];
            ResetBoard();
        }

        private void FixedUpdate()
        {
            bool authority = Level1CrateLoop.HasAuthority();
            if (beam.isKinematic == authority) beam.isKinematic = !authority;
            if (!authority) return;

            Quaternion rotation = beam.rotation;
            Quaternion carryRotation = rotation * Quaternion.Inverse(previousRotation);
            Vector3 axis = rotation * Vector3.right;
            beam.AddTorque(-axis * (Vector3.Dot(beam.angularVelocity, axis) * angularResistance));
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                bool wasRiding = riders[i];
                riders[i] = false;
                if (player == null || !player.CanFollowSeesaw) continue;
                Vector3 feet = player.transform.position;
                if (wasRiding)
                {
                    Vector3 expected = anchor + carryRotation * (feet - anchor);
                    if (FindSupport(player, expected, out var risingSurface))
                    {
                        // The solver can raise the board into the stationary controller between samples.
                        float lift = Mathf.Clamp(risingSurface.point.y + .035f - expected.y, 0f, .20f);
                        Vector3 delta = expected + Vector3.up * lift - feet;
                        if (delta.sqrMagnitude > .0000001f) player.Ride(delta);
                        feet = player.transform.position;
                    }
                }
                if (!FindSupport(player, feet, out var support) ||
                    (!player.CanLoadMovingSupport && (!wasRiding || Mathf.Abs(feet.y - support.point.y) > .085f))) continue;
                riders[i] = true;
                var animal = player.GetComponent<PrototypeAnimal>();
                if (animal != null)
                    beam.AddForceAtPosition(Physics.gravity * (animal.Weight * massPerWeight), support.point);
            }
            previousRotation = rotation;
        }

        private bool FindSupport(PrototypeMotor player, Vector3 feet, out RaycastHit support)
        {
            int mask = ~(1 << player.gameObject.layer);
            if (Physics.Raycast(feet + Vector3.up * .38f, Vector3.down, out support, .55f,
                    mask, QueryTriggerInteraction.Ignore)) return support.rigidbody == beam;

            // A grounded capsule can still touch the lip after its centre crosses the deck edge.
            float radius = player.GetComponent<CharacterController>().radius * .85f;
            return Physics.SphereCast(feet + Vector3.up * (.38f + radius), radius, Vector3.down,
                out support, .55f, mask, QueryTriggerInteraction.Ignore) && support.rigidbody == beam;
        }

        internal bool TryDriveUphill(Collider crate, Vector3 horizontal, out Vector3 velocity)
        {
            velocity = default;
            var bounds = crate.bounds;
            if ((bounds.center - anchor).sqrMagnitude > 16f * 16f) return false;

            var direction = horizontal.normalized;
            float leadingEdge = Mathf.Abs(direction.x) * bounds.extents.x +
                Mathf.Abs(direction.z) * bounds.extents.z;
            var origin = bounds.center + direction * (leadingEdge + .06f);
            origin.y = bounds.min.y + .46f;
            if (!Physics.Raycast(origin, Vector3.down, out var surface, .61f, ~0, QueryTriggerInteraction.Ignore) ||
                (surface.rigidbody != beam && surface.collider != loadingRamp) || surface.normal.y < .7f) return false;

            float ascent = -Vector3.Dot(horizontal, surface.normal) / surface.normal.y;
            if (ascent <= 0f) return false;
            velocity = horizontal + Vector3.up * ascent;
            return true;
        }

        public void ResetBoard()
        {
            if (!Level1CrateLoop.HasAuthority()) return;
            beam.isKinematic = false;
            beam.position = anchor;
            beam.rotation = restRotation * Quaternion.Euler(unloadedTilt, 0f, 0f);
            beam.linearVelocity = Vector3.zero;
            beam.angularVelocity = Vector3.zero;
            previousRotation = beam.rotation;
            if (riders != null) System.Array.Clear(riders, 0, riders.Length);
            beam.WakeUp();
        }
    }
}
