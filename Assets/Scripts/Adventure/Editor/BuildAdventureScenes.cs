using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TwoTails.Prototype;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TwoTails.Adventure
{
    public static class BuildAdventureScenes
    {
        public const string MenuPath = "Assets/Scenes/Final Scenes/MainMenu.unity";
        public const string SanctuaryPath = "Assets/Scenes/Final Scenes/Sanctuary.unity";
        private const string Art = "Assets/Art/Adventure";
        private const string Level = "Assets/Scenes/Final Scenes/Level1_Final.unity";
        private const string Donor = "Assets/prototype/Scenes/Prototype_OnlineTest.unity";
        private static readonly Vector3[] Seats = { new(-1.2f, .08f, -2), new(1.2f, .08f, -2) };
        private static readonly BindingFlags All = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;

        [MenuItem("Tools/Two Tails/Adventure/Create Phase A Scenes")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before authoring the adventure scenes.");
            if (File.Exists(MenuPath) || File.Exists(SanctuaryPath))
                throw new InvalidOperationException("The adventure scenes already exist. Edit them directly to preserve authored changes.");

            var intro = AssetDatabase.LoadAssetAtPath<StorybookIntro>(Art + "/Opening Storybook.asset");
            if (intro == null)
                throw new InvalidOperationException("The Opening Storybook asset is required.");

            var original = SceneManager.GetActiveScene();
            if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/Art", "Adventure");
            var forest = SceneManager.GetSceneByPath(Level);
            bool openForest = forest.isLoaded;
            if (!openForest) forest = EditorSceneManager.OpenScene(Level, OpenSceneMode.Additive);
            var oldScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(forest);
            Texture2D backdrop;
            string cameraKeys, vision;
            try
            {
                backdrop = Capture("Forest Menu", new Vector3(-4.7f, 23.5f, -8.3f), new Vector3(-10, 21, -26));
                var split = FindIn<PrototypeSplitScreen>(forest);
                var splitData = new SerializedObject(split);
                string Key(string field) => splitData.FindProperty(field).enumDisplayNames[splitData.FindProperty(field).enumValueIndex];
                cameraKeys = $"Orbit  {Key("lookUp")} / {Key("lookDown")} / {Key("lookLeft")} / {Key("lookRight")}\n" +
                    $"Zoom  {Key("zoomIn")} / {Key("zoomOut")}";
                bool levelKeys = new SerializedObject(FindIn<PrototypeNightEnvironment>(forest))
                    .FindProperty("keyboardOnlyDiagnostics").boolValue;
                vision = $"Fox night vision is passive. Preview toggle in development: {(levelKeys ? "Y" : "N")}.";
            }
            finally
            {
                SceneManager.SetActiveScene(oldScene);
                if (!openForest) EditorSceneManager.CloseScene(forest, true);
            }

            var audio = MakeAudio();
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(
                "Assets/prototype/Input/PrototypeSplitInput.inputactions");
            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(menu);
            CreateCamera("Menu Camera", Vector3.zero, false);
            CreateEventSystem();
            var session = CopyNetworkRoot(menu);
            var flow = session.AddComponent<AdventureFlow>();
            Set(flow, "intro", intro);
            var menuUI = new GameObject("Main Menu UI").AddComponent<AdventureMenu>();
            Set(menuUI, "background", backdrop);
            Set(menuUI, "foxPortrait", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level1NightForest/Fox Completion Portrait.png"));
            Set(menuUI, "monkeyPortrait", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level1NightForest/Monkey Completion Portrait.png"));
            Set(menuUI, "localBindings", actions);
            Set(menuUI, "audioSettings", audio);
            Set(menuUI, "playerOneCamera", "Orbit  Mouse drag\nZoom  Mouse wheel");
            Set(menuUI, "playerTwoCamera", cameraKeys);
            Set(menuUI, "vision", vision);
            Save(menu, MenuPath);

            var sanctuary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(sanctuary);
            CreateEventSystem();
            var entry = new GameObject("Sanctuary Entry").AddComponent<SanctuaryEntry>();
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Art/Level1/Fantasy Skybox FREE/Cubemaps/Classic/FS000_Night_01_Moonless.mat");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .54f, .59f);
            var light = new GameObject("Entry Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .84f, .62f);
            light.intensity = 1.15f;
            light.transform.rotation = Quaternion.Euler(52, -35, 0);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Sanctuary Entry Floor";
            floor.transform.SetPositionAndRotation(new Vector3(0, -.3f, 0), Quaternion.identity);
            floor.transform.localScale = new Vector3(22, .6f, 22);
            var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.19f, .27f, .23f) };
            AssetDatabase.CreateAsset(floorMaterial, Art + "/Sanctuary Entry Floor.mat");
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            for (int side = 0; side < 4; side++)
            {
                var boundary = new GameObject("Entry Boundary " + (side + 1)).AddComponent<BoxCollider>();
                boundary.transform.position = Quaternion.Euler(0, side * 90, 0) * new Vector3(0, 1, 10.8f);
                boundary.transform.rotation = Quaternion.Euler(0, side * 90, 0);
                boundary.size = new Vector3(22, 2, .35f);
            }
            var splitRig = new GameObject("Local Split Screen");
            var splitScreen = splitRig.AddComponent<PrototypeSplitScreen>();
            var players = new PrototypeMotor[2];
            var views = new PrototypeFollowCamera[2];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prototype/Prefabs/PrototypePlayer.prefab");
            for (int i = 0; i < players.Length; i++)
            {
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, sanctuary);
                actor.name = i == 0 ? "P1 Fox" : "P2 Monkey";
                actor.transform.SetParent(splitRig.transform);
                actor.transform.position = Seats[i];
                players[i] = actor.GetComponent<PrototypeMotor>();
                Set(actor.GetComponent<PrototypeLocalInput>(), "actions", actions);
                Set(actor.GetComponent<PrototypeLocalInput>(), "actionMap", i == 0 ? "Gameplay" : "DebugPlayer2");
                if (!actor.TryGetComponent<PrototypeAnimal>(out var animal)) animal = actor.AddComponent<PrototypeAnimal>();
                Set(animal, "species", i);
                var camera = CreateCamera(actor.name + " View", Seats[i] + new Vector3(0, 2, -5), true);
                camera.transform.SetParent(splitRig.transform);
                views[i] = camera.GetComponent<PrototypeFollowCamera>();
                if (i > 0) Object.DestroyImmediate(camera.GetComponent<AudioListener>());
            }
            SetArray(splitScreen, "players", players);
            SetArray(splitScreen, "cameras", views);
            Set(splitScreen, "allowRelease", true);
            Set(entry, "splitRig", splitRig);
            splitRig.SetActive(false);
            var onlineView = CreateCamera("Online View", new Vector3(0, 2, -5), true);
            Set(entry, "onlineView", onlineView.GetComponent<PrototypeFollowCamera>());
            onlineView.gameObject.SetActive(false);
            Save(sanctuary, SanctuaryPath);

            var entryPaths = new[]
            {
                MenuPath, "Assets/Scenes/Final Scenes/Level1_Final.unity",
                "Assets/Scenes/Final Scenes/Level1_Final_Online.unity", SanctuaryPath
            };
            var previous = EditorBuildSettings.scenes.Where(s => !entryPaths.Contains(s.path));
            EditorBuildSettings.scenes = entryPaths.Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(previous).ToArray();
            AssetDatabase.SaveAssets();
            SceneManager.SetActiveScene(original);
            EditorSceneManager.CloseScene(sanctuary, true);
            EditorSceneManager.CloseScene(menu, true);
            Debug.Log("Saved MainMenu and Sanctuary. MainMenu is first in the build list.");
        }

        private static GameObject CopyNetworkRoot(Scene menu)
        {
            var donor = EditorSceneManager.OpenPreviewScene(Donor);
            try
            {
                var root = Object.Instantiate(FindIn<PrototypeNetworkSession>(donor).gameObject);
                SceneManager.MoveGameObjectToScene(root, menu);
                root.name = "Adventure Session and Relay";
                var session = root.GetComponent<PrototypeNetworkSession>();
                Set(session, "useScenePlayers", false);
                Set(session, "swapAnimals", false);
                var anchors = Seats.Select((seat, index) =>
                {
                    var anchor = new GameObject("Sanctuary Seat " + (index + 1)).transform;
                    anchor.SetParent(root.transform, false);
                    anchor.position = seat;
                    return anchor;
                });
                SetArray(session, "spawnPoints", anchors);
                var network = root.GetComponent<NetworkManager>();
                network.NetworkConfig.EnableSceneManagement = true;
                return root;
            }
            finally { EditorSceneManager.ClosePreviewScene(donor); }
        }

        private static AdventureAudio MakeAudio()
        {
            const string path = Art + "/Adventure Audio.mixer";
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            var settings = AssetDatabase.LoadAssetAtPath<AdventureAudio>(Art + "/Sound Settings.asset");
            if (settings == null)
            {
                var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Audio.AudioMixerController"))
                    .First(t => t != null);
                if (mixer == null)
                    mixer = (AudioMixer)type.GetMethod("CreateMixerControllerAtPath", All).Invoke(null, new object[] { path });
                var master = type.GetProperty("masterGroup", All).GetValue(mixer);
                var groups = new[] { master, Group("Music"), Group("SFX") };
                object Group(string name)
                {
                    var existing = mixer.FindMatchingGroups("Master/" + name).FirstOrDefault();
                    if (existing != null) return existing;
                    var group = type.GetMethod("CreateNewGroup", All).Invoke(mixer, new object[] { name, true });
                    type.GetMethod("AddChildToParent", All).Invoke(mixer, new[] { group, master });
                    return group;
                }
                var views = type.GetProperty("views", All);
                var viewType = views.PropertyType.GetElementType();
                var view = Activator.CreateInstance(viewType);
                viewType.GetField("name", All).SetValue(view, "All groups");
                viewType.GetField("guids", All).SetValue(view, groups.Select(g =>
                    (GUID)g.GetType().GetProperty("groupID", All).GetValue(g)).ToArray());
                var viewArray = Array.CreateInstance(viewType, 1);
                viewArray.SetValue(view, 0);
                views.SetValue(mixer, viewArray);
                var parameters = type.GetProperty("exposedParameters", All);
                var parameter = parameters.PropertyType.GetElementType();
                var exposed = Array.CreateInstance(parameter, groups.Length);
                string[] names = { "MasterVolume", "MusicVolume", "SFXVolume" };
                for (int i = 0; i < names.Length; i++)
                {
                    var field = Activator.CreateInstance(parameter);
                    var fields = parameter.GetFields(All);
                    fields.Single(f => f.FieldType == typeof(string)).SetValue(field, names[i]);
                    var guidField = fields.Single(f => f.FieldType == typeof(GUID));
                    guidField.SetValue(field, groups[i].GetType().GetMethod("GetGUIDForVolume", All).Invoke(groups[i], null));
                    exposed.SetValue(field, i);
                }
                parameters.SetValue(mixer, exposed);
                EditorUtility.SetDirty((Object)master);
                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssetIfDirty(mixer);
                settings = ScriptableObject.CreateInstance<AdventureAudio>();
                Set(settings, "mixer", mixer);
                Set(settings, "music", mixer.FindMatchingGroups("Master/Music").Single());
                Set(settings, "sfx", mixer.FindMatchingGroups("Master/SFX").Single());
                AssetDatabase.CreateAsset(settings, Art + "/Sound Settings.asset");
            }
            return settings;
        }

        private static Texture2D Capture(string name, Vector3 from, Vector3 toward)
        {
            string path = Art + "/" + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            var go = new GameObject("Temporary Adventure Backdrop Camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().requiresDepthOption =
                UnityEngine.Rendering.Universal.CameraOverrideOption.On;
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(toward - from));
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var old = RenderTexture.active;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(go);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite SpriteFor(Texture2D texture) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(texture));

        private static Camera CreateCamera(string name, Vector3 position, bool follow)
        {
            var go = new GameObject(name, typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = position;
            if (follow) go.AddComponent<PrototypeFollowCamera>();
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = follow ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .10f, .12f);
            return camera;
        }

        private static void CreateEventSystem() =>
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        private static T FindIn<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).First();

        private static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save " + path);
        }

        private static void Set(Object target, string name, object value)
        {
            var data = new SerializedObject(target);
            var p = data.FindProperty(name);
            if (value is bool b) p.boolValue = b;
            else if (value is int index) p.enumValueIndex = index;
            else if (value is string text) p.stringValue = text;
            else p.objectReferenceValue = (Object)value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string name, System.Collections.Generic.IEnumerable<Object> items)
        {
            var data = new SerializedObject(target);
            var array = data.FindProperty(name);
            var values = items.ToArray();
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
