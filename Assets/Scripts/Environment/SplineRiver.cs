using UnityEngine;
using UnityEngine.Splines;

namespace TwoTails.Rivers
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SplineContainer), typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SplineRiver : MonoBehaviour
    {
        [Header("River Geometry")]
        [Min(.1f)] public float defaultWidth = 4;
        [Min(.1f)] public float samplingDistance = .6f;
        public float surfaceOffset = .03f;
        public bool autoRebuild = true;
        [Header("Per-Knot Settings")]
        [Tooltip("Widths in knot order. Zero uses Default Width.")]
        public float[] widthOverrides = System.Array.Empty<float>();
        [Header("Water Appearance")]
        public Material waterMaterial;
        public Color waterColor = new(.05f, .48f, .63f);
        public Color deepWaterColor = new(.049f, .213f, .453f);
        [Range(0,1)] public float waterOpacity = .8f;
        [Min(.01f)] public float surfacePatternScale = 1;
        [Range(0,1)] public float surfacePatternIntensity = .4f;
        public Texture2D waveNormal;
        [Min(0)] public float flowSpeed = 1;
        public bool reverseFlow;
        public Vector2 uvTiling = new(1, .35f);
        public Color foamColor = new(.85f, .96f, 1);
        [Range(0, 1)] public float foamIntensity = .55f;
        [Min(.01f)] public float foamScale = 2;
        [Header("Intersection Foam")]
        public bool enableIntersectionFoam = true;
        [Min(.01f)] public float foamWidth = .35f;
        [Min(0)] public float foamAnimationSpeed = .4f;
        [Range(.01f,1)] public float foamSoftness = .25f;
        [Header("River Edge Foam")]
        public bool enableRiverEdgeFoam = true;
        [Range(.001f,.4f)] public float edgeFoamWidth = .035f;
        [Range(0,1)] public float edgeFoamIntensity = .35f;
        [Header("Editor Utilities")]
        public bool showFlowDirectionGizmos = true;

        public float Width(int index) => index < widthOverrides.Length && widthOverrides[index] > 0
            ? widthOverrides[index] : defaultWidth;

        private void OnEnable() => ApplyAppearance();

        public void ResetSettings()
        {
            defaultWidth = 4;
            samplingDistance = .6f;
            surfaceOffset = .03f;
            autoRebuild = true;
            widthOverrides = System.Array.Empty<float>();
            waterColor = new Color(.05f, .48f, .63f);
            deepWaterColor = new Color(.049f, .213f, .453f);
            waterOpacity = .8f;
            surfacePatternScale = 1;
            surfacePatternIntensity = .4f;
            enableIntersectionFoam = true;
            foamWidth = .35f;
            foamAnimationSpeed = .4f;
            foamSoftness = .25f;
            enableRiverEdgeFoam = true;
            edgeFoamWidth = .035f;
            edgeFoamIntensity = .35f;
            flowSpeed = 1;
            reverseFlow = false;
            uvTiling = new Vector2(1, .35f);
            foamColor = new Color(.85f, .96f, 1);
            foamIntensity = .55f;
            foamScale = 2;
            showFlowDirectionGizmos = true;
        }

        public void ApplyAppearance()
        {
            var renderer = GetComponent<MeshRenderer>();
            renderer.sharedMaterial = waterMaterial;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_WaterColor", waterColor);
            properties.SetColor("_DeepColor", deepWaterColor);
            properties.SetFloat("_Opacity", waterOpacity);
            properties.SetFloat("_PatternScale", surfacePatternScale);
            properties.SetFloat("_PatternIntensity", surfacePatternIntensity);
            if (waveNormal) properties.SetTexture("_WaveNormal", waveNormal);
            properties.SetFloat("_IntersectionEnabled", enableIntersectionFoam ? 1 : 0);
            properties.SetFloat("_FoamWidth", foamWidth);
            properties.SetFloat("_FoamAnimationSpeed", foamAnimationSpeed);
            properties.SetFloat("_FoamSoftness", foamSoftness);
            properties.SetFloat("_EdgeEnabled", enableRiverEdgeFoam ? 1 : 0);
            properties.SetFloat("_EdgeWidth", edgeFoamWidth);
            properties.SetFloat("_EdgeIntensity", edgeFoamIntensity);
            properties.SetColor("_FoamColor", foamColor);
            properties.SetFloat("_FlowSpeed", flowSpeed * (reverseFlow ? -1 : 1));
            properties.SetFloat("_FoamIntensity", foamIntensity);
            properties.SetFloat("_FoamScale", foamScale);
            properties.SetVector("_RiverTiling", new Vector4(uvTiling.x, uvTiling.y, 0, 0));
            renderer.SetPropertyBlock(properties);
        }
    }
}
