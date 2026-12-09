using UnityEngine;

namespace TwoTails.Level1
{
    public sealed class CableCarRig : MonoBehaviour
    {
        [SerializeField] private Transform craneStart, craneEnd, mastTip;
        [SerializeField] private Transform cable, hanger;
        [SerializeField] private Transform[] corners, slings;
        [SerializeField, Min(.005f)] private float ropeWidth = .055f;

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (craneStart == null || craneEnd == null || mastTip == null ||
                cable == null || hanger == null) return;

            Vector3 start = craneStart.position;
            Vector3 end = craneEnd.position;
            Vector3 line = end - start;
            float distance = Mathf.Clamp01(Vector3.Dot(mastTip.position - start, line) /
                Mathf.Max(line.sqrMagnitude, .0001f));
            Vector3 pulley = start + line * distance;
            RiverElevatorRig.Span(cable, start, end, ropeWidth);
            RiverElevatorRig.Span(hanger, mastTip.position, pulley, ropeWidth);

            if (corners == null || slings == null) return;
            for (int i = 0; i < Mathf.Min(corners.Length, slings.Length); i++)
                if (corners[i] != null && slings[i] != null)
                    RiverElevatorRig.Span(slings[i], corners[i].position, mastTip.position, ropeWidth);
        }
    }
}
