using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TwoTails.Level1
{
    public static class ApplyLevel1Feedback
    {
        private static BlockoutMarker[] markers;
        private static Transform root;
        private static Material stone, wood;
        private static readonly Vector2[] A = {
            new(.28f,.93f),new(.46f,.81f),new(.56f,.87f),new(.86f,.76f),new(.15f,.63f),new(.42f,.67f),
            new(.77f,.63f),new(.40f,.39f),new(.56f,.45f),new(.25f,.33f),new(.12f,.24f),new(.04f,.11f),
            new(.27f,.16f),new(.40f,.12f),new(.58f,.26f),new(.74f,.20f),new(.92f,.12f) };
        private static readonly Vector2[] B = {
            new(.02f,.62f),new(.08f,.36f),new(.04f,.23f),new(.20f,.22f),new(.20f,.07f),new(.32f,.03f),
            new(.36f,.25f),new(.49f,.13f),new(.50f,.27f),new(.46f,.48f),new(.51f,.67f),new(.61f,.36f),
            new(.69f,.48f),new(.68f,.09f),new(.81f,.06f),new(.96f,.48f),new(.94f,.78f),new(.75f,.82f) };
        private static readonly Vector2[] Islands = { new(.28f,.78f),new(.30f,.50f),new(.63f,.69f),new(.82f,.42f) };

        public static string Save()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.name != "Level1_DetailedPlayableGreybox")
                throw new InvalidOperationException("Open the current detailed Level 1 scene in Edit Mode.");
            if (scene.GetRootGameObjects().Any(go => go.name == "Playtest Feedback Pass"))
                throw new InvalidOperationException("This pass is already applied.");
            markers = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<BlockoutMarker>(true)).ToArray();
            var traversal = scene.GetRootGameObjects().Select(go => go.GetComponent<Level1Traversal>()).First(c => c != null);
            var loop = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Level1CrateLoop>(true)).Single();
            var night = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PrototypeNightEnvironment>(true)).Single();
            foreach(var pair in new[]{(15,"stone"),(16,"elevator"),(18,"pattern"),(19,"cable"),(20,"pattern"),(21,"pattern")})
                Require(MarkerType.PuzzlePlaceholder,pair.Item1,pair.Item2);
            foreach(var pair in new[]{(52,"elevator"),(69,"shore"),(70,"cable"),(37,"switch"),(38,"other side"),(59,"all sides"),(66,"pattern match")})
                Require(MarkerType.Geometry,pair.Item1,pair.Item2);
            root = new GameObject("Playtest Feedback Pass").transform;
            stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/prototype/Materials/PrototypeBasinStone.mat");
            wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/prototype/Materials/PrototypeDamWood.mat");

            WireLever(traversal,"foxLever",15,"Switch River Stones");
            WireLever(traversal,"riverReturnLever",16,"Call River Elevator");
            WireLever(traversal,"canopyLever",19,"Call Cable Trolley");
            var elevator = M(MarkerType.Geometry,52).transform;
            DisableOldMover(traversal,"riverLift",elevator);
            var elevatorTop = FindByNotes("a platform", elevator.position, true);
            var upper = Marker("Elevator upper stop", new Vector3(elevator.position.x,
                elevatorTop.max.y - BoundsOf(elevator).extents.y,elevator.position.z), root);
            SetMotion(traversal,"riverLift",elevator,upper,false,2.5f,2);
            var trolley = M(MarkerType.Geometry,70).transform;
            DisableOldMover(traversal,"canopyCar",trolley);
            var nearDeck=BoundsOf(M(MarkerType.Geometry,48).transform);
            var farDeck=BoundsOf(M(MarkerType.Geometry,49).transform);
            var trolleyBounds=BoundsOf(trolley);
            trolley.position = new Vector3(farDeck.min.x-trolleyBounds.extents.x+.05f,farDeck.max.y-trolleyBounds.extents.y,
                Mathf.Clamp(trolley.position.z,farDeck.min.z+.7f,farDeck.max.z-.7f));
            var nearStop=Marker("Trolley boarding stop",new Vector3(nearDeck.min.x-trolleyBounds.extents.x+.05f,
                nearDeck.max.y-trolleyBounds.extents.y, nearDeck.center.z),root);
            SetMotion(traversal,"canopyCar",trolley,nearStop,false,3.2f,1.8f);

            var nearBank=BoundsOf(M(MarkerType.Geometry,37).transform);
            var farBank=BoundsOf(M(MarkerType.Geometry,38).transform);
            float waterY = Mathf.Min(nearBank.max.y,farBank.max.y)-.55f;
            BuildRiver(traversal,nearBank,farBank,waterY);
            BuildPattern(traversal);
            AddClimbTree();
            var ferry = Read<Transform>(traversal,"ferry.mover");
            var shore=BoundsOf(M(MarkerType.Geometry,69).transform);
            var ferryBounds=BoundsOf(ferry);
            Vector3 exit=new Vector3(shore.center.x,shore.max.y-ferryBounds.extents.y,shore.max.z+ferryBounds.extents.z-.08f);
            SetMotion(traversal,"ferry",ferry,Marker("Geometry 69 unload",exit,root),false,2,1.4f);
            var summit=Read<BoxCollider>(traversal,"summit");
            var beaver=summit.transform.parent.GetComponentsInChildren<Animator>(true).First().transform;
            Ref(traversal,"beaver",beaver);
            ApplyCrates(loop);
            var light=Marker("Subtle Moonlight",Vector3.zero,root).gameObject.AddComponent<Light>();
            light.type=LightType.Directional;
            var n=new SerializedObject(night);
            n.FindProperty("moonlight").objectReferenceValue=light;
            n.FindProperty("moonIntensity").floatValue=.075f;
            n.ApplyModifiedPropertiesWithoutUndo();

            var zones=markers.Where(m=>m.markerType==MarkerType.PuzzleZone).Select(m =>
            {
                var box=Marker("Local fall limit "+m.sequenceNumber,m.transform.position,root).gameObject.AddComponent<BoxCollider>();
                box.transform.rotation=m.transform.rotation;
                box.isTrigger=true;
                box.size=Vector3.Scale(m.size,Abs(m.transform.lossyScale));
                return box;
            }).ToArray();
            foreach(var player in scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Level1FallRule>(true)))
                Refs(player,"puzzleZones",zones);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Could not save Level 1 feedback wiring");
            return $"Saved marker-based changes and {zones.Length} local fall zones";
        }
        private static void WireLever(Level1Traversal traversal,string field,int id,string name)
        {
            var marker=M(MarkerType.PuzzlePlaceholder,id);
            var old=Read<Transform>(traversal,field);
            if(old!=null && old!=marker.transform) old.gameObject.SetActive(false);
            marker.gameObject.SetActive(true);
            foreach(var collider in marker.GetComponentsInChildren<Collider>())collider.enabled=false;
            var control=Marker(name,marker.transform.position,root);
            var body=Shape("Lever base",PrimitiveType.Cube,control.position-Vector3.up*.38f,new Vector3(.66f,.2f,.55f),control,stone);
            var arm=Shape("Lever handle",PrimitiveType.Cube,control.position,new Vector3(.12f,.7f,.12f),control,wood);
            arm.Rotate(25,0,0);
            Object.DestroyImmediate(body.GetComponent<Collider>());Object.DestroyImmediate(arm.GetComponent<Collider>());
            Ref(traversal,field,control);
        }
        private static void BuildRiver(Level1Traversal traversal, Bounds near, Bounds far, float water)
        {
            var group=Marker("E03 River Field",Vector3.zero,root);
            Vector3 At(Vector2 uv,float y)=>new(Mathf.Lerp(near.min.x,near.max.x,uv.x),y,Mathf.Lerp(near.min.z,far.max.z,uv.y));
            var islands=Islands.Select(uv=>At(uv,water+.56f)).ToArray();
            var record=new List<string>{"Group,Name,X,Y,Z,SubmergedY"};
            string Row(string kind,string name,Vector3 p,float low)=>FormattableString.Invariant($"{kind},{name},{p.x:F3},{p.y:F3},{p.z:F3},{low:F3}");
            var used=new List<Vector3>();
            for(int i=0;i<islands.Length;i++)
            {
                var p=islands[i];
                var name="Tree Island "+(i+1);
                Shape(name,PrimitiveType.Cube,p-Vector3.up*.23f,new Vector3(3.2f,.46f,3.4f),group,stone);
                Shape(name+" Trunk",PrimitiveType.Cylinder,p+Vector3.up*2,new Vector3(.85f,2,.85f),group,wood);
                var platform=Shape(name+" Branch",PrimitiveType.Cube,p+new Vector3(0,2.52f,.6f),new Vector3(2.8f,.25f,2.3f),group,wood);
                AddClimbFace(p+new Vector3(0,1.45f,.56f),Quaternion.identity,new Vector3(1.5f,3,.13f),p+new Vector3(0,2.66f,.34f),group);
                record.Add(Row("Island",name,p,p.y));
            }
            AddRope(Vector3.Lerp(islands[1],islands[0],.45f)+Vector3.up*5.8f,5.5f,group,"Left-route Vine");
            AddRope(Vector3.Lerp(islands[3],islands[2],.5f)+Vector3.up*5.8f,5.5f,group,"East Branch Vine");

            var so=new SerializedObject(traversal);
            var old=so.FindProperty("stones");
            for(int i=0;i<old.arraySize;i++)
            {
                var mover=old.GetArrayElementAtIndex(i).FindPropertyRelative("mover").objectReferenceValue as Transform;
                if(mover!=null) mover.gameObject.SetActive(false);
            }
            var list=new List<(Transform,Transform,bool)>();
            for(int g=0;g<2;g++)
            {
                var positions=g==0?A:B;
                var tint=new Material(stone){color=g==0?new Color(.39f,.54f,.66f):new Color(.66f,.47f,.29f)};
                string materialPath=$"Assets/Scripts/Level1/RiverGroup{g}.mat";
                var existing=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(existing==null)AssetDatabase.CreateAsset(tint,materialPath);else{Object.DestroyImmediate(tint);tint=existing;}
                for(int j=0;j<positions.Length;j++)
                {
                    if(g==0 && (j==4 || j==5 || j==6)) continue;
                    var raised=At(positions[j],water+.32f);
                    bool Near(Vector3 a,Vector3 b,float threshold)=>Vector2.Distance(new(a.x,a.z),new(b.x,b.z))<threshold;
                    if(islands.Any(x=>Near(x,raised,2.85f))||used.Any(x=>Near(x,raised,1.7f)))continue;
                    if(Mathf.Abs(raised.z-near.min.z)<.85f||Mathf.Abs(raised.z-far.max.z)<.85f)continue;
                    used.Add(raised);
                    bool crossover = g == 0 && (j == 9 || j == 14);
                    bool groupA = g == 0 && !crossover;
                    string name = crossover ? $"Group B Crossover {j+1}" : $"Group {(groupA?"A":"B")} Stone {j+1}";
                    Vector3 low=raised-Vector3.up*2.4f;
                    var mover=Shape(name,PrimitiveType.Cube,groupA?raised:low,new Vector3(2,.45f,2),group,tint);
                    list.Add((mover,Marker(name+" Alternate",groupA?low:raised,group),false));
                    record.Add(Row(groupA?"A":"B",name,raised,low.y));
                }
            }
            var groupBMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scripts/Level1/RiverGroup1.mat");
            foreach(var motion in list)
                if(motion.Item1.name.Contains("Crossover")) motion.Item1.GetComponent<Renderer>().sharedMaterial=groupBMaterial;
            old.arraySize=list.Count;
            for(int i=0;i<list.Count;i++)
                MotionAt(old.GetArrayElementAtIndex(i),list[i].Item1,list[i].Item2,false,1.5f,1.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            File.WriteAllLines("Docs/Level1_River_Coordinates.csv",record);
        }
        private static void BuildPattern(Level1Traversal traversal)
        {
            var pattern=Marker("E07 Symbol Controls and Logs",Vector3.zero,root);
            var wall=BoundsOf(M(MarkerType.Geometry,66).transform);
            var takeoff=BoundsOf(M(MarkerType.Geometry,44).transform);
            var overlook=BoundsOf(M(MarkerType.Geometry,43).transform);
            var prior=new SerializedObject(traversal);
            foreach(string field in new[]{"symbolPlates","symbolLogs"})
            {
                var p=prior.FindProperty(field);
                for(int i=0;i<p.arraySize;i++)
                {
                    var item=p.GetArrayElementAtIndex(i);
                    if(field=="symbolLogs")item=item.FindPropertyRelative("mover");
                    if(item.objectReferenceValue is Component c && c!=null)c.gameObject.SetActive(false);
                }
            }
            var oldPattern=GameObject.Find("L1-E07 Pattern Match");
            if(oldPattern!=null)oldPattern.SetActive(false);
            string[] labels={"Triangle","Circle","Square"};
            int[] ids={20,21,18};
            var plates=new BoxCollider[6];
            for(int i=0;i<6;i++)
            {
                Vector3 p;
                if(i<3)
                {
                    var source=M(MarkerType.PuzzlePlaceholder,ids[i]);
                    p=source.transform.position;
                    p.y=(i==2?BoundsOf(M(MarkerType.Geometry,45).transform).max.y:takeoff.max.y)+.04f;
                    source.gameObject.SetActive(false);
                }
                else p=new Vector3(overlook.min.x+1.2f+(i-3)*1.5f,overlook.max.y+.04f,overlook.min.z+1.15f);
                var plate=Shape((i<3?"Start ":"Finish ")+labels[i%3],PrimitiveType.Cube,p,new Vector3(1,.08f,1),pattern,stone);
                plate.GetComponent<Collider>().enabled=false;
                plates[i]=Marker("Symbol sensor",p+Vector3.up*.38f,pattern).gameObject.AddComponent<BoxCollider>();
                plates[i].isTrigger=true;plates[i].size=new Vector3(1.05f,.95f,1.05f);
                Label(labels[i%3], p+Vector3.up*.24f,pattern);
            }
            Refs(traversal,"symbolPlates",plates);
            int[] symbols={0,1,0,2,1,2,0};
            float[] t={.08f,.21f,.35f,.49f,.63f,.77f,.91f};
            var so=new SerializedObject(traversal);
            var logs=so.FindProperty("symbolLogs");
            logs.arraySize=7;
            for(int i=0;i<7;i++)
            {
                float y = PatternTop(i, takeoff.max.y, overlook.max.y);
                var extended=new Vector3(wall.min.x-1.9f,y-.24f,Mathf.Lerp(takeoff.max.z,overlook.min.z,t[i]));
                var retracted=extended+Vector3.right*4.1f;
                var body=Marker($"Log {i+1} {labels[symbols[i]]}",retracted,pattern);
                var mesh=Shape("Cylinder",PrimitiveType.Cylinder,retracted,new Vector3(.48f,2.35f,2.7f),body,wood);
                mesh.Rotate(0,0,90);
                Object.DestroyImmediate(mesh.GetComponent<Collider>());
                var walk=body.gameObject.AddComponent<BoxCollider>();
                walk.size=new Vector3(4.6f,.48f,2.65f);
                var p=logs.GetArrayElementAtIndex(i);
                MotionAt(p,body,Marker("Extended",extended,pattern),false,2.6f,3f);
                p.FindPropertyRelative("releaseDelay").floatValue=2.6f;
                p.FindPropertyRelative("retractSpeed").floatValue=.5f;
                p.FindPropertyRelative("symbol").intValue=symbols[i];
                Label(labels[symbols[i]],body.position+new Vector3(-2.2f,.38f,0),body);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static float PatternTop(int index, float lower, float upper) =>
            index < 3 ? lower + .2f + index * .43f :
                Mathf.Lerp(lower + 1.06f, upper - .64f, (index - 2) / 4f);
        private static void AddClimbTree()
        {
            var tree=M(MarkerType.Geometry,59).transform;
            var b=BoundsOf(tree);
            var former=Object.FindObjectsByType<PrototypeClimbSurface>(FindObjectsInactive.Include)
                .Where(c=>c.gameObject.scene==tree.gameObject.scene && (c.transform.position-tree.position).sqrMagnitude<30f).ToArray();
            foreach(var old in former)old.gameObject.SetActive(false);
            var group=Marker("E05 Climbable Tree Faces",tree.position,root);
            float top=b.max.y+.08f;
            Shape("Tree Crown Landing",PrimitiveType.Cube,new Vector3(b.center.x,top-.1f,b.center.z),
                new Vector3(b.size.x+1f,.2f,b.size.z+1f),group,wood);
            for(int i=0;i<4;i++)
            {
                var rotation=Quaternion.Euler(0,i*90,0);
                var outward=rotation*Vector3.forward;
                float distance=i%2==0?b.extents.z:b.extents.x;
                Vector3 p=b.center+outward*(distance+.035f);
                AddClimbFace(p,rotation,new Vector3((i%2==0?b.size.x:b.size.z)*.98f,b.size.y,.12f),
                    new Vector3(b.center.x,top+.04f,b.center.z)+outward*.35f,group);
            }
        }
        private static void ApplyCrates(Level1CrateLoop loop)
        {
            var pivot=Read<Transform>(loop,"seesawPivot");
            var deck=pivot.GetComponentInChildren<BoxCollider>();
            if(deck==null)throw new InvalidOperationException("Missing physical seesaw deck.");
            // Move the fixed bearing toward the tail, while preserving the beam's authored centre in XZ.
            var beam=deck.transform;
            var position=beam.position;
            pivot.position=new Vector3(position.x,10.0f,position.z+3.9f);
            beam.position=new Vector3(position.x,9.85f,position.z);
            var baseNode=Shape("Fixed Stone Fulcrum",PrimitiveType.Cube,pivot.position-Vector3.up*.82f,new Vector3(2.5f,1.35f,.75f),root,stone);
            baseNode.GetComponent<Collider>().enabled=false;
            AddRamp("Crate Loading Bevel",beam.position+new Vector3(0,-1.42f,13.2f),beam.position+new Vector3(0,.16f,9f),2.7f,root);
            var carrier=Shape("Waterwheel Cargo Pallet",PrimitiveType.Cube,Read<BoxCollider>(loop,"wheelIntake").transform.position-Vector3.up*.55f,
                new Vector3(1.3f,.15f,1.3f),root,wood);
            Object.DestroyImmediate(carrier.GetComponent<Collider>());
            Ref(loop,"wheelCarrier",carrier);
            foreach(var zone in root.gameObject.scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Transform>(true)))
                if(zone.name.StartsWith("Bridge Plate P",StringComparison.Ordinal) && zone.TryGetComponent<Collider>(out var c))
                    c.enabled=false;
        }
        private static void AddRamp(string name,Vector3 a,Vector3 b,float width,Transform parent)
        {
            var t=Shape(name,PrimitiveType.Cube,(a+b)*.5f,new Vector3(width,.18f,Vector3.Distance(a,b)+.12f),parent,wood);
            t.rotation=Quaternion.LookRotation(b-a);
        }
        private static void AddClimbFace(Vector3 point,Quaternion rotation,Vector3 size,Vector3 landing,Transform parent)
        {
            var face=Marker("Climb Face",point,parent);
            face.rotation=rotation;
            var surface=face.gameObject.AddComponent<PrototypeClimbSurface>();
            face.GetComponent<BoxCollider>().size=size;
            var so=new SerializedObject(surface);
            so.FindProperty("front").vector3Value=Vector3.forward;
            so.FindProperty("landing").objectReferenceValue=Marker("Climb Landing",landing,parent);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void AddRope(Vector3 anchor,float length,Transform parent,string name)
        {
            var holder=Marker(name,anchor,parent);
            var visual=Shape("Rope Visual",PrimitiveType.Cube,anchor-Vector3.up*length*.5f,new Vector3(.12f,length,.12f),holder,wood);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            TwoTails.Editor.PrototypeRopeCourseSetup.ConfigureRope(holder.gameObject, visual, length, false);
        }
        private static void Label(string name,Vector3 pos,Transform parent)
        {
            var label=Marker(name,pos,parent).gameObject.AddComponent<TextMesh>();
            label.text=name;label.fontSize=42;label.characterSize=.016f;label.anchor=TextAnchor.MiddleCenter;
            label.transform.rotation=Quaternion.Euler(65,0,0);
        }
        private static BlockoutMarker M(MarkerType type,int id)=>markers.Single(m=>m.markerType==type&&m.sequenceNumber==id);
        private static void Require(MarkerType type,int id,string content)
        {
            if((M(type,id).designNotes??"").IndexOf(content,StringComparison.OrdinalIgnoreCase)<0)
                throw new InvalidOperationException($"{type}/{id} does not match {content}");
        }
        private static Bounds FindByNotes(string content,Vector3 point,bool above)=>markers
            .Where(m=>m.markerType==MarkerType.Geometry&&(m.designNotes??"").IndexOf(content,StringComparison.OrdinalIgnoreCase)>=0&&m.TryGetComponent<Renderer>(out _))
            .Select(m=>BoundsOf(m.transform)).Where(b=>!above||b.max.y>point.y+3)
            .OrderBy(b=>Vector3.ProjectOnPlane(b.center-point,Vector3.up).sqrMagnitude).First();
        private static Bounds BoundsOf(Transform t)=>t.GetComponent<Renderer>().bounds;
        private static Vector3 Abs(Vector3 v)=>new(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
        private static Transform Marker(string name,Vector3 pos,Transform parent)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=pos;return t;
        }
        private static Transform Shape(string name,PrimitiveType type,Vector3 pos,Vector3 size,Transform parent,Material material)
        {
            var t=GameObject.CreatePrimitive(type).transform;t.name=name;t.SetParent(parent,false);
            t.position=pos;t.localScale=size;t.GetComponent<Renderer>().sharedMaterial=material;return t;
        }
        private static T Read<T>(Component c,string name) where T:Object=>new SerializedObject(c).FindProperty(name).objectReferenceValue as T;
        private static void Ref(Component c,string field,Object value)
        {
            var so=new SerializedObject(c);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Refs(Component c,string field,Object[] values)
        {
            var so=new SerializedObject(c);var p=so.FindProperty(field);p.arraySize=values.Length;
            for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void DisableOldMover(Component c,string motion,Transform replacement)
        {
            var old=Read<Transform>(c,motion+".mover");
            if(old!=null&&old!=replacement)old.gameObject.SetActive(false);
        }
        private static void SetMotion(Component c,string field,Transform mover,Transform target,bool state,float speed,float acceleration)
        {
            var so=new SerializedObject(c);MotionAt(so.FindProperty(field),mover,target,state,speed,acceleration);so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void MotionAt(SerializedProperty p,Transform mover,Transform target,bool state,float speed,float acceleration)
        {
            p.FindPropertyRelative("mover").objectReferenceValue=mover;
            p.FindPropertyRelative("destination").objectReferenceValue=target;
            p.FindPropertyRelative("activeAtStart").boolValue=state;
            p.FindPropertyRelative("speed").floatValue=speed;
            p.FindPropertyRelative("acceleration").floatValue=acceleration;
        }
    }
}
