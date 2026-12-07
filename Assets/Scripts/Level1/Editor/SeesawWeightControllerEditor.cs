using UnityEditor;

namespace TwoTails.Level1
{
    [CustomEditor(typeof(SeesawWeightController))]
    public sealed class SeesawWeightControllerEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!EditorApplication.isPlaying) return;
            var board = (SeesawWeightController)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Runtime State", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Seesaw State", board.CurrentState.ToString());
            EditorGUILayout.LabelField("Allowed Tilt Range", $"{board.AllowedMinimumTilt:F2}° to {board.AllowedMaximumTilt:F2}°");
            EditorGUILayout.LabelField("Active Load Count", board.ActiveLoadCount.ToString());
            EditorGUILayout.LabelField("Left / Right Load Count", $"{board.LeftLoadCount} / {board.RightLoadCount}");
            EditorGUILayout.LabelField("Grounded Side Retention Active", board.GroundedSideRetentionActive ? "Yes" : "No");
            EditorGUILayout.LabelField("Balance Tolerance", $"{board.BalanceTolerance:F2}");
            EditorGUILayout.LabelField("Left / Right Weight", $"{board.LeftWeight:F2} / {board.RightWeight:F2}");
            EditorGUILayout.LabelField("Left / Right Torque", $"{board.LeftTorque:F2} / {board.RightTorque:F2}");
            EditorGUILayout.LabelField("Net Torque", $"{board.NetTorque:F2}");
            EditorGUILayout.LabelField("Current / Target Tilt", $"{board.CurrentTilt:F2}° / {board.TargetTilt:F2}°");
            EditorGUILayout.LabelField("Angular Velocity", $"{board.AngularVelocity:F2}°/s");
            EditorGUILayout.LabelField("Grounded Side", Side(board.CurrentGroundedSide));
            EditorGUILayout.LabelField("Last Loaded Side", Side(board.LastNonNeutralTiltDirection));
            for (int i = 0; i < board.ActiveLoadCount; i++)
            {
                var load = board.GetActiveLoad(i);
                EditorGUILayout.LabelField(load.Source != null ? load.Source.name : "Removed load",
                    $"W {load.Weight:F2} | {load.Distance:F2} m | {load.NormalizedDistance:F2} | T {load.Torque:F2}");
                EditorGUILayout.LabelField("Support", load.Surface != null ? load.Surface.name : "None");
            }
        }

        private static string Side(int side) => side > 0 ? "Left" : side < 0 ? "Right" : "None";
    }
}
