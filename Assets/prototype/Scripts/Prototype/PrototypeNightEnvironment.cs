using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
namespace TwoTails.Prototype
{
 public sealed class PrototypeNightEnvironment : MonoBehaviour
 {
  [SerializeField, Tooltip("Prototype-only URP material shader, never applied outside this scene.")] private Shader nightShader;
  [SerializeField, Min(0), Tooltip("Monkey fully clear radius in world metres from its feet.")] private float visibleRadius=3;
  [SerializeField, Min(0.01f), Tooltip("World-space fade width beyond the clear radius.")] private float fadeWidth=3;
  [SerializeField, Range(0.01f,1f), Tooltip("Night-only light-mask contribution width. Higher values soften the transition from locally lit space to black.")] private float localLightFadeWidth=0.2f;
  [SerializeField, Range(0,2), Tooltip("Unlit surface brightness for animal night vision.")] private float nightBrightness=0.28f;
  [SerializeField, Tooltip("Cool night fill, modulated by world-space surface orientation.")] private Color nightTint=new Color(0.38f,0.52f,0.75f);
  [SerializeField,Range(.25f,3),Tooltip("Fox camera only: linear night-vision brightness multiplier.")] private float foxBrightness=1.4f;
  [SerializeField,Range(.5f,2),Tooltip("Fox camera only: gamma, above one lifts dark midtones.")] private float foxGamma=1.15f;
  [SerializeField,Tooltip("Visibility-aware world labels and transparent water/markers.")] private Shader transparentShader;
  [SerializeField, Tooltip("Explicit puzzle barriers for the near reveal. Ordinary geometry uses camera depth.")]
  private BoxCollider[] revealBarriers = System.Array.Empty<BoxCollider>();
  private readonly Matrix4x4[] blockerMatrices=new Matrix4x4[64];
  public bool FoxNightVision { get; private set; }=true;
  [SerializeField, Tooltip("Local developer daylight source; never networked.")] private Light daylight;
  [SerializeField, Tooltip("Weak scene moon directional light. Enabled only at night; its shadow map hides moonlight under solid roofs.")] private Light moonlight;
  [SerializeField, Tooltip("Moon light rotation in world Euler degrees.")] private Vector3 moonDirection=new Vector3(65f,-35f,0f);
  [SerializeField, Tooltip("Cool moon light color.")] private Color moonColor=new Color(.34f,.46f,.7f);
  [SerializeField, Range(0f,1f), Tooltip("Night moon intensity; keep weak enough to preserve the near reveal contrast.")] private float moonIntensity=.12f;
  [SerializeField, Tooltip("Only the moon may keep night shadows. Roofs and cave ceilings must cast shadows to block moonlight.")] private LightShadows moonShadows=LightShadows.Soft;
  [SerializeField, Tooltip("Suppress scene-light shadow maps during night while retaining direct lighting and surface shading. Developer daylight restores each light's original shadow mode.")] private bool suppressRealtimeShadowsAtNight=true;
  [SerializeField, Tooltip("Disable URP screen-space ambient occlusion during night to remove contact-shadow dark patches. Original Renderer Feature state is restored for Developer Lights.")] private bool suppressScreenSpaceAmbientOcclusionAtNight=true;
  public bool DeveloperLights { get; private set; }
  private readonly Dictionary<Material,Material> copies=new();
  private readonly Dictionary<Light,LightShadows> originalShadowModes=new();
  private readonly Dictionary<ScriptableRendererFeature,bool> originalNightFeatures=new();


  [SerializeField] private BoxCollider[] darkZones = System.Array.Empty<BoxCollider>();
  [SerializeField] private bool restrictVisionToZones;
  [SerializeField] private bool keyboardOnlyDiagnostics;
  [SerializeField, Tooltip("Show the prototype light markers for lighting diagnostics.")]
  private bool showGuideBulbs;
  [SerializeField] private Material guideBulbMaterial;
  [SerializeField] private bool useFoxSkybox;
  private GameObject ui;
  [SerializeField, Tooltip("Optional visibility-aware URP Terrain Lit variant for terrains in this scene.")] private Shader nightTerrainShader;
  [SerializeField, Range(0,1), Tooltip("Albedo-based material detail fill inside ordinary animal visibility.")] private float ordinaryMaterialFill;
  [SerializeField, Range(0,1), Tooltip("Albedo-based material detail fill for Fox night vision.")] private float foxMaterialFill;
  [SerializeField, Range(0,1), Tooltip("Night river and foam color multiplier. Opacity and waves are unchanged.")] private float nightRiverBrightness=1f;
  private readonly Dictionary<Terrain,Material> originalTerrainMaterials=new();
  private readonly List<Material> terrainMaterials=new();
  private readonly Dictionary<Terrain,bool> terrainFoliageBeforeView=new();
  private Camera foliageOverrideCamera;

  public bool UsesNightVisionAt(Vector3 feet)
  {
   if (!restrictVisionToZones) return true;
   foreach (var zone in darkZones)
   {
    if (zone == null || !zone.enabled || !zone.gameObject.activeInHierarchy) continue;
    Vector3 local = zone.transform.InverseTransformPoint(feet + Vector3.up) - zone.center;
    Vector3 half = zone.size * .5f;
    if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z) return true;
   }
   return false;
  }
  private void Awake()
  {
   DeveloperLights=false;FoxNightVision=true;
   CaptureOriginalShadowModes();
   if(daylight!=null&&!restrictVisionToZones)daylight.enabled=false;
   ConfigureMoon();
   if(!restrictVisionToZones)ApplyNightShadowPolicy();
  }
  private void OnEnable(){RenderPipelineManager.beginCameraRendering+=BeforeCamera;RenderPipelineManager.endCameraRendering+=AfterCamera;}
  private void Start()
  {
   if(nightTerrainShader!=null)
    foreach(var terrain in Terrain.activeTerrains)
    {
     if(terrain.gameObject.scene!=gameObject.scene || terrain.materialTemplate==null)continue;
     var source=terrain.materialTemplate;
     var material=new Material(source){shader=nightTerrainShader,name=source.name+" (Night Terrain)"};
     originalTerrainMaterials.Add(terrain,source);
     terrainMaterials.Add(material);
     terrain.materialTemplate=material;
    }
   if(showGuideBulbs)
    foreach(var light in FindObjectsByType<Light>())
     if((light.type==LightType.Point||light.type==LightType.Spot)&&light.GetComponent<PrototypeGuideLight>()==null)
      light.gameObject.AddComponent<PrototypeGuideLight>().Configure(guideBulbMaterial);
   foreach(var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
    if(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)Prepare(renderer);
   if((Application.isEditor||Debug.isDebugBuild)&&!keyboardOnlyDiagnostics)
   {
    ui=PrototypeTestMenu.CanvasRoot("Developer Lighting");
    var safe=PrototypeTestMenu.Rect("SafeArea",ui.transform,Vector2.zero,Vector2.zero);
    safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;safe.gameObject.AddComponent<PrototypeSafeArea>();
    PrototypeTestMenu.ButtonAt(safe,"Developer Lights",new Vector2(0.87f,0.82f),Toggle,new Vector2(320,90));
    PrototypeTestMenu.ButtonAt(safe,"Fox Vision A/B (N)",new Vector2(0.87f,0.72f),ToggleFox,new Vector2(320,90));
   }
  }
  public void Prepare(Renderer renderer)
  {
   if(renderer==null||nightShader==null)return;
   // River materials carry their own flow, foam, and per-river property block.
   // The generic night clone only copies BaseMap/BaseColor and would replace the
   // custom river shader (the observed "DefaultSplineRiver (Level 1 runtime...)" issue).
   // Keep the river shader and let its per-camera visibility function apply the
   // same night-vision rules as the rest of the scene.
   if(renderer.GetComponentInParent<TwoTails.Rivers.SplineRiver>()!=null)return;
   bool text=renderer.GetComponent<TextMesh>()!=null;
   var materials=renderer.sharedMaterials;
   for(int i=0;i<materials.Length;i++)
   {
    var source=materials[i];if(source==null||(source.shader==nightShader||source.shader==transparentShader))continue;
    if(!copies.TryGetValue(source,out var clone))
    {
     bool transparent=text||(source.HasProperty("_Surface")&&source.GetFloat("_Surface")>0);
     clone=new Material(transparent&&transparentShader!=null?transparentShader:nightShader){name=source.name+" (Level 1 runtime)"};
     if(source.HasProperty("_BaseColor"))clone.SetColor("_BaseColor",source.GetColor("_BaseColor"));
     else if(source.HasProperty("_Color"))clone.SetColor("_BaseColor",source.GetColor("_Color"));
     foreach(string property in new[]{"_Albedo","_BaseMap","_MainTex"})
     {
      if(!source.HasProperty(property)||source.GetTexture(property)==null)continue;
      clone.SetTexture("_BaseMap",source.GetTexture(property));
      clone.SetTextureScale("_BaseMap",source.GetTextureScale(property));
      clone.SetTextureOffset("_BaseMap",source.GetTextureOffset(property));
      if(property=="_Albedo"&&clone.HasProperty("_UsePalette")&&
         source.HasProperty("_Primary_Color")&&source.HasProperty("_Secondary_Color")&&source.HasProperty("_Tertiary_Color"))
      {
       clone.SetFloat("_UsePalette",1);
       clone.SetColor("_Primary_Color",source.GetColor("_Primary_Color"));
       clone.SetColor("_Secondary_Color",source.GetColor("_Secondary_Color"));
       clone.SetColor("_Tertiary_Color",source.GetColor("_Tertiary_Color"));
      }
      break;
     }
     if(clone.HasProperty("_AlphaClip")&&source.HasProperty("_AlphaClip")&&source.GetFloat("_AlphaClip")>.5f)
     {
      clone.SetFloat("_AlphaClip",1);
      clone.EnableKeyword("_ALPHATEST_ON");
      if(source.HasProperty("_Cutoff"))clone.SetFloat("_Cutoff",source.GetFloat("_Cutoff"));
     }
     if(source.HasProperty("_Cull"))clone.SetFloat("_Cull",source.GetFloat("_Cull"));
     if(text){clone.SetFloat("_IsText",1);clone.SetColor("_BaseColor",Color.white);clone.mainTexture=source.mainTexture;}
     copies.Add(source,clone);
    }
    materials[i]=clone;
   }
   renderer.sharedMaterials=materials;
  }
  public void ToggleFox(){if(Application.isEditor||Debug.isDebugBuild)FoxNightVision=!FoxNightVision;}
  public void Toggle()
  {
   if(!(Application.isEditor||Debug.isDebugBuild))return;
   DeveloperLights=!DeveloperLights;if(daylight!=null)daylight.enabled=DeveloperLights;
   ConfigureMoon();
   ApplyNightShadowPolicy();
  }
  private void ConfigureMoon()
  {
   if(moonlight==null)return;
   moonlight.type=LightType.Directional;
   moonlight.transform.rotation=Quaternion.Euler(moonDirection);
   moonlight.color=moonColor;
   moonlight.intensity=moonIntensity;
   moonlight.enabled=!DeveloperLights&&moonIntensity>0f;
  }
  private void CaptureOriginalShadowModes()
  {
   foreach(var light in FindObjectsByType<Light>(FindObjectsInactive.Include))
    if(light!=null&&!originalShadowModes.ContainsKey(light))originalShadowModes.Add(light,light.shadows);
   foreach(var data in Resources.FindObjectsOfTypeAll<ScriptableRendererData>())
    foreach(var feature in data.rendererFeatures)
     if(feature!=null&&feature.GetType().Name=="ScreenSpaceAmbientOcclusion"&&!originalNightFeatures.ContainsKey(feature))
      originalNightFeatures.Add(feature,feature.isActive);
  }
  private void ApplyNightShadowPolicy()
  {
   CaptureOriginalShadowModes();
   foreach(var pair in originalShadowModes)
   {
    if(pair.Key==null)continue;
    pair.Key.shadows=pair.Key==moonlight ? moonShadows :
     suppressRealtimeShadowsAtNight&&!DeveloperLights?LightShadows.None:pair.Value;
   }
   ApplyNightFeaturePolicy(false);
  }
  private void ApplyNightFeaturePolicy(bool restoreOriginal)
  {
   foreach(var data in Resources.FindObjectsOfTypeAll<ScriptableRendererData>())
   {
    bool changed=false;
    foreach(var feature in data.rendererFeatures)
    {
     if(feature==null||!originalNightFeatures.TryGetValue(feature,out bool original))continue;
     bool active=restoreOriginal?original:suppressScreenSpaceAmbientOcclusionAtNight&&!DeveloperLights?false:original;
     if(feature.isActive==active)continue;
     feature.SetActive(active);
     changed=true;
    }
    if(changed)data.SetDirty();
   }
  }
  private void Update()
  {
   if(!(Application.isEditor||Debug.isDebugBuild)||!Application.isFocused)return;
   var events=EventSystem.current;
   var selection=events!=null?events.currentSelectedGameObject:null;
   if(selection!=null&&selection.TryGetComponent<InputField>(out var field)&&field.isFocused)return;
   var keyboard=Keyboard.current;
   if(keyboard==null)return;
   if((keyboardOnlyDiagnostics?keyboard.tKey:keyboard.pKey).wasPressedThisFrame)Toggle();
   if((keyboardOnlyDiagnostics?keyboard.yKey:keyboard.nKey).wasPressedThisFrame)ToggleFox();
  }
  private void BeforeCamera(ScriptableRenderContext context,Camera camera)
  {
   var follow=camera.GetComponent<PrototypeFollowCamera>();
   var actor=follow!=null&&follow.Target!=null?follow.Target.GetComponent<PrototypeAnimal>():null;
   if (restrictVisionToZones && (actor == null || !UsesNightVisionAt(actor.transform.position))) return;
   bool fox=actor!=null&&actor.Species==PrototypeSpecies.Fox;
   if(actor!=null&&!DeveloperLights&&!(fox&&FoxNightVision))
   {
    foliageOverrideCamera=camera;
    foreach(var terrain in Terrain.activeTerrains)
    {
     if(terrain.gameObject.scene!=gameObject.scene)continue;
     terrainFoliageBeforeView.Add(terrain,terrain.drawTreesAndFoliage);
     terrain.drawTreesAndFoliage=false;
    }
   }
   var cmd=CommandBufferPool.Get("Animal view constants");
   Vector3 position=actor!=null?actor.transform.position:Vector3.zero;
   float materialFill=fox&&FoxNightVision?foxMaterialFill:ordinaryMaterialFill;
   cmd.SetGlobalVector("_AnimalVision",new Vector4(visibleRadius,fadeWidth,nightBrightness+(DeveloperLights?0:materialFill),DeveloperLights||(fox&&FoxNightVision)?1:0));
   cmd.SetGlobalFloat("_AnimalLightFadeWidth",localLightFadeWidth);
   cmd.SetGlobalVector("_AnimalPosition",position);
   cmd.SetGlobalColor("_AnimalNightTint",nightTint);
   cmd.SetGlobalVector("_AnimalFox",new Vector4(fox&&FoxNightVision&&!DeveloperLights?1:0,foxBrightness,foxGamma,DeveloperLights?1:0));
   cmd.SetGlobalFloat("_AnimalVisionEnabled",1);
   cmd.SetGlobalVector("_AnimalMaterialTuning",new Vector4(ordinaryMaterialFill,foxMaterialFill,nightRiverBrightness,0));
   int count=0;
   if (!DeveloperLights && !(fox && FoxNightVision))
   {
    foreach (var barrier in revealBarriers)
    {
     if (count == blockerMatrices.Length) break;
     if (barrier == null || !barrier.enabled || !barrier.gameObject.activeInHierarchy || barrier.isTrigger)
      continue;
     Vector3 size = barrier.size;
     if (size.x <= 0 || size.y <= 0 || size.z <= 0) continue;
     blockerMatrices[count++] = Matrix4x4.Scale(new Vector3(1 / size.x, 1 / size.y, 1 / size.z))
        * Matrix4x4.Translate(-barrier.center) * barrier.transform.worldToLocalMatrix;
    }
   }
   cmd.SetGlobalInt("_AnimalBlockerCount",count);cmd.SetGlobalMatrixArray("_AnimalBlockers",blockerMatrices);
   context.ExecuteCommandBuffer(cmd);CommandBufferPool.Release(cmd);
   bool showSky=actor==null||(fox&&FoxNightVision)||actor.Species==PrototypeSpecies.Monkey;
   camera.clearFlags=useFoxSkybox&&!DeveloperLights&&showSky?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
   camera.backgroundColor=DeveloperLights?new Color(0.25f,0.35f,0.5f):Color.black;
  }
  private void RestoreTerrainFoliage()
  {
   foreach(var pair in terrainFoliageBeforeView)
    if(pair.Key!=null)pair.Key.drawTreesAndFoliage=pair.Value;
   terrainFoliageBeforeView.Clear();
   foliageOverrideCamera=null;
  }
  private void AfterCamera(ScriptableRenderContext context,Camera camera){if(camera==foliageOverrideCamera)RestoreTerrainFoliage();var cmd=CommandBufferPool.Get("End animal view");cmd.SetGlobalFloat("_AnimalVisionEnabled",0);context.ExecuteCommandBuffer(cmd);CommandBufferPool.Release(cmd);}
  private void OnDisable(){RenderPipelineManager.beginCameraRendering-=BeforeCamera;RenderPipelineManager.endCameraRendering-=AfterCamera;RestoreTerrainFoliage();Shader.SetGlobalFloat("_AnimalVisionEnabled",0);DeveloperLights=false;FoxNightVision=true;if(daylight!=null)daylight.enabled=false;if(moonlight!=null)moonlight.enabled=false;foreach(var pair in originalShadowModes)if(pair.Key!=null)pair.Key.shadows=pair.Value;ApplyNightFeaturePolicy(true);}
  private void OnDestroy()
  {
   foreach(var pair in originalTerrainMaterials)if(pair.Key!=null)pair.Key.materialTemplate=pair.Value;
   foreach(var material in terrainMaterials)Destroy(material);
   foreach(var m in copies.Values)Destroy(m);
   if(ui!=null)Destroy(ui);
  }
 }
}
