using UnityEngine;

namespace TwoTails.Level1
{
    [DisallowMultipleComponent]
    public sealed class DrawbridgeRope : MonoBehaviour
    {
        [SerializeField] private Transform pillarTip;
        [SerializeField] private Transform bridgeTip;
        [SerializeField, Min(.005f)] private float width = .065f;

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (pillarTip == null || bridgeTip == null) return;
            RiverElevatorRig.Span(transform, pillarTip.position, bridgeTip.position, width);
        }
    }
}
