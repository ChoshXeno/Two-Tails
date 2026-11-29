using UnityEngine;
using TwoTails.Prototype;

namespace TwoTails.Tutorial
{
    public sealed class TutorialPhaseOne : MonoBehaviour
    {
        [SerializeField] private BoxCollider[] deathZones;
        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private TutorialTrunkBridge trunk;
        private GameObject resetHud;

        private void Start()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            resetHud = PrototypeTestMenu.CanvasRoot("Tutorial Phase 1 Test Controls");
            resetHud.transform.SetParent(transform, false);
            PrototypeTestMenu.ButtonAt(resetHud.transform, "Reset Phase 1", new Vector2(.5f, .97f),
                ResetPhase, new Vector2(230, 52));
        }

        private void ResetPhase()
        {
            if (trunk != null) trunk.ResetBridge();
            foreach (var player in players)
                if (player != null && player.isActiveAndEnabled) player.ResetToSpawn();
        }

        private void FixedUpdate()
        {
            foreach (var player in players)
            {
                if (player == null || !player.isActiveAndEnabled) continue;
                foreach (var zone in deathZones)
                {
                    var feet = player.transform.position;
                    var local = zone.transform.InverseTransformPoint(feet) - zone.center;
                    var half = zone.size * .5f;
                    if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y || Mathf.Abs(local.z) > half.z) continue;
                    player.ResetToSpawn();
                    if (trunk != null && !trunk.IsSettled) trunk.ResetBridge();
                    break;
                }
            }
        }
    }
}
