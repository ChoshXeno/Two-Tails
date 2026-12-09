using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Level1
{
    [RequireComponent(typeof(PrototypeMotor), typeof(CharacterController))]
    public sealed class Level1FallRule : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float lethalDistance = 5f;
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

        public bool IsLethal(float distance) => distance >= lethalDistance;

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

            if (airborne && IsLethal(peak - height)) motor.FallDeath();
            airborne = false;
            peak = transform.position.y;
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
