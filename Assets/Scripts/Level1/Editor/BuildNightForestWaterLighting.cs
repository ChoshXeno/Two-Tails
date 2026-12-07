using System.Collections.Generic;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TwoTails.Level1
{
    public sealed partial class BuildNightForest
    {
        private Mesh sheet;
        private Mesh Sheet()
        {
            if (sheet != null) return sheet;
            var m = new Mesh { name = "Water plane" };
            m.vertices = new[] {new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),
                new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            m.uv = new[] {Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            m.triangles = new[] {0,1,2,0,2,3};
            m.RecalculateBounds();
            m.RecalculateNormals();
            sheet = Asset(m,"Water plane");
            return sheet;
        }

        private void BuildWater()
        {
            foreach (var marker in markers.Where(m => m.markerType == MarkerType.WaterZone))
            {
                bool pond=marker.sequenceNumber is 6 or 7;
                bool river=marker.sequenceNumber==11;
                var p=marker.transform.position;
                var size=Vector3.Scale(marker.size,marker.transform.lossyScale);
                // The greybox has a continuous, walkable safety floor across the pond.
                // Keep it and skim a shallow visual surface above the reviewed route.
                if (pond)
                {
                    p.y=15.891f;
                    size.x=Mathf.Min(pond && marker.sequenceNumber == 6 ? 13.8f : 6.4f,size.x);
                    size.z=Mathf.Min(20f,size.z);
                    p.x=marker.sequenceNumber==6 ? 16.25f : 26.70f;
                    p.z=-159.5f;
                }
                if (!pond&&marker.sequenceNumber==8) p.y=12.104f;
                var group=Group(pond?"Otter pond visual sheet":river?"Fast river":"Wheel stream",water);
                group.SetPositionAndRotation(p,Quaternion.Euler(0,marker.transform.eulerAngles.y,0));
                var surface=Visual("Masked water surface",group,Sheet(),pond?calmWater:fastWater);
                surface.localScale=new Vector3(size.x,1f,size.z);
                var strips=new List<Transform>();
                int count=river?24:pond?6:8;
                for(int i=0;i<count;i++)
                {
                    var t=Visual(pond?"Small surface ripple":"Downstream foam",group,Sheet(),foam);
                    t.localPosition=new Vector3(Between(-.44f,.44f)*size.x,.013f,Between(-.37f,.37f)*size.z);
                    t.localRotation=Quaternion.Euler(0,Between(-12f,12f),0);
                    t.localScale=new Vector3(Between(.07f,.18f),1,Between(.65f,pond?1.6f:2.9f));
                    strips.Add(t);
                }
                AddDrift(group,strips,pond?.25f:river?.98f:.7f,pond?.85f:Mathf.Min(3.0f,size.z*.20f));
                mapping.Add($"{marker.QualifiedId} -> {group.name}, render-only at Y {p.y:F3}");
            }

            // The stream is visibly connected at the existing wheel. It stays outside the
            // captive crate carrier and adds no support surface or swimming state.
            for (int i=0;i<7;i++)
            {
                var t=Visual("Waterwheel spill strand",water,Sheet(),i%3==1?foam:fastWater);
                t.position=new Vector3(-17.55f+i*.16f,9.43f,-151.75f+(i%2)*.12f);
                t.rotation=Quaternion.Euler(90,0,0);
                t.localScale=new Vector3(.37f,1f,3.08f+Between(-.2f,.45f));
            }
            var ferry=Existing("Rescue Float");
            if(ferry!=null)
            {
                var wake=Group("Ferry surface ripples",ferry);
                var b=ferry.GetComponent<Renderer>().bounds;
                var s=ferry.lossyScale;
                wake.localScale=new Vector3(1f/s.x,1f/s.y,1f/s.z);
                wake.position=new Vector3(b.center.x,15.907f,b.center.z);
                var strips=new List<Transform>();
                for(int q=0;q<4;q++)
                {
                    var r=Visual("Ferry wake",wake,Sheet(),foam);
                    r.localPosition=new Vector3(-.55f+q*.46f,0,-b.extents.z-.24f);
                    r.localScale=new Vector3(.31f,1,.6f);
                    strips.Add(r);
                }
                AddDrift(wake,strips,.47f,.55f);
            }
        }

        private static void AddDrift(Transform group,List<Transform> strips,float speed,float travel)
        {
            var drift=group.gameObject.AddComponent<Level1WaterDrift>();
            var p=new SerializedObject(drift);
            var array=p.FindProperty("streaks");
            array.arraySize=strips.Count;
            for(int i=0;i<strips.Count;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=strips[i];
            p.FindProperty("speed").floatValue=speed;
            p.FindProperty("travel").floatValue=Mathf.Max(.2f,travel);
            p.ApplyModifiedPropertiesWithoutUndo();
        }

        private void SetAtmosphere()
        {
            // Panoramic dusk gradient and painted moon with no bloom or render-texture costs.
            const int w=512,h=256;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true) {name="Painted midnight panorama",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float u=x/(float)w,v=y/(float)h;
                float horizon=Mathf.Exp(-Mathf.Pow((v-.49f)*8.0f,2));
                float haze=Mathf.PerlinNoise(u*21f+3f,v*15f);
                var color=Color.Lerp(C("081225"),C("273E64"),horizon*.85f);
                color=Color.Lerp(color,C("58729B"),Mathf.Clamp01((haze-.57f)*2.4f)*horizon*.32f);
                var delta=new Vector2((u-.27f)*2f,v-.67f);
                float dist=delta.magnitude;
                color=Color.Lerp(color,C("617EAA"),Mathf.Exp(-dist*35f)*.46f);
                if(dist<.018f) color=Color.Lerp(C("99B9D7"),C("F3E9CE"),.28f+haze*.68f);
                if(v>.54f && random.NextDouble()<.0008 && dist>.035f) color=Color.Lerp(color,C("BDD0E8"),.8f);
                pixels[y*w+x]=color;
            }
            tex.SetPixels(pixels);
            tex.Apply(true,false);
            var skyAsset=Asset(tex,"Painted midnight panorama");
            var sky=new Material(Shader.Find("Skybox/Panoramic")) { name="Night Forest Panorama" };
            sky.SetTexture("_MainTex",skyAsset);
            sky.SetFloat("_Exposure",.88f);
            AssetDatabase.CreateAsset(sky,AssetDatabase.GenerateUniqueAssetPath($"{ArtPath}/Night Forest Panorama.mat"));
            RenderSettings.skybox=sky;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=C("4D638E")*.32f;
            var night=preexisting.Select(t=>t.GetComponent<PrototypeNightEnvironment>()).FirstOrDefault(n=>n!=null);
            if(night!=null)
            {
                var p=new SerializedObject(night);
                p.FindProperty("keyboardOnlyDiagnostics").boolValue=true;
                p.FindProperty("useFoxSkybox").boolValue=true;
                p.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
