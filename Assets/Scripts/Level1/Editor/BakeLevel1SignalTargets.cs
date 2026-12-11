using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace TwoTails.Level1.Editor
{
    internal sealed class BakeLevel1SignalTargets : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.name is not ("Level1_Final" or "Level1_Final_Online")) return;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var signal in root.GetComponentsInChildren<FoxSignal>(true))
            {
                if (signal.SerializedTargetCount == 0)
                    throw new BuildFailedException($"{scene.name} has no saved Fox Signal targets.");
            }
        }
    }
}
