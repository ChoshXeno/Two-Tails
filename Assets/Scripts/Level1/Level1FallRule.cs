using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Level1
{
    [RequireComponent(typeof(PrototypeMotor), typeof(CharacterController))]
    public sealed class Level1FallRule : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float lethalDistance = 5f;
        [SerializeField] private BoxCollider[] puzzleZones = System.Array.Empty<BoxCollider>();
        private PrototypeMotor motor;
        private CharacterController controller;
        private float peak;
        private bool airborne;
        private int recoveryRevision;

        private void Awake()
        {
            motor = GetComponent<PrototypeMotor>();
            controller = GetComponent<CharacterController>();
        }

        public bool IsLethal(float distance) => distance > lethalDistance;

        private void LateUpdate()
        {
            if (recoveryRevision != motor.RecoveryRevision)
            {
                recoveryRevision = motor.RecoveryRevision;
                ResetSample();
                return;
            }
            if (!motor.isActiveAndEnabled || !controller.enabled || motor.IsOnRope || motor.IsClimbing ||
                GetComponent<PrototypeSwimmer>()?.IsSwimming == true)
            {
                airborne = false;
                peak = transform.position.y;
                return;
            }

            float height = transform.position.y;
            if (!controller.isGrounded)
            {
                peak = Mathf.Max(peak, height);
                airborne = true;
                return;
            }

            if (airborne && IsLethal(peak - height) && IsPuzzleLanding(transform.position)) motor.FallDeath();
            airborne = false;
            peak = transform.position.y;
        }

        public bool IsPuzzleLanding(Vector3 point)
        {
            foreach (var zone in puzzleZones)
            {
                if (zone == null || !zone.enabled || !zone.gameObject.activeInHierarchy) continue;
                var local = zone.transform.InverseTransformPoint(point) - zone.center;
                var half = zone.size * .5f;
                if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                    return true;
            }
            return false;
        }

        private void OnEnable()
        {
            recoveryRevision = motor.RecoveryRevision;
            ResetSample();
        }

        private void ResetSample()
        {
            airborne = false;
            peak = transform.position.y;
        }
    }
}
