using UnityEngine;
using TwoTails.Prototype;

namespace TwoTails.Tutorial
{
    public sealed class TutorialTrunkBridge : MonoBehaviour
    {
        [SerializeField] private PrototypeMotor monkey;
        [SerializeField] private Transform pushOffPose, bridgePose;
        [SerializeField, Min(.1f)] private float interactDistance = 2f;
        [SerializeField, Min(.05f)] private float slideSeconds = .6f;
        [SerializeField, Min(.05f)] private float dropSeconds = .75f;
        private PrototypeLocalInput input;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private float elapsed;
        private bool dropping;
        public bool IsSettled { get; private set; }

        private void Awake()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            if (monkey != null) input = monkey.GetComponent<PrototypeLocalInput>();
        }

        private void OnEnable() { if (input != null) input.InteractionPressed += TryPush; }
        private void OnDisable() { if (input != null) input.InteractionPressed -= TryPush; }

        private void TryPush()
        {
            if (dropping || IsSettled || pushOffPose == null || bridgePose == null ||
                monkey.GetComponent<PrototypeAnimal>().Species != PrototypeSpecies.Monkey) return;
            var origin = monkey.transform.position + Vector3.up;
            var hitPoint = GetComponent<Collider>().ClosestPoint(origin);
            var toward = hitPoint - origin;
            if (toward.magnitude > interactDistance ||
                Vector3.Angle(monkey.Facing.forward, Vector3.ProjectOnPlane(toward, Vector3.up)) > 60f) return;
            if (Physics.Linecast(origin, hitPoint, out var hit, ~0, QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(monkey.transform)) return;
            dropping = true;
            elapsed = 0f;
        }

        private void FixedUpdate()
        {
            if (!dropping) return;
            elapsed += Time.fixedDeltaTime;
            if (elapsed <= slideSeconds)
            {
                transform.position = Vector3.Lerp(initialPosition, pushOffPose.position, Mathf.SmoothStep(0, 1, elapsed / slideSeconds));
                return;
            }
            float t = Mathf.Clamp01((elapsed - slideSeconds) / dropSeconds);
            var point = Vector3.Lerp(pushOffPose.position, bridgePose.position, t);
            point.y = Mathf.Lerp(pushOffPose.position.y, bridgePose.position.y, t * t);
            transform.SetPositionAndRotation(point, Quaternion.Slerp(initialRotation, bridgePose.rotation, t));
            if (t < 1f) return;
            dropping = false;
            IsSettled = true;
        }

        public void ResetBridge()
        {
            transform.SetPositionAndRotation(initialPosition, initialRotation);
            dropping = false;
            IsSettled = false;
        }
    }
}
