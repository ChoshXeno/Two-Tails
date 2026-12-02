using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Level1
{
    public static class Round3Level1
    {
        private const string ExpectedScene = "Level1_DetailedPlayableGreybox";

        public static string Save()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.name != ExpectedScene)
                throw new InvalidOperationException("Open the detailed Level 1 scene in Edit Mode.");
            if (scene.GetRootGameObjects().Any(r => r.name == "Round 3 Geometry"))
                throw new InvalidOperationException("Round 3 already applied.");

            var markers = Components<BlockoutMarker>(scene);
            BlockoutMarker Get(MarkerType type,int id) => markers.Single(m => m.markerType == type && m.sequenceNumber == id);
            Bounds Mesh(int id) => Get(MarkerType.Geometry,id).GetComponent<Renderer>().bounds;
            var climb = Get(MarkerType.Geometry,46);
            var lift = Get(MarkerType.Geometry,52);
            var trolley = Get(MarkerType.Geometry,70);
            var upperPlate = Get(MarkerType.PuzzlePlaceholder,18);
            var traversal = Components<Level1Traversal>(scene).Single();
            var loop = Components<Level1CrateLoop>(scene).Single();
            var ts = new SerializedObject(traversal);
            var ls = new SerializedObject(loop);
            if (ts.FindProperty("riverLift.mover").objectReferenceValue != lift.transform ||
                ts.FindProperty("canopyCar.mover").objectReferenceValue != trolley.transform ||
                !climb.designNotes.Contains("climbable"))
                throw new InvalidOperationException("Current gameplay references do not match the reviewed marker IDs.");

            const string scratch = "Assets/__Level1Round3Backup.unity";
            if (File.Exists(scratch) || !EditorSceneManager.SaveScene(scene,scratch,true))
                throw new InvalidOperationException("Could not back up user scene edits.");
            File.Copy(scratch,"Temp/Level1BeforeRound3.unity",true);
            AssetDatabase.DeleteAsset(scratch);

            var group = new GameObject("Round 3 Geometry").transform;
            var b = climb.GetComponent<Renderer>().bounds;
            var upper = Mesh(45);
            var face = Child("Geometry 46 climb face",new Vector3(b.max.x+.03f,b.center.y,b.center.z),group);
            face.rotation = Quaternion.Euler(0,90,0);
            var surface = face.gameObject.AddComponent<PrototypeClimbSurface>();
            face.GetComponent<BoxCollider>().size = new Vector3(b.size.z,b.size.y+.2f,.10f);
            var landing = Child("Geometry 46 upper plate landing", new Vector3(
                Mathf.Clamp(upperPlate.transform.position.x,upper.min.x+.55f,upper.max.x-.55f),
                upper.max.y+.05f, Mathf.Clamp(upperPlate.transform.position.z,upper.min.z+.5f,upper.max.z-.5f)),group);
            var cs = new SerializedObject(surface);
            cs.FindProperty("front").vector3Value = Vector3.forward;
            cs.FindProperty("landing").objectReferenceValue = landing;
            cs.ApplyModifiedPropertiesWithoutUndo();

            var logs = ts.FindProperty("symbolLogs");
            var timing = new List<string>();
            for (int i=0;i<logs.arraySize;i++)
            {
                var prop = logs.GetArrayElementAtIndex(i).FindPropertyRelative("releaseDelay");
                float old = prop.floatValue;
                prop.floatValue = old * .85f;
                timing.Add($"{old:F2}->{prop.floatValue:F2}");
            }
            ts.ApplyModifiedPropertiesWithoutUndo();

            var hinge = (Transform)ls.FindProperty("bridgeHinge").objectReferenceValue;
            var board = hinge.GetComponentsInChildren<Collider>().First(c => c.enabled && !c.isTrigger);
            var deck = board.bounds;
            var near = Mesh(40);
            var far = Mesh(41);
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/prototype/Materials/PrototypeBasinStone.mat");
            MakeRamp("Near bank crate transition",new Vector3(deck.center.x,near.max.y-.071f,deck.max.z+2.90f),
                new Vector3(deck.center.x,deck.max.y+.07f,deck.max.z-.30f),deck.size.x,group,stone);
            MakeRamp("Bridge deck seam bevel",new Vector3(deck.center.x,deck.max.y-.07f,deck.max.z-1.23f),
                new Vector3(deck.center.x,deck.max.y+.07f,deck.max.z-.27f),deck.size.x,group,stone);
            MakeRamp("Far bank crate transition",new Vector3(deck.center.x,far.max.y+.01f,Mathf.Min(far.max.z-1.45f,deck.min.z-1.45f)),
                new Vector3(deck.center.x,deck.max.y,deck.min.z+.035f),deck.size.x,group,stone);

            var pivot = (Transform)ls.FindProperty("seesawPivot").objectReferenceValue;
            var plank = pivot.GetComponentsInChildren<BoxCollider>().First(c => c.enabled && !c.isTrigger);
            var block = Components<Renderer>(scene).Single(r => r.name == "Fixed Stone Fulcrum").transform;
            var oldPos = block.position;
            var oldSize = block.lossyScale;
            float bottom = Mesh(39).max.y;
            float top = plank.bounds.min.y + .018f;
            block.position = new Vector3(pivot.position.x,(bottom+top)*.5f,pivot.position.z);
            block.localScale = new Vector3(2.25f,top-bottom,.82f);
            int repairs = 0;
            foreach (var rope in Components<PrototypeSwingRope>(scene))
                if (rope.GetComponentInParent<NetworkObject>(true) == null)
                {
                    rope.gameObject.AddComponent<NetworkObject>();
                    repairs++;
                }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Saving Level 1 failed.");
            return $"46 front={face.forward} face={face.position} landing={landing.position}; delay {string.Join(",",timing)}; bridge z={deck.min.z:F3}..{deck.max.z:F3} Y={deck.max.y:F3}, banks {near.max.y:F3}/{far.max.y:F3}; fulcrum {oldPos}/{oldSize} -> {block.position}/{block.lossyScale}; pivot {pivot.position}; rope roots added={repairs}";
        }

        private static Transform Child(string name, Vector3 position, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.position = position;
            return t;
        }

        private static void MakeRamp(string name,Vector3 low,Vector3 high,float width,Transform parent,Material material)
        {
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = name;
            deck.transform.SetParent(parent,false);
            var rotation = Quaternion.LookRotation(high-low);
            deck.transform.SetPositionAndRotation((low+high)*.5f-rotation*Vector3.up*.09f,rotation);
            deck.transform.localScale = new Vector3(width,.18f,Vector3.Distance(low,high));
            deck.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static T[] Components<T>(Scene s) where T : Component =>
            s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();

        public static string Audit()
        {
            var output = new List<string>{"Asset | Rope | Online | Local roots | Owner | NetworkTransform | Visual | Prefab / overrides | Length"};
            void Inspect(string path, IEnumerable<PrototypeSwingRope> ropes)
            {
                foreach (var rope in ropes)
                {
                    var owner = rope.GetComponentInParent<NetworkObject>(true);
                    var serialized = new SerializedObject(rope);
                    var instance = PrefabUtility.GetPrefabInstanceStatus(rope);
                    output.Add($"{path} | {rope.name} | {serialized.FindProperty("online").boolValue} | {rope.GetComponents<NetworkObject>().Length} | " +
                        $"{(owner != null ? owner.name : "Missing")} | {rope.GetComponent<Unity.Netcode.Components.NetworkTransform>() != null} | " +
                        $"{serialized.FindProperty("visual").objectReferenceValue != null} | {instance}/{PrefabUtility.HasPrefabInstanceAnyOverrides(rope.gameObject,false)} | {serialized.FindProperty("length").floatValue}");
                }
            }
            const string scriptPath = "Assets/prototype/Scripts/Prototype/PrototypeSwingRope.cs";
            string guid = AssetDatabase.AssetPathToGUID(scriptPath);
            foreach (string path in AssetDatabase.GetAllAssetPaths().Where(p =>
                         p.StartsWith("Assets/") && (p.EndsWith(".unity") || p.EndsWith(".prefab"))))
            {
                if (!File.Exists(path) || !File.ReadAllText(path).Contains(guid)) continue;
                if (path.EndsWith(".prefab"))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Inspect(path,prefab.GetComponentsInChildren<PrototypeSwingRope>(true));
                }
                else
                {
                    var preview = EditorSceneManager.OpenPreviewScene(path);
                    try { Inspect(path,Components<PrototypeSwingRope>(preview)); }
                    finally { EditorSceneManager.ClosePreviewScene(preview); }
                }
            }
            File.WriteAllLines("Docs/Level1_Round3_Vine_Audit.txt",output);
            return string.Join("\n",output);
        }
    }
}
