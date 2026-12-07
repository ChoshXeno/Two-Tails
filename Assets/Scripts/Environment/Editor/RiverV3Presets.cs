using UnityEditor;
using UnityEngine;

namespace TwoTails.Rivers
{
    internal static class RiverV3Presets
    {
        [MenuItem("Tools/Two Tails/Create River Material Presets")]
        internal static void Create()
        {
            var shader = Shader.Find("Two Tails/Stylized Spline River");
            if (!shader) throw new System.InvalidOperationException("River shader has not imported.");
            const string folder = "Assets/Shaders/Environment/";
            Create("Calm Creek", new Color(.10f,.50f,.57f), .35f, .55f, .85f, .35f, shader);
            Create("Flowing River", new Color(.06f,.40f,.58f), 1.1f, 1f, .77f, .60f, shader);
            Create("River Rapids", new Color(.10f,.43f,.54f), 2.4f, 1.7f, .55f, .9f, shader);
            void Create(string name, Color color, float flow, float frequency, float smoothness, float foam, Shader selected)
            {
                var path = folder + name.Replace(" ", "") + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
                var mat = new Material(selected) { name = name };
                mat.SetColor("_WaterColor", color);
                mat.SetColor("_DeepColor", color * .55f);
                mat.SetFloat("_FlowSpeed", flow);
                mat.SetFloat("_WaveFrequency", frequency);
                mat.SetFloat("_WaveStrength", name == "River Rapids" ? .7f : .35f);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_SpecularIntensity", name == "Calm Creek" ? .9f : .65f);
                mat.SetFloat("_FoamIntensity", foam);
                mat.SetTexture("_WaveNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/Imported/Bitgem/StylisedWater/URP/Textures/waves_n.png"));
                AssetDatabase.CreateAsset(mat, path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
