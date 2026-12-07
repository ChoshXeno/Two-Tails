using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TwoTails.Rivers
{
    public static class RefineRiverDemo
    {
        public static string Run()
        {
            const string path = "Assets/Scenes/SplineRiverDemo.unity";
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var river = System.Array.Find(scene.GetRootGameObjects(), x => x.GetComponent<SplineRiver>()).GetComponent<SplineRiver>();
                river.waveNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/Bitgem/StylisedWater/URP/Textures/waves_n.png");
                river.ApplyAppearance();
                river.waterMaterial.SetTexture("_WaveNormal", river.waveNormal);
                EditorUtility.SetDirty(river.waterMaterial);
                EditorUtility.SetDirty(river);
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var camera in root.GetComponentsInChildren<Camera>())
                    {
                        var data = camera.GetUniversalAdditionalCameraData();
                        data.requiresDepthOption = CameraOverrideOption.On;
                    }
                var group = new GameObject("Foam Test Geometry");
                void Box(string name, Vector3 position, Vector3 scale, PrimitiveType type = PrimitiveType.Cube)
                {
                    var go = GameObject.CreatePrimitive(type);
                    go.name = name;
                    go.transform.SetParent(group.transform);
                    go.transform.position = position;
                    go.transform.localScale = scale;
                }
                if (!System.Array.Exists(scene.GetRootGameObjects(), x => x.name == group.name && x != group))
                {
                    Box("Intersecting Cube", new Vector3(0,0,4), new Vector3(1.4f,2,1.4f));
                    Box("Above Water Cube", new Vector3(0,3,7), Vector3.one);
                    Box("Riverbank", new Vector3(-1.9f,-.3f,7), new Vector3(2,1,8));
                    Box("Rock", new Vector3(1,.05f,10), new Vector3(1.7f,1.2f,1.1f), PrimitiveType.Sphere);
                    group.transform.Find("Rock").rotation = Quaternion.Euler(20,35,17);
                    Box("Riverbed", new Vector3(0,-1,5), new Vector3(8,.2f,14));
                }
                else Object.DestroyImmediate(group);
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(scene);
                return "Saved river demo with depth-enabled camera and foam test geometry.";
            }
            finally
            {
                SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
