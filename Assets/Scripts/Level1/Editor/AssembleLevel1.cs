using System;
using System.Collections.Generic;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using TwoTails.Level1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TwoTails.Level1Authoring
{
    public static class AssembleLevel1
    {
        private const string ScenePath = "Assets/Scenes/Greybox/Level 1 (Night Level)/Level1_DetailedPlayableGreybox.unity";
        private static Transform root;
        private static Material stone, wood;
        private static BlockoutMarker[] markers;
        private static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
        private static BlockoutMarker M(MarkerType type, int id) => markers.Single(m => m.markerType == type && m.sequenceNumber == id);
        private static Vector3 P(MarkerType type, int id) => M(type,id).transform.position;

        public static void Save()
        {
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var donor = EditorSceneManager.OpenPreviewScene("Assets/prototype/Scenes/Prototype_SplitScreen.unity");
            try
            {
                SceneManager.SetActiveScene(scene);
                if (scene.GetRootGameObjects().Any(go => go.name == "Level 1 Gameplay"))
                    throw new InvalidOperationException("Playable scene is already wired.");
                markers = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<BlockoutMarker>(true)).ToArray();
                root = new GameObject("Level 1 Gameplay").transform;
                stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/prototype/Materials/PrototypeBasinStone.mat");
                wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/prototype/Materials/PrototypeDamWood.mat");
                AssignPuzzleIds();
                var systems = Node("Players and Camera");
                var split = Clone(donor.GetRootGameObjects().Select(go => go.GetComponent<PrototypeSplitScreen>()).First(c => c != null), systems);
                var sourcePlayers = donor.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PrototypeMotor>(true)).OrderBy(m => m.name).ToArray();
                var sourceCameras = donor.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PrototypeFollowCamera>(true)).OrderBy(c => c.name).ToArray();
                foreach (var go in scene.GetRootGameObjects())
                    if (go.GetComponent<Camera>() != null ||
                        (go.TryGetComponent<Light>(out var light) && light.type == LightType.Directional))
                        go.SetActive(false);
                Clone(donor.GetRootGameObjects().Select(go => go.GetComponent<UnityEngine.EventSystems.EventSystem>()).First(e => e != null), systems);
                var players = new PrototypeMotor[2];
                var cameras = new PrototypeFollowCamera[2];
                for (int i = 0; i < 2; i++)
                {
                    var sourceSpawn = M(MarkerType.Spawn, i + 1).transform;
                    players[i] = Clone(sourcePlayers[i], systems);
                    players[i].gameObject.SetActive(true);
                    players[i].transform.SetPositionAndRotation(sourceSpawn.position, Quaternion.LookRotation(Vector3.back));
                    players[i].Facing.rotation = players[i].transform.rotation;
                    players[i].gameObject.AddComponent<Level1FallRule>();
                    Refs(players[i].GetComponent<PrototypeInteractor>(), "levers", Array.Empty<Object>());
                    cameras[i] = Clone(sourceCameras[i], systems);
                    cameras[i].gameObject.SetActive(true);
                    Ref(cameras[i],"target",players[i].transform);
                    Ref(cameras[i],"spawnFacing",players[i].Facing);
                    Ref(players[i],"movementCamera",cameras[i].transform);
                }
                Refs(split,"players",players);
                Refs(split,"cameras",cameras);
                var night = systems.gameObject.AddComponent<PrototypeNightEnvironment>();
                var nightSource = donor.GetRootGameObjects().Select(go => go.GetComponent<PrototypeNightEnvironment>()).First(c => c != null);
                EditorUtility.CopySerialized(nightSource,night);
                Ref(night,"daylight",null);
                Ref(night,"moonlight",null);
                Refs(night,"revealBarriers",Array.Empty<Object>());
                var opening = Node("L1-E01 Sanctuary Transition");
                Lamp("Sanctuary glow", V(0,19,1), 12, 18, opening);
                Lamp("Exit spill", V(-1,18,-5), 12, 6, opening);
                Descend();
                var traversal = root.gameObject.AddComponent<Level1Traversal>();
                Refs(traversal,"players",players);
                River(traversal);
                CrateLoop(players);
                Pond(traversal);
                Pattern(traversal);
                Canopy(traversal);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save playable scene");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(donor);
                EditorSceneManager.CloseScene(scene,true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }

        private static void AssignPuzzleIds()
        {
            void Mark(string id, MarkerType type, params int[] numbers)
            {
                foreach (int number in numbers)
                    M(type,number).puzzleId = "L1-E" + id;
            }
            Mark("01",MarkerType.Spawn,1,2);
            Mark("01",MarkerType.RouteCheckpoint,1);
            Mark("02",MarkerType.PuzzleZone,1);
            Mark("03",MarkerType.PuzzleZone,2);
            Mark("03",MarkerType.PuzzlePlaceholder,1,2);
            Mark("04",MarkerType.PuzzlePlaceholder,3,4);
            Mark("05",MarkerType.PuzzlePlaceholder,5,6,7,8,9);
            Mark("06",MarkerType.EventTrigger,1);
            Mark("07",MarkerType.PuzzleZone,3);
            Mark("07",MarkerType.PuzzlePlaceholder,10,12,13);
            Mark("08",MarkerType.Geometry,28);
            Mark("09",MarkerType.PuzzleZone,4);
            Mark("09",MarkerType.PuzzlePlaceholder,14);
            Mark("10",MarkerType.RouteCheckpoint,2);
        }

        private static void Descend()
        {
            var zone = Node("L1-E02 Jump the Gap");
            for (int i = 0; i < 9; i++)
            {
                float f = (i+1)/10f;
                var p = V(Mathf.Lerp(-6,-21,f) + (i%2==0 ? .55f : -.55f),
                    Mathf.Lerp(16,4.9f,f), Mathf.Lerp(-13.8f,-40.4f,f));
                Deck("Landing " + (i+1), p, V(2.6f,.45f,2.25f), zone);
            }
        }

        private static void River(Level1Traversal traversal)
        {
            var zone = Node("L1-E03 Switch the Platform");
            var lever = P(MarkerType.PuzzlePlaceholder,1);
            Ref(traversal,"foxLever",Marker("Switch Stones",lever,zone));
            Ref(traversal,"riverReturnLever",Marker("River Lift",P(MarkerType.PuzzlePlaceholder,2),zone));
            Spiral("Fox tree route",P(MarkerType.Geometry,4),4.9f,15.8f,zone);
            AddVine(M(MarkerType.ClimbableSurface,1).transform.position, V(19.9f,4.55f,.16f),
                Quaternion.identity, Vector3.forward, V(-25.2f,9.86f,-54.4f),zone);
            Deck("Vine crest",V(-25.2f,9.83f,-54.4f),V(19.9f,.22f,1.5f),zone);
            for (int j=0;j<3;j++) Deck("Vine descent "+j,V(-25.2f,8.3f-j*1.55f,-56.2f-j*1.35f),V(4,.4f,1.3f),zone);
            var motions = new List<(Transform,Transform,bool,float)>();
            for (int j=0;j<12;j++)
            {
                var pos = V(-23.4f + Mathf.Sin(j*.8f)*2,4.82f,-61.3f-j*3.15f);
                var stone = Deck("Stone "+(j+1), pos - Vector3.up*(j%2==0 ? 0f : 1.7f), V(2.8f,.5f,2.35f),zone);
                motions.Add((stone,Marker("Stone alternate",stone.position+Vector3.up*(j%2==0 ? -1.7f : 1.7f),zone),false,1.8f));
            }
            Motions(traversal,"stones",motions);
            var lift = M(MarkerType.Geometry,11).transform;
            Motion(traversal,"riverLift",lift,Marker("Lift upper stop",V(lift.position.x,15.55f,lift.position.z),zone),false,2.4f);
            Ramp("Approach to the basin", V(-15,4.91f,-124),V(-11.8f,8.43f,-130),3.4f,zone);
        }

        private static void CrateLoop(PrototypeMotor[] players)
        {
            var zone = Node("L1-E04 E05 Seesaw and Crate Return");
            var loop = zone.gameObject.AddComponent<Level1CrateLoop>();
            Refs(loop,"players",players);
            var crates = new Rigidbody[2];
            int[] ids={4,9};
            for(int i=0;i<2;i++)
            {
                var existing = M(MarkerType.PuzzlePlaceholder,ids[i]).transform;
                var go = Cube("Weight 2 Crate " + (i+1),existing.position,V(1,1,1),zone,wood);
                existing.gameObject.SetActive(false);
                var body=go.gameObject.AddComponent<Rigidbody>();
                body.mass=2;
                body.constraints=RigidbodyConstraints.FreezeRotation;
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                body.linearDamping=3;
                crates[i]=body;
            }
            Refs(loop,"crates",crates);
            var bridge = M(MarkerType.Geometry,20).transform;
            var b = bridge.GetComponent<Renderer>().bounds;
            var hinge = Marker("Far Bank Bridge Hinge",V(b.center.x,b.center.y,b.min.z),zone);
            bridge.SetParent(hinge,true);
            Ref(loop,"bridgeHinge",hinge);
            var plates = new List<BoxCollider>();
            foreach(int id in new[]{5,6,7})
            {
                var source = M(MarkerType.PuzzlePlaceholder,id);
                var feet = source.transform.position - Vector3.up*.46f;
                Deck("Bridge Plate P"+(id-4),feet,V(1.8f,.12f,1.8f),zone);
                plates.Add(Volume("Occupancy P"+(id-4),feet+Vector3.up*.32f,V(1.9f,1.3f,1.9f),zone));
                source.gameObject.SetActive(false);
            }
            Refs(loop,"bridgePlates",plates.ToArray());
            var beam = M(MarkerType.Geometry,14);
            var position = beam.transform.position;
            var pivot = Marker("Seesaw Pivot",V(position.x,8.55f,position.z),zone);
            Deck("Seesaw Walkable Beam",pivot.position,V(2.75f,.35f,18.2f),pivot,wood);
            beam.gameObject.SetActive(false);
            Ref(loop,"seesawPivot",pivot);
            var tail = Volume("Seesaw Counterweight", pivot.position + V(0,.4f,7.1f),V(3.2f,1.8f,3.2f),zone);
            Ref(loop,"counterweight",tail);
            Deck("Crate Loading Apron",V(-14.6f,8.4f,-150.9f),V(5.1f,.45f,4.6f),zone);
            var wheel = P(MarkerType.PuzzlePlaceholder,8);
            Ref(loop,"wheelIntake",Volume("Crate Only Intake",V(wheel.x,8.9f,wheel.z),V(2.2f,2.1f,2.1f),zone));
            Ref(loop,"wheelExit",Marker("Crate Return to Near Bank",V(-12.4f,12.65f,-156.8f),zone));
            var rotor=Cube("Waterwheel Visual", wheel,V(.25f,4.3f,4.3f),zone,wood);
            Object.DestroyImmediate(rotor.GetComponent<Collider>());
            Ref(loop,"wheelRotor",rotor);
            M(MarkerType.PuzzlePlaceholder,8).gameObject.SetActive(false);
            Deck("Intermediate Seesaw Landing",V(3,12,-154.8f),V(2.9f,.35f,2.8f),zone);
            Deck("High Seesaw Landing",V(6.3f,15.85f,-151.8f),V(2.7f,.35f,3f),zone);
            var tree=P(MarkerType.Geometry,16);
            AddVine(V(tree.x,17.55f,tree.z+1.65f),V(2.7f,11.3f,.18f),Quaternion.identity,Vector3.forward,
                V(tree.x,23.1f,tree.z+.75f),zone);
            Deck("Tree Cave Entry",V(tree.x,23.07f,tree.z+.75f),V(3.3f,.35f,3.1f),zone);
            Ramp("Cave Passage to P1",V(tree.x,23.08f,tree.z),V(9.6f,22.87f,-202.2f),2.3f,zone);
        }

        private static void Pond(Level1Traversal traversal)
        {
            var zone=Node("L1-E06 Otter Rescue");
            var eventMarker=P(MarkerType.EventTrigger,1);
            var rescue=Deck("Rescue Float",eventMarker+V(1.4f,-.27f,-2),V(3.7f,.5f,2.8f),zone,wood);
            Ref(traversal,"rescueArea",Volume("Both Players Rescue Area",eventMarker,V(6f,2.6f,6f),zone));
            var otter=AnimalVisual("Otter", eventMarker - Vector3.up*.4f, zone);
            Ref(traversal,"trappedOtter",otter);
            Ref(traversal,"ferryBoarding",Volume("Board Together",rescue.position+V(0,.7f,0),V(3.7f,2.1f,2.8f),rescue));
            Motion(traversal,"ferry",rescue,Marker("Pond Far Bank",V(27,15.9f,-167.5f),zone),false,2);
        }

        private static void Pattern(Level1Traversal traversal)
        {
            var zone=Node("L1-E07 Pattern Match");
            var plates=new List<BoxCollider>();
            int[] positions={12,13,12,10,10,10};
            string[] symbols={"Triangle","Circle","Square"};
            for (int i=0;i<6;i++)
            {
                var p=P(MarkerType.PuzzlePlaceholder,positions[i]);
                if(i==2)p+=Vector3.right*2.6f;
                if(i>=3)p+=Vector3.back*(i-3)*1.15f;
                var top=Deck("Symbol "+symbols[i%3],p-Vector3.up*.36f,V(1,.13f,1),zone);
                plates.Add(Volume("Symbol Input "+(i+1),top.position+Vector3.up*.28f,V(1,1.3f,1),zone));
            }
            Refs(traversal,"symbolPlates",plates.ToArray());
            var logs=new List<(Transform,Transform,bool,float)>();
            for (int i=0;i<7;i++)
            {
                var to=V(30.3f+i*.7f,19.8f+i*.51f,-179.8f+i*2.2f);
                var mover=Deck(symbols[i%3]+" Log "+(i+1),to+Vector3.right*3f,V(1.8f,.4f,1.25f),zone,wood);
                logs.Add((mover,Marker("Extended Position",to,zone),false,1.25f));
            }
            Motions(traversal,"symbolLogs",logs);
            Node("L1-E08 Logging Overlook",P(MarkerType.Geometry,28));
        }

        private static void Canopy(Level1Traversal traversal)
        {
            var zone=Node("L1-E09 Lead the Way");
            var a=P(MarkerType.Geometry,33);
            var b=P(MarkerType.Geometry,34);
            Spiral("Canopy Approach",P(MarkerType.Geometry,31),28f,41.2f,zone);
            for(int i=0;i<6;i++)
            {
                var p=Vector3.Lerp(a,b,(i+1)/7f)+V((i%2==0?-1:1)*1.25f,5,0);
                var ropeNode=Marker("Vine "+(i+1),p,zone);
                var visual=Cube("Rope Visual",p-Vector3.up*2.75f,V(.12f,5.5f,.12f),ropeNode,wood);
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                TwoTails.Editor.PrototypeRopeCourseSetup.ConfigureRope(ropeNode.gameObject, visual, 5.5f, false);
            }
            Ref(traversal,"canopyLever",Marker("Call Canopy Trolley",P(MarkerType.PuzzlePlaceholder,14),zone));
            var trolley=Deck("Canopy Trolley",b+V(1.5f,.1f,4.6f),V(3,.35f,3.5f),zone,wood);
            Motion(traversal,"canopyCar",trolley,Marker("Fox Boarding Stop",a+V(1.5f,.1f,-2.55f),zone),false,3.2f);
            var summit=Node("L1-E10 Beaver Summit",P(MarkerType.RouteCheckpoint,2));
            AnimalVisual("Beaver",summit.position,summit);
            Ref(traversal,"summit",Volume("Both Players at Beaver Summit",summit.position,V(5,3,5),summit));
        }

        private static GameObject AnimalVisual(string species, Vector3 position, Transform parent)
        {
            var path = $"Assets/Art/Finished Animation/{species}/Resources/TwoTails{species}Visual.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            return instance;
        }

        private static void Spiral(string name,Vector3 center,float bottom,float top,Transform parent)
        {
            var group=Node(name,center,parent);
            int sections=24;
            Vector3 At(int i)
            {
                float a=i*Mathf.PI/4f;
                return V(center.x+Mathf.Cos(a)*4.05f,Mathf.Lerp(bottom,top,i/(float)sections),center.z+Mathf.Sin(a)*4.05f);
            }
            for(int i=0;i<sections;i++) Ramp("Ramp Segment "+(i+1),At(i),At(i+1),1.9f,group);
        }
        private static void Ramp(string name,Vector3 a,Vector3 b,float width,Transform parent)
        {
            var rotation=Quaternion.LookRotation(b-a);
            var ramp=Cube(name,(a+b)*.5f-rotation*Vector3.up*.11f,V(width,.22f,Vector3.Distance(a,b)+.2f),parent,wood);
            ramp.rotation=rotation;
        }
        private static void AddVine(Vector3 center,Vector3 size,Quaternion rotation,Vector3 normal,Vector3 landing,Transform parent)
        {
            var t=Cube("Annotated Vine Face",center,size,parent,wood);
            t.rotation=rotation;
            var climb=t.gameObject.AddComponent<PrototypeClimbSurface>();
            var so=new SerializedObject(climb);
            so.FindProperty("front").vector3Value=normal;
            so.FindProperty("landing").objectReferenceValue=Marker("Vine Landing",landing,parent);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Lamp(string name,Vector3 p,float range,float intensity,Transform parent)
        {
            var light=Marker(name,p,parent).gameObject.AddComponent<Light>();
            light.type=LightType.Point; light.range=range;light.intensity=intensity;
            light.color=new Color(1f,.67f,.35f);
        }
        private static Transform Node(string name) => Marker(name,Vector3.zero,root);
        private static Transform Node(string name,Vector3 p,Transform parent=null) => Marker(name,p,parent!=null?parent:root);
        private static Transform Marker(string name,Vector3 p,Transform parent)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);t.position=p;return t;
        }
        private static Transform Cube(string name,Vector3 p,Vector3 size,Transform parent,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;go.transform.SetParent(parent,false);
            go.transform.position=p;go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
            return go.transform;
        }
        private static Transform Deck(string name,Vector3 top,Vector3 size,Transform parent,Material material=null) =>
            Cube(name,top-Vector3.up*size.y*.5f,size,parent,material!=null?material:stone);
        private static BoxCollider Volume(string name,Vector3 p,Vector3 size,Transform parent)
        {
            var t=Marker(name,p,parent);
            var c=t.gameObject.AddComponent<BoxCollider>();c.isTrigger=true;
            var scale=t.lossyScale;
            c.size=V(size.x/Mathf.Abs(scale.x),size.y/Mathf.Abs(scale.y),size.z/Mathf.Abs(scale.z));
            return c;
        }
        private static T Clone<T>(T component,Transform parent) where T:Component
        {
            var copy=Object.Instantiate(component.gameObject).GetComponent<T>();
            SceneManager.MoveGameObjectToScene(copy.gameObject,parent.gameObject.scene);
            copy.name=component.name;
            copy.transform.SetParent(parent,true);
            return copy;
        }
        private static void Ref(Component component,string field,Object value)
        {
            var so=new SerializedObject(component);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Refs(Component component,string field,Object[] values)
        {
            var so=new SerializedObject(component);var p=so.FindProperty(field);p.arraySize=values.Length;
            for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Motion(Component c,string field,Transform mover,Transform target,bool active,float speed)
        {
            var so=new SerializedObject(c);
            SetMotion(so.FindProperty(field),mover,target,active,speed);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Motions(Component c,string field,List<(Transform,Transform,bool,float)> motions)
        {
            var so=new SerializedObject(c);
            var p=so.FindProperty(field);p.arraySize=motions.Count;
            for(int i=0;i<motions.Count;i++)
            {
                var m=motions[i];SetMotion(p.GetArrayElementAtIndex(i),m.Item1,m.Item2,m.Item3,m.Item4);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetMotion(SerializedProperty p,Transform mover,Transform target,bool active,float speed)
        {
            p.FindPropertyRelative("mover").objectReferenceValue=mover;
            p.FindPropertyRelative("destination").objectReferenceValue=target;
            p.FindPropertyRelative("activeAtStart").boolValue=active;
            p.FindPropertyRelative("speed").floatValue=speed;
        }
    }
}
