using System;
using System.Collections.Generic;
using System.Linq;
using TwoTails.Blockout;
using UnityEditor;
using UnityEngine;

namespace TwoTails.Level1
{
    public sealed partial class BuildNightForest
    {
        private void DressMechanisms()
        {
            foreach (var target in preexisting)
            {
                if (!target.gameObject.activeInHierarchy || !target.TryGetComponent<MeshRenderer>(out var r)) continue;
                string name = target.name;
                string parent = target.parent == null ? "" : target.parent.name;
                if (name.StartsWith("Weight 2 Crate "))
                {
                    var b = r.bounds;
                    if (Dress("Cedar crate shell", "gameplay/woodenCrate", target, b.center, b.size) != null) r.enabled = false;
                    mapping.Add($"PuzzlePlaceholder/{(name.EndsWith("1") ? 24 : 25)} -> {name}/Cedar crate shell");
                }
                else if (name == "Rescue Float")
                {
                    var b = r.bounds;
                    for (int i = 0; i < 4; i++)
                        Dress($"Lashed flotation log {i + 1}", "gameplay/woodLog", target,
                            b.center + Vector3.forward * ((i - 1.5f) * b.size.z / 4f),
                            new Vector3(b.size.z / 4f * .96f, b.size.y, b.size.x), 90);
                    Skin(target, wood, woodDark, "E06 ferry deck and float");
                }
                else if (name == "Waterwheel Visual")
                {
                    var origin = target.position;
                    var rotor = Group("Radial timber rotor", target);
                    // Counter inherited scaling so the spokes are in metres before the game rotates the rotor.
                    var s = target.lossyScale;
                    rotor.localScale = new Vector3(1/s.x, 1/s.y, 1/s.z);
                    for (int i = 0; i < 14; i++)
                    {
                        Vector3 a = origin + Quaternion.AngleAxis(360f * i/14f, Vector3.right) * Vector3.up * 2.05f;
                        Vector3 b = origin + Quaternion.AngleAxis(360f * (i+1)/14f, Vector3.right) * Vector3.up * 2.05f;
                        Timber("Outer felloes", rotor, a, b, .42f, .20f, woodDark);
                        Timber("Oak spoke", rotor, origin + (a-origin)*.12f, a, .18f, .16f, wood);
                        Timber("Water paddle", rotor, a-Vector3.right*.36f, a+Vector3.right*.36f, .28f, .13f, wood);
                    }
                    Timber("Axle", rotor, origin-Vector3.right*.50f, origin+Vector3.right*.50f, .56f,.56f,metal);
                    r.enabled = false;
                    Timber("West frame post", structuresByZone[4], origin + new Vector3(-.58f,-2.4f,0),
                        origin + new Vector3(-.58f,.22f,0),.27f,.27f,woodDark);
                    Timber("East frame post", structuresByZone[4], origin + new Vector3(.58f,-2.4f,0),
                        origin + new Vector3(.58f,.22f,0),.27f,.27f,woodDark);
                }
                else if (name == "Rope Visual") r.sharedMaterial = vine;
                else if (name.StartsWith("Ramp Segment ") || name == "Seesaw Walkable Beam" ||
                         name.Contains("Counterweight Bay") || name == "Counterweight Tail Guard" ||
                         name == "Waterwheel Cargo Pallet" || name.StartsWith("Canopy walk") ||
                         name == "Cylinder" && parent.StartsWith("Log "))
                    Skin(target, wood, woodDark, name);
                else if (name.StartsWith("Group A Stone") || name.StartsWith("Group B Stone") || name.StartsWith("Group B Crossover"))
                {
                    var accent = r.sharedMaterial == null ? moss : r.sharedMaterial;
                    Skin(target, accent, rock, name);
                    var b = r.bounds;
                    string key = name.StartsWith("Group A") ? "rock/stoneslab" : "rock/singleStoneDecoVariant";
                    Dress("Submerged textured stone flank", key, target,
                        b.center + Vector3.down*.32f, Vector3.Scale(b.size,new Vector3(.88f,1.35f,.88f)), Between(0,360));
                }
                else if (name.StartsWith("Tree Island ") && !name.EndsWith("Trunk") && !name.EndsWith("Branch"))
                {
                    Skin(target, moss, rock, name);
                    AddSkirt(target, rocksByZone[3], 2.0f, name);
                }
                else if (name.StartsWith("Tree Island ") && name.EndsWith("Trunk"))
                {
                    var b = r.bounds;
                    if (Dress("Rooted island tree", "tree/treeVariant1", target, b.center + Vector3.up*1.45f,
                        new Vector3(2.75f,b.size.y+3.4f,2.65f)) != null) r.enabled = false;
                }
                else if (name.EndsWith("Branch") && name.StartsWith("Tree Island ")) Skin(target, wood, bark, name);
                else if (name.StartsWith("Bridge Plate ") || name.StartsWith("Start ") && parent.Contains("Symbol") ||
                         name.StartsWith("Finish ") && parent.Contains("Symbol"))
                    Skin(target, moss, metal, name);
                else if (name.Contains("crate transition",StringComparison.OrdinalIgnoreCase) ||
                         name.Contains("Landing") && !parent.StartsWith("L1-E02") && r.sharedMaterial?.name == "PrototypeBasinStone" ||
                         name is "P1 entry sill" or "P2 entry sill" or "Fixed Stone Fulcrum" or "Crate Loading Bevel" or "Bridge deck seam bevel")
                    Skin(target,moss,rock,name);
                else if (name.Contains("Vine Face",StringComparison.OrdinalIgnoreCase))
                    Skin(target,vine,vine,name);
            }

            foreach (int id in new[] { 55, 56, 57, 58, 59 })
            {
                var t = geometry[id].transform;
                var b = t.GetComponent<Renderer>().bounds;
                int zone = EventFor(id);
                float extra = zone == 9 ? 3.8f : 1.5f;
                Dress("Ancient cedar crown", "tree/canopy", plantsByZone[zone],
                    new Vector3(b.center.x,b.max.y+extra+2.65f,b.center.z),
                    zone == 9 ? new Vector3(13f,6.2f,12f) : new Vector3(7f,4.4f,7f), Between(0,360));
                Dress("Bark facing", "tree/trunk", t,
                    b.center, new Vector3(b.size.x*.88f,b.size.y*.98f,b.size.z*.88f));
                // Supporting branches stay above the existing playable decks and vine swing envelope.
                Dress("Upper skeletal branches", "tree/branch", plantsByZone[zone],
                    b.center + Vector3.up*(b.extents.y+extra), new Vector3(b.size.x*2.03f,1.25f,b.size.z*1.9f), Between(0,360));
            }

            foreach (string name in new[] {"Switch River Stones", "Call River Elevator", "Call Cable Trolley"})
            {
                var root = Existing(name);
                if (root == null) continue;
                foreach (Transform child in root)
                    if (child.TryGetComponent<MeshRenderer>(out var renderer))
                        renderer.sharedMaterial = child.name.Contains("handle") ? metal : woodDark;
            }
            var lift = geometry[52].transform;
            var trolley = geometry[70].transform;
            Hoist(lift, "River hoist", false);
            Hoist(trolley, "Cable trolley", true);
            var cableEnd = Existing("Canopy car destination");
            var traversal = preexisting.Select(t => t.GetComponent<Level1Traversal>()).FirstOrDefault(t => t != null);
            if (cableEnd == null && traversal != null)
                cableEnd = new SerializedObject(traversal).FindProperty("canopyCar.destination")?.objectReferenceValue as Transform;
            if (cableEnd != null)
                Timber("Overhead tension cable", structuresByZone[9], trolley.position+Vector3.up*3.0f,
                    cableEnd.position+Vector3.up*3.0f, .075f,.075f,metal);
        }

        private void Hoist(Transform movingDeck, string label, bool wide)
        {
            var bounds = movingDeck.GetComponent<Renderer>().bounds;
            var rig = Group(label + " wood and cable fittings", movingDeck);
            var p = bounds.center;
            var a = new Vector3(bounds.min.x + .16f,bounds.max.y,bounds.min.z+.19f);
            var b = new Vector3(bounds.max.x - .16f,bounds.max.y,bounds.min.z+.19f);
            Timber("Rear post A",rig,a,a+Vector3.up*2.46f,.12f,.12f,woodDark);
            Timber("Rear post B",rig,b,b+Vector3.up*2.46f,.12f,.12f,woodDark);
            Timber("Upper lintel",rig,a+Vector3.up*2.46f,b+Vector3.up*2.46f,.17f,.17f,wood);
            if (wide)
                Timber("Pulley mast",rig,p+Vector3.up*2.4f,p+Vector3.up*3.0f,.25f,.25f,metal);
        }

        private void SetDress()
        {
            // Off-route compositions are anchored to surveyed zones rather than sprinkled across the playfield.
            var grove = new (int id, Vector3 point, int count, float radius)[]
            {
                (1,new(-7,21.3f,-4),6,2.5f),(1,new(8,21.3f,-6),6,2.0f),
                (2,new(5,5,-28),11,7),(2,new(-34,4,-26),9,7),
                (3,new(-46,4.6f,-66),8,3),(3,new(-5,4.3f,-83),8,3),
                (4,new(5.7f,8.4f,-131),6,2),(4,new(-10.5f,8.4f,-142),5,2),
                (5,new(-13,12,-194),9,2),(5,new(-13,12,-230),8,2),
                (6,new(12.5f,15.86f,-175),6,2),(6,new(29.7f,15.86f,-140),7,3),
                (7,new(35.7f,19.55f,-186),6,2),(7,new(48,27.7f,-160),6,2),
                (8,new(44,25.8f,-135),4,1.55f),
                (9,new(53.5f,39.4f,-154),5,2),(9,new(51.5f,41.23f,-192),5,2),
                (10,new(30.9f,40.95f,-207),7,2),(10,new(50.5f,40.95f,-210),7,2)
            };
            var exclusion = markers.Where(m => m.markerType is MarkerType.VegetationExclusion or MarkerType.CameraClearance).ToArray();
            Physics.SyncTransforms();
            foreach (var (id,point,count,radius) in grove)
                for (int i=0;i<count;i++)
                {
                    float angle=i*2.39996f+Between(-.18f,.18f);
                    float spread=Between(radius*.35f,radius);
                    Vector3 p=point+new Vector3(Mathf.Cos(angle)*spread,0,Mathf.Sin(angle)*spread);
                    bool tree=i%3==0;
                    if (exclusion.Any(m => InMarker(m,p)) ||
                        reserved.Any(d => Vector3.Distance(d.position,p) < (tree ? 1.15f : .4f))) continue;
                    bool floor=Physics.Raycast(p+Vector3.up*1.6f,Vector3.down,out var ground,3.0f,~0,QueryTriggerInteraction.Ignore);
                    if (!floor && id is not (2 or 3)) continue;
                    if (floor) p.y=ground.point.y;
                    if (tree)
                    {
                        float size=Between(4.2f,8.0f);
                        Dress("Blue cedar silhouette", i%2==0 ? "tree/tallTree" : "tree/treeVariant1", plantsByZone[id],
                            p+Vector3.up*size*.47f,new Vector3(size*.49f,size,size*.46f),Between(0,360));
                        Dress("Rooted moss boulder", "rock/BoulderVariant1", rocksByZone[id], p+Vector3.up*.18f,
                            new Vector3(1.5f,.7f,1.16f),Between(0,360));
                    }
                    else
                    {
                        string asset=i%5==0 ? "vegetation/mushroom" : i%4==0 ? "vegetation/bushes" : "vegetation/grasstuff";
                        float size=Between(.46f,1.14f);
                        Dress("Edge understory",asset,plantsByZone[id],p+Vector3.up*.27f,
                            new Vector3(size,size*.62f,size*.85f),Between(0,360));
                    }
                    reserved.Add((p, tree ? 1.5f : .43f));
                }

            foreach (var marker in markers.Where(m => m.markerType == MarkerType.VegetationZone))
            {
                int zone=marker.sequenceNumber==5 ? 6 : marker.sequenceNumber==6 ? 7 : 5;
                Vector3 p=marker.transform.position;
                Dress("Authored forest border", "tree/tallTree",plantsByZone[zone],p+Vector3.up*1.1f,
                    new Vector3(3.3f,7.5f,3.2f),Between(0,360));
                mapping.Add($"{marker.QualifiedId} -> authored forest border");
            }

            for (int side=0;side<2;side++)
                for(int i=0;i<24;i++)
                {
                    float x=side==0 ? Between(-67,-51) : Between(58,76);
                    float z=-242f+i*10.9f+Between(-3.5f,3.5f);
                    // Avoid the downhill viewcone east of the Logging Overlook.
                    if (side==1 && z>-156&&z<-119) continue;
                    float h=Between(7.5f,15f);
                    TreeSilhouette("Horizon conifer",background,new Vector3(x,Between(0,6),z),h,Between(0,360));
                }

            Vector3 sanctuary=new(0,21.42f,4.9f);
            Dress("Sanctuary log gatehouse", "gameplay/beaverWoodCabin",structuresByZone[1],
                sanctuary+new Vector3(0,1.62f,2.3f),new Vector3(6.4f,3.7f,4f),180);
            Dress("Sanctuary west rock", "rock/BoulderVariant1",rocksByZone[1],new Vector3(-7.2f,21.43f,1.2f),new Vector3(3.2f,2.0f,2.9f),30);
            Dress("Ravine buttress", "rock/cliffStoneDecoVariant1",rocksByZone[2],new Vector3(1.7f,9.3f,-28),new Vector3(8.0f,17f,17f),87);
            Dress("Ravine counter face", "rock/tallStone",rocksByZone[2],new Vector3(-29,8,-29),new Vector3(6.0f,15f,9f),-30);

            // Cave entrances keep the exact source mesh silhouette and collision mouth.
            Dress("Cave outer left rock cheek", "rock/tallStone", rocksByZone[5],
                new Vector3(7.6f,22.6f,-195.4f),new Vector3(2.1f,5f,3.5f),30);
            Dress("Cave summit cap", "rock/BoulderVariant1", rocksByZone[5],
                new Vector3(14.3f,26.9f,-191.9f),new Vector3(5.5f,1.8f,4.5f),-15,true);
            Dress("Pattern cliff stone ribs", "rock/stoneWall",rocksByZone[7],
                new Vector3(46.4f,22.9f,-163.0f),new Vector3(3.6f,8f,19.0f),0);

            for(int i=0;i<12;i++)
            {
                float x=54f+Between(0,19f), z=-151f+i*2.6f+Between(-1.1f,1.1f);
                Dress("Felled stump", "tree/roots",plantsByZone[8],new Vector3(x,Between(1.2f,3.1f),z),
                    new Vector3(Between(1.0f,2.2f),.85f,Between(1.0f,2.0f)),Between(0,360));
                if(i%3==0) Dress("Harvested cedar logs", "gameplay/woodLog",structuresByZone[8],
                    new Vector3(x+2,2.4f,z+1),new Vector3(.68f,.76f,3.8f),Between(25,125));
            }
            Timber("Overlook cedar rail",structuresByZone[8],new Vector3(43.7f,26.43f,-140.0f),
                new Vector3(43.7f,26.43f,-134.0f),.10f,.17f,wood);
            for(float z=-140f;z<=-134f;z+=2)
                Timber("Overlook post",structuresByZone[8],new Vector3(43.7f,25.81f,z),
                    new Vector3(43.7f,26.62f,z),.18f,.18f,woodDark);

            Dress("Beaver's hand-built cedar shelter", "gameplay/beaverWoodCabin",structuresByZone[10],
                new Vector3(45.6f,43.34f,-210.0f),new Vector3(6.2f,3.9f,3.45f));
            for (int i=0;i<4;i++)
                Dress("Beaver woodpile", "gameplay/woodLog",structuresByZone[10],
                    new Vector3(49.35f+i*.32f,41.55f,-209.4f),new Vector3(.29f,.38f,1.35f),86f);

            Lantern(1,new Vector3(-3.4f,22.64f,1.9f),false);
            Lantern(1,new Vector3(3.5f,22.64f,1.9f),false);
            Lantern(4,new Vector3(-10.3f,9.76f,-150.0f),true);
            Lantern(8,new Vector3(42.7f,26.65f,-137.1f),false);
            Lantern(9,new Vector3(50.4f,42.24f,-189.0f),false);
            Lantern(10,new Vector3(43.4f,42.76f,-208.25f),true);
        }

        private static bool InMarker(BlockoutMarker marker, Vector3 point)
        {
            var p=marker.transform.InverseTransformPoint(point);
            var h=marker.size*.5f;
            return Mathf.Abs(p.x)<=h.x&&Mathf.Abs(p.y)<=h.y&&Mathf.Abs(p.z)<=h.z;
        }

        private void Lantern(int zone,Vector3 point,bool light)
        {
            Dress("Amber timber lantern","gameplay/lantern",structuresByZone[zone],point,new Vector3(.48f,.70f,.48f));
            Timber("Lantern post",structuresByZone[zone],point+Vector3.down*1.24f,point+Vector3.down*.3f,.14f,.14f,woodDark);
            if (!light) return;
            var obj=Group($"E{zone:00} local amber",lighting);
            obj.position=point+Vector3.up*.11f;
            var lamp=obj.gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.range=5.6f;
            lamp.intensity=4.7f;
            lamp.color=C("FFD09C");
            lamp.shadows=LightShadows.None;
        }

        private Mesh pine;
        private void TreeSilhouette(string name,Transform root,Vector3 position,float height,float yaw)
        {
            if (pine==null)
            {
                var verts=new List<Vector3>();
                var uv=new List<Vector2>();
                var ind=new List<int>();
                for(int tier=0;tier<4;tier++)
                {
                    float y=.15f+tier*.16f, radius=.255f-tier*.046f;
                    for(int j=0;j<7;j++)
                    {
                        float a=j*Mathf.PI*2f/7f, b=(j+1)*Mathf.PI*2f/7f;
                        int k=verts.Count;
                        verts.Add(new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius));
                        verts.Add(new Vector3(0,y+.35f,0));
                        verts.Add(new Vector3(Mathf.Cos(b)*radius,y,Mathf.Sin(b)*radius));
                        uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.right});
                        ind.AddRange(new[]{k,k+1,k+2});
                    }
                }
                pine=MeshAsset("Low detail cedar silhouette",verts,uv,ind);
            }
            var t=Visual(name,root,pine,moss);
            t.position=position;
            t.localScale=Vector3.one*height;
            t.rotation=Quaternion.Euler(0,yaw,0);
        }
    }
}
