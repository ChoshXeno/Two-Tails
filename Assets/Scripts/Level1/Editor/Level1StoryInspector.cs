using UnityEditor;

namespace TwoTails.Level1
{
    [CustomEditor(typeof(Level1Story))]
    internal sealed class Level1StoryInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!EditorApplication.isPlaying) return;
            var story = (Level1Story)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Dialogue", story.DialogueStatus);
            EditorGUILayout.LabelField("Platform arrivals", story.PlatformArrivalStatus);
            EditorGUILayout.LabelField("Fox / Monkey checkpoints", story.CheckpointStatus);
            Repaint();
        }
    }
}
