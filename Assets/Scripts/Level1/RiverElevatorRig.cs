using UnityEngine;

namespace TwoTails.Level1
{
    public sealed class RiverElevatorRig : MonoBehaviour
    {
        [SerializeField] private Transform pulley;
        [SerializeField] private Transform junction;
        [SerializeField] private Transform[] corners;
        [SerializeField] private Transform[] slings;
        [SerializeField] private Transform hoist;
        [SerializeField, Min(.005f)] private float ropeWidth = .045f;

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (pulley == null || junction == null || hoist == null ||
                corners == null || slings == null || corners.Length != slings.Length) return;

            for (int i = 0; i < corners.Length; i++)
                if (corners[i] != null && slings[i] != null)
                    Span(slings[i], corners[i].position, junction.position, ropeWidth);

            Span(hoist, junction.position, pulley.position, ropeWidth);
        }

        internal static void Span(Transform rope, Vector3 start, Vector3 end, float ropeWidth)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            rope.position = (start + end) * .5f;
            if (length > .0001f) rope.rotation = Quaternion.FromToRotation(Vector3.up, delta / length);
            rope.localScale = new Vector3(ropeWidth, length, ropeWidth);
        }
    }
}
