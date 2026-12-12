using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace TwoTails.Level1
{
    public sealed class FoxSignalRenderer : ScriptableRendererFeature
    {
        [SerializeField] private Shader shader;
        private Material material;
        private OutlinePass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            if (shader == null) return;
            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new OutlinePass(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (material != null && camera.cameraType == CameraType.Game &&
                pass.Prepare(camera, FoxSignal.For(camera.gameObject.scene)))
                renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private static readonly int Mask = Shader.PropertyToID("_FoxSignalMask");
            private static readonly int MaskSize = Shader.PropertyToID("_FoxSignalMaskSize");
            private static readonly int Tint = Shader.PropertyToID("_FoxSignalTint");
            private static readonly int Strength = Shader.PropertyToID("_FoxSignalStrength");
            private static readonly int AlphaMap = Shader.PropertyToID("_FoxSignalAlphaMap");
            private static readonly int AlphaST = Shader.PropertyToID("_FoxSignalAlphaST");
            private static readonly int Cutoff = Shader.PropertyToID("_FoxSignalCutoff");
            private readonly Material material;
            private readonly List<(Renderer renderer, Color color, bool through)> draws = new();
            private int width;

            private sealed class MaskData
            {
                public Material material;
                public (Renderer renderer, Color color, bool through)[] draws;
                public bool through;
                public Vector4 size;
                public readonly List<Material> materials = new();
                public readonly MaterialPropertyBlock properties = new();
            }

            private sealed class CompositeData
            {
                public Material material;
                public readonly MaterialPropertyBlock properties = new();
            }

            public OutlinePass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
                requiresIntermediateTexture = true;
            }

            public bool Prepare(Camera camera, FoxSignal signal)
            {
                draws.Clear();
                signal?.Collect(camera, draws);
                TwoTails.Adventure.SanctuaryDam.Active?.Collect(camera, draws);
                width = signal != null ? signal.Width : 2;
                ConfigureInput(draws.Exists(item => !item.through) ? ScriptableRenderPassInput.Depth : ScriptableRenderPassInput.None);
                return draws.Count != 0;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                RecordMask(graph, resources, false);
                RecordMask(graph, resources, true);
            }

            private void RecordMask(RenderGraph graph, UniversalResourceData resources, bool through)
            {
                var batch = draws.FindAll(item => item.through == through);
                if (batch.Count == 0 || (!through && !resources.cameraDepthTexture.IsValid())) return;
                var desc = resources.activeColorTexture.GetDescriptor(graph);
                desc.name = through ? "Fox Signal silhouette" : "Fox Signal visible silhouette";
                desc.colorFormat = GraphicsFormat.R8G8_UNorm;
                desc.depthBufferBits = DepthBits.None;
                desc.msaaSamples = MSAASamples.None;
                desc.clearBuffer = true;
                desc.clearColor = Color.clear;
                var mask = graph.CreateTexture(desc);
                var size = new Vector4(1f / desc.width, 1f / desc.height, width, 0);
                using (var builder = graph.AddRasterRenderPass<MaskData>(desc.name, out var data))
                {
                    data.material = material;
                    data.draws = batch.ToArray();
                    data.through = through;
                    data.size = size;
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    if (!through) builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetGlobalTextureAfterPass(mask, Mask);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc(static (MaskData pass, RasterGraphContext context) =>
                    {
                        context.cmd.SetGlobalVector(MaskSize, pass.size);
                        var properties = pass.properties;
                        foreach (var item in pass.draws)
                        {
                            var renderer = item.renderer;
                            var mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh :
                                renderer.GetComponent<MeshFilter>()?.sharedMesh;
                            if (mesh == null) continue;
                            renderer.GetSharedMaterials(pass.materials);
                            for (int submesh = 0; submesh < mesh.subMeshCount && submesh < pass.materials.Count; submesh++)
                            {
                                var source = pass.materials[submesh];
                                if (source == null) continue;
                                bool cutout = source.IsKeywordEnabled("_ALPHATEST_ON") ||
                                    (source.HasProperty("_AlphaClip") && source.GetFloat("_AlphaClip") > .5f);
                                string map = source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                                bool textured = cutout && source.HasProperty(map) && source.GetTexture(map) != null;
                                var scale = textured ? source.GetTextureScale(map) : Vector2.one;
                                var offset = textured ? source.GetTextureOffset(map) : Vector2.zero;
                                int shaderPass = pass.through ? 1 : 0;
                                if (renderer is SkinnedMeshRenderer)
                                {
                                    context.cmd.SetGlobalFloat(Strength, item.color.a);
                                    context.cmd.SetGlobalFloat(Cutoff, 0);
                                    context.cmd.DrawRenderer(renderer, pass.material, submesh, shaderPass);
                                }
                                else
                                {
                                    properties.SetFloat(Strength, item.color.a);
                                    properties.SetTexture(AlphaMap, textured ? source.GetTexture(map) : Texture2D.whiteTexture);
                                    properties.SetVector(AlphaST, new Vector4(scale.x, scale.y, offset.x, offset.y));
                                    properties.SetFloat(Cutoff, textured && source.HasProperty("_Cutoff") ? source.GetFloat("_Cutoff") : 0);
                                    context.cmd.DrawMesh(mesh, renderer.localToWorldMatrix, pass.material, submesh, shaderPass, properties);
                                }
                            }
                        }
                        pass.materials.Clear();
                    });
                }
                using (var builder = graph.AddRasterRenderPass<CompositeData>("Fox Signal outline", out var data))
                {
                    data.material = material;
                    data.properties.SetVector(MaskSize, size);
                    var tint = batch[0].color;
                    tint.a = 1;
                    data.properties.SetColor(Tint, tint);
                    builder.UseGlobalTexture(Mask);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (CompositeData pass, RasterGraphContext context) =>
                        context.cmd.DrawProcedural(Matrix4x4.identity, pass.material, 2, MeshTopology.Triangles, 3, 1, pass.properties));
                }
            }
        }
    }
}
