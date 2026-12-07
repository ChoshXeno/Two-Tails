using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace TwoTails.Rivers
{
    public enum RiverMaterialControl { OverridePerRiver, UseMaterialSettings }
    [System.Serializable]
    public sealed class RiverSplineWidths
    {
        [Tooltip("Widths for this spline in knot order. Zero uses Default Width.")]
        public float[] knots = System.Array.Empty<float>();
    }
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SplineContainer), typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SplineRiver : MonoBehaviour
    {
        [Header("River Geometry")]
        [Min(.1f)] public float defaultWidth = 4;
        [Min(.1f)] public float samplingDistance = .6f;
        public float surfaceOffset = .03f;
        public bool autoRebuild = true;
        [HideInInspector] public Mesh bakedMesh;
        [Header("Per-Knot Settings")]
        [Tooltip("Widths in knot order. Zero uses Default Width.")]
        public float[] widthOverrides = System.Array.Empty<float>();
        [Tooltip("One entry for each additional spline, starting with Spline 1. Spline 0 uses Width Overrides above.")]
        public RiverSplineWidths[] additionalSplineWidths = System.Array.Empty<RiverSplineWidths>();
        [Header("Water Appearance")]
        public Material waterMaterial;
        public RiverMaterialControl materialControl = RiverMaterialControl.OverridePerRiver;
        public Color waterColor = new(.05f, .48f, .63f);
        public Color deepWaterColor = new(.049f, .213f, .453f);
        [Range(0,1)] public float waterOpacity = .8f;
        [Min(.01f)] public float surfacePatternScale = 1;
        [Range(0,1)] public float surfacePatternIntensity = .4f;
        public Texture2D waveNormal;
        [Min(.01f)] public float waveFrequency = 1;
        [Range(0,2)] public float waveStrength = .45f;
        [Min(0)] public float waveAnimationSpeed = .25f;
        [Min(.1f)] public float waveStretch = 1;
        [Range(0,1)] public float smoothness = .77f;
        [Range(0,2)] public float specularIntensity = .65f;
        [Range(0,2)] public float fresnelStrength = .3f;
        [Min(.1f)] public float fresnelPower = 4;
        [Range(0,1)] public float environmentReflectionIntensity = .25f;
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

        // Runtime-only mesh. Baked assets remain the preferred source when present.
        [System.NonSerialized] private Mesh runtimeMesh;

        public float Width(int index) => index < widthOverrides.Length && widthOverrides[index] > 0
            ? widthOverrides[index] : defaultWidth;

        public float Width(int splineIndex, int knotIndex)
        {
            if (splineIndex == 0) return Width(knotIndex);
            int index = splineIndex - 1;
            if (index >= additionalSplineWidths.Length || additionalSplineWidths[index] == null) return defaultWidth;
            var widths = additionalSplineWidths[index].knots;
            return knotIndex < widths.Length && widths[knotIndex] > 0 ? widths[knotIndex] : defaultWidth;
        }

        private void OnEnable()
        {
            if (Application.isPlaying) EnsureRuntimeMesh();
            ApplyAppearance();
        }

        private void OnDisable()
        {
            if (runtimeMesh == null) return;
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh == runtimeMesh) filter.sharedMesh = null;
            Destroy(runtimeMesh);
            runtimeMesh = null;
        }

        private void EnsureRuntimeMesh()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter == null) return;
            if (bakedMesh != null)
            {
                filter.sharedMesh = bakedMesh;
                return;
            }
            if (filter.sharedMesh != null) return;
            runtimeMesh = GenerateMesh();
            if (runtimeMesh == null) return;
            runtimeMesh.name = name + " Runtime Surface";
            runtimeMesh.hideFlags = HideFlags.DontSave;
            filter.sharedMesh = runtimeMesh;
        }

        /// <summary>Generates an editable runtime mesh from every open spline with at least two knots.</summary>
        public Mesh GenerateMesh()
        {
            var container = GetComponent<SplineContainer>();
            if (container == null) return null;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            var frame = transform;
            for (int splineIndex = 0; splineIndex < container.Splines.Count; splineIndex++)
            {
                var spline = container.Splines[splineIndex];
                if (spline.Count < 2 || spline.Closed) continue;
                var centers = new List<Vector3>();
                var widths = new List<float>();
                for (int curve = 0; curve < spline.Count - 1; curve++)
                {
                    var bezier = spline.GetCurve(curve);
                    var length = Vector3.Distance(frame.TransformPoint((Vector3)bezier.P0), frame.TransformPoint((Vector3)bezier.P1))
                        + Vector3.Distance(frame.TransformPoint((Vector3)bezier.P1), frame.TransformPoint((Vector3)bezier.P2))
                        + Vector3.Distance(frame.TransformPoint((Vector3)bezier.P2), frame.TransformPoint((Vector3)bezier.P3));
                    int steps = Mathf.Clamp(Mathf.CeilToInt(length / Mathf.Max(.1f, samplingDistance)), 2, 512);
                    for (int i = curve == 0 ? 0 : 1; i <= steps; i++)
                    {
                        float t = (float)i / steps;
                        var point = frame.TransformPoint((Vector3)CurveUtility.EvaluatePosition(bezier, t));
                        if (centers.Count > 0 && (centers[centers.Count - 1] - point).sqrMagnitude < .000001f) continue;
                        centers.Add(point);
                        widths.Add(Mathf.SmoothStep(Width(splineIndex, curve), Width(splineIndex, curve + 1), t));
                        if (centers.Count + vertices.Count / 2 > 8192) return null;
                    }
                }
                if (centers.Count < 2) continue;
                int firstVertex = vertices.Count;
                Vector3 side = Vector3.right;
                float distance = 0;
                for (int i = 0; i < centers.Count; i++)
                {
                    var previous = centers[Mathf.Max(i - 1, 0)];
                    var next = centers[Mathf.Min(i + 1, centers.Count - 1)];
                    distance += Vector3.Distance(previous, centers[i]);
                    var tangent = Vector3.ProjectOnPlane(next - previous, Vector3.up);
                    if (tangent.sqrMagnitude > .000001f) side = Vector3.Cross(Vector3.up, tangent.normalized);
                    var center = centers[i] + Vector3.up * surfaceOffset;
                    float half = Mathf.Max(.05f, widths[i] * .5f);
                    if (i > 0 && i < centers.Count - 1)
                    {
                        var incoming = Vector3.ProjectOnPlane(centers[i] - previous, Vector3.up);
                        var outgoing = Vector3.ProjectOnPlane(next - centers[i], Vector3.up);
                        float cross = Vector3.Cross(incoming, outgoing).magnitude;
                        if (cross > .00001f)
                        {
                            float radius = incoming.magnitude * outgoing.magnitude * (incoming + outgoing).magnitude / (2 * cross);
                            half = Mathf.Min(half, .8f * radius);
                        }
                    }
                    vertices.Add(frame.InverseTransformPoint(center - side * half));
                    vertices.Add(frame.InverseTransformPoint(center + side * half));
                    uv.Add(new Vector2(0, distance));
                    uv.Add(new Vector2(1, distance));
                    if (i == centers.Count - 1) continue;
                    int v = firstVertex + 2 * i;
                    triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 1);
                    triangles.Add(v + 1); triangles.Add(v + 2); triangles.Add(v + 3);
                }
            }
            if (vertices.Count < 4) return null;
            var mesh = new Mesh { name = name + " Surface", vertices = vertices.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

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
            waveFrequency = 1;
            waveStrength = .45f;
            waveAnimationSpeed = .25f;
            waveStretch = 1;
            smoothness = .77f;
            specularIntensity = .65f;
            fresnelStrength = .3f;
            fresnelPower = 4;
            environmentReflectionIntensity = .25f;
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
            if (materialControl == RiverMaterialControl.UseMaterialSettings)
            {
                renderer.SetPropertyBlock(null);
                return;
            }
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_WaterColor", waterColor);
            properties.SetColor("_DeepColor", deepWaterColor);
            properties.SetFloat("_Opacity", waterOpacity);
            properties.SetFloat("_PatternScale", surfacePatternScale);
            properties.SetFloat("_PatternIntensity", surfacePatternIntensity);
            if (waveNormal) properties.SetTexture("_WaveNormal", waveNormal);
            properties.SetFloat("_WaveFrequency", waveFrequency);
            properties.SetFloat("_WaveStrength", waveStrength);
            properties.SetFloat("_WaveAnimationSpeed", waveAnimationSpeed);
            properties.SetFloat("_WaveStretch", waveStretch);
            properties.SetFloat("_Smoothness", smoothness);
            properties.SetFloat("_SpecularIntensity", specularIntensity);
            properties.SetFloat("_FresnelStrength", fresnelStrength);
            properties.SetFloat("_FresnelPower", fresnelPower);
            properties.SetFloat("_EnvironmentReflectionIntensity", environmentReflectionIntensity);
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

        public void CopySettingsFromMaterial()
        {
            if (!waterMaterial) return;
            Color Color(string name, Color fallback) => waterMaterial.HasProperty(name) ? waterMaterial.GetColor(name) : fallback;
            float Float(string name, float fallback) => waterMaterial.HasProperty(name) ? waterMaterial.GetFloat(name) : fallback;
            waterColor = Color("_WaterColor", waterColor);
            deepWaterColor = Color("_DeepColor", deepWaterColor);
            foamColor = Color("_FoamColor", foamColor);
            waterOpacity = Float("_Opacity", waterOpacity);
            surfacePatternScale = Float("_PatternScale", surfacePatternScale);
            surfacePatternIntensity = Float("_PatternIntensity", surfacePatternIntensity);
            waveNormal = waterMaterial.GetTexture("_WaveNormal") as Texture2D;
            waveFrequency = Float("_WaveFrequency", waveFrequency);
            waveStrength = Float("_WaveStrength", waveStrength);
            waveAnimationSpeed = Float("_WaveAnimationSpeed", waveAnimationSpeed);
            waveStretch = Float("_WaveStretch", waveStretch);
            smoothness = Float("_Smoothness", smoothness);
            specularIntensity = Float("_SpecularIntensity", specularIntensity);
            fresnelStrength = Float("_FresnelStrength", fresnelStrength);
            fresnelPower = Float("_FresnelPower", fresnelPower);
            environmentReflectionIntensity = Float("_EnvironmentReflectionIntensity", environmentReflectionIntensity);
            flowSpeed = Mathf.Abs(Float("_FlowSpeed", flowSpeed));
            reverseFlow = Float("_FlowSpeed", flowSpeed) < 0;
            uvTiling = waterMaterial.GetVector("_RiverTiling");
            foamIntensity = Float("_FoamIntensity", foamIntensity);
            foamScale = Float("_FoamScale", foamScale);
            enableIntersectionFoam = Float("_IntersectionEnabled", 1) > .5f;
            foamWidth = Float("_FoamWidth", foamWidth);
            foamAnimationSpeed = Float("_FoamAnimationSpeed", foamAnimationSpeed);
            foamSoftness = Float("_FoamSoftness", foamSoftness);
            enableRiverEdgeFoam = Float("_EdgeEnabled", 1) > .5f;
            edgeFoamWidth = Float("_EdgeWidth", edgeFoamWidth);
            edgeFoamIntensity = Float("_EdgeIntensity", edgeFoamIntensity);
            materialControl = RiverMaterialControl.OverridePerRiver;
            ApplyAppearance();
        }
    }
}
