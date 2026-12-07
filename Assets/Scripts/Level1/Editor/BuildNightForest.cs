using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TwoTails.Level1
{
    public sealed partial class BuildNightForest
    {
        private const string ScenePath = "Assets/Scenes/Final Scenes/level1_prototype.unity";
        private const string ArtPath = "Assets/Art/Level1NightForest";
        private const string Imports = "Assets/Prefabs/Scenes";
        private readonly System.Random random = new(231270);
        private readonly Dictionary<string, GameObject> models = new();
        private readonly Dictionary<(string, Material), Material> modelMaterials = new();
        private readonly Dictionary<int, BlockoutMarker> geometry = new();
        private readonly Dictionary<int, Transform> zones = new();
        private readonly Dictionary<int, Transform> rocksByZone = new();
        private readonly Dictionary<int, Transform> plantsByZone = new();
        private readonly Dictionary<int, Transform> structuresByZone = new();
        private readonly List<string> mapping = new();
        private readonly List<(Vector3 position, float radius)> reserved = new();
        private Transform environment, water, lighting, background;
        private Transform[] preexisting;
        private BlockoutMarker[] markers;
        private Material rock, moss, earth, wood, woodDark, bark, metal, vine, foam, fastWater, calmWater;
        private Mesh cubeMesh;
        private int meshNumber, placementCount;

        [MenuItem("Tools/Two Tails/Build Level 1 Night Forest Visuals")]
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                SceneManager.GetActiveScene().isDirty ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scene changes and exit Play Mode before building visuals.");
            if (!File.Exists(ScenePath))
                throw new InvalidOperationException("The independent Level 1 prototype scene must exist first.");

            var s = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (s.GetRootGameObjects().Any(g => g.name == "Night Forest Environment"))
                throw new InvalidOperationException("This scene already has an authored Night Forest pass.");

            var builder = new BuildNightForest();
            builder.Construct(s);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(s);
            if (!EditorSceneManager.SaveScene(s)) throw new IOException("Night Forest scene could not be saved.");
            Directory.CreateDirectory("Temp");
            File.WriteAllLines("Temp/Level1NightForestMapping.txt", builder.mapping);
            return $"Saved {s.path} with {builder.placementCount} imported visual instances and {builder.meshNumber} derived meshes.";
        }

        private void Construct(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            preexisting = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            markers = roots.SelectMany(r => r.GetComponentsInChildren<BlockoutMarker>(true)).ToArray();
            foreach (var marker in markers.Where(m => m.markerType == MarkerType.Geometry)) geometry.Add(marker.sequenceNumber, marker);
            if (!geometry.ContainsKey(70) || Existing("Seesaw Pivot") == null)
                throw new InvalidOperationException("Source scene is missing the reviewed Level 1 geometry.");

            if (!AssetDatabase.IsValidFolder(ArtPath)) AssetDatabase.CreateFolder("Assets/Art", "Level1NightForest");
            environment = Group("Night Forest Environment", null);
            water = Group("Water and Foam", environment);
            lighting = Group("Landmark Lighting", environment);
            background = Group("Layered Forest Horizon", environment);
            foreach (var (number, label) in new[]
            {
                (1,"Sanctuary Exit"),(2,"Ravine"),(3,"River"),(4,"Seesaw Basin"),(5,"Drawbridge"),
                (6,"Otter Pond"),(7,"Pattern Cliff"),(8,"Logging Overlook"),(9,"Ancient Canopy"),(10,"Beaver Summit")
            })
            {
                zones[number] = Group($"E{number:00} {label}", environment);
                rocksByZone[number] = Group("Terrain and Rock", zones[number]);
                plantsByZone[number] = Group("Trees and Understory", zones[number]);
                structuresByZone[number] = Group("Wood and Landmarks", zones[number]);
            }
            var seedCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeMesh = seedCube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(seedCube);
            BuildPalette();
            BuildTerrain();
            DressMechanisms();
            SetDress();
            BuildWater();
            SetAtmosphere();

            // The greybox uses temporary puzzle-test starts. The independently playable art scene uses the
            // authored E01 spawn pair. Gameplay checkpoints, portals and all death volumes remain as wired.
            foreach (var (role, index) in new[] { ("P1 Fox", 3), ("P2 Monkey", 4) })
            {
                var spawn = markers.Single(m => m.markerType == MarkerType.Spawn && m.sequenceNumber == index);
                var player = Existing(role);
                if (player == null) throw new InvalidOperationException($"Missing {role}.");
                player.position = spawn.transform.position;
                mapping.Add($"{spawn.QualifiedId} -> {role} (level-entry placement)");
            }
        }

        private Transform Existing(string name) => Array.Find(preexisting, t => t.name == name);
        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        private float Between(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        private static Color C(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.white;
        private T Asset<T>(T asset, string name) where T : Object
        {
            string path = $"{ArtPath}/{name}.asset";
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) path = AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private Material Lit(string name, Color color, Texture texture = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .24f);
            if (texture != null) material.SetTexture("_BaseMap", texture);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{ArtPath}/{name}.mat");
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private Texture2D Grain(string name, Color a, Color b, int kind)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat };
            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * .08f, y * .08f) * .48f + Mathf.PerlinNoise(x * .21f, y * .18f) * .29f;
                if (kind == 1)
                {
                    float slot = Mathf.Repeat(x / (size / 4f), 1f);
                    n = .23f + Mathf.PerlinNoise(x * .31f, y * .03f) * .51f + Mathf.PerlinNoise(x * .83f, y * .08f) * .20f;
                    if (slot < .045f || slot > .985f) n *= .33f;
                }
                if (kind == 2) n += Mathf.PerlinNoise(x * .046f, y * .061f) * .33f;
                colors[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n));
            }
            tex.SetPixels(colors);
            tex.Apply(true, false);
            return Asset(tex, name);
        }

        private void BuildPalette()
        {
            rock = Lit("Shale and lichen", Color.white, Grain("Shale grain", C("274052"), C("819094"), 0));
            moss = Lit("Forest floor moss", Color.white, Grain("Moss and loam", C("233831"), C("6E8555"), 2));
            earth = Lit("Dry logging soil", Color.white, Grain("Weathered soil", C("382F35"), C("807063"), 0));
            wood = Lit("Cedar boards", Color.white, Grain("Cedar board grain", C("392622"), C("B17B4A"), 1));
            woodDark = Lit("Dark structural cedar", C("AAA6A3"), wood.GetTexture("_BaseMap"));
            bark = Lit("Blue cedar bark", Color.white, Grain("Cedar bark grain", C("302728"), C("765549"), 1));
            metal = Lit("Aged bronze and iron", C("82909B"));
            vine = Lit("Climbable forest ivy", Color.white, Grain("Stranded vine", C("1F463A"), C("84AB64"), 1));
            var transparent = Shader.Find("Two Tails/Prototype Visible Transparent");
            foam = Transparent("River foam", new Color(.46f, .75f, .80f, .37f), transparent);
            fastWater = Transparent("Deep moving river", new Color(.12f, .38f, .58f, .72f), transparent);
            calmWater = Transparent("Still blue pond", new Color(.13f, .38f, .47f, .61f), transparent);
        }

        private static Material Transparent(string name, Color color, Shader shader)
        {
            if (shader == null) throw new InvalidOperationException("Missing visibility-aware transparent shader.");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath($"{ArtPath}/{name}.mat"));
            return m;
        }

        private Transform Visual(string name, Transform parent, Mesh mesh, Material material)
        {
            var t = Group(name, parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        private Transform Timber(string name, Transform parent, Vector3 a, Vector3 b, float width, float depth, Material material)
        {
            var t = Visual(name, parent, cubeMesh, material);
            t.SetPositionAndRotation((a + b) * .5f, Quaternion.LookRotation(b - a));
            t.localScale = new Vector3(width, depth, Vector3.Distance(a, b));
            return t;
        }

        private GameObject Model(string key)
        {
            if (models.TryGetValue(key, out var candidate)) return candidate;
            string prefix = Imports + "/" + key.Trim('/');
            string path = AssetDatabase.GetAllAssetPaths().FirstOrDefault(p =>
                (p.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(p, prefix + ".fbx", StringComparison.OrdinalIgnoreCase)) &&
                (p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)));
            var prefab = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
            models[key] = prefab;
            if (prefab == null) mapping.Add($"Missing model: {key}");
            else mapping.Add($"Asset {key} -> {path}");
            return prefab;
        }

        private GameObject Dress(string name, string key, Transform parent, Vector3 center, Vector3 desiredSize,
            float yaw = 0f, bool permitShadows = false)
        {
            var asset = Model(key);
            if (asset == null) return null;
            var pivot = Group(name, parent);
            pivot.position = center;
            var content = (GameObject)PrefabUtility.InstantiatePrefab(asset, pivot);
            if (content == null) return null;
            var colliders = content.GetComponentsInChildren<Collider>(true);
            if (colliders.Length > 0)
            {
                PrefabUtility.UnpackPrefabInstance(content, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var collider in colliders) Object.DestroyImmediate(collider);
            }
            Bounds bounds = new(pivot.position, Vector3.zero);
            bool first = true;
            foreach (var r in content.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (first) bounds = r.bounds;
                else bounds.Encapsulate(r.bounds);
                first = false;
                var materials = r.sharedMaterials;
                for (int j = 0; j < materials.Length; j++) materials[j] = AdaptMaterial(materials[j], key, asset);
                r.sharedMaterials = materials;
                if (!permitShadows) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (first) return null;
            content.transform.position += pivot.position - bounds.center;
            var parentScale = pivot.lossyScale;
            // Bounds are measured before yaw. Fit in world metres, including models under scaled gameplay objects.
            pivot.localScale = new Vector3(desiredSize.x / Mathf.Max(.001f, bounds.size.x),
                desiredSize.y / Mathf.Max(.001f, bounds.size.y), desiredSize.z / Mathf.Max(.001f, bounds.size.z));
            pivot.Rotate(Vector3.up, yaw, Space.World);
            if (parentScale.sqrMagnitude < .0001f) Debug.LogWarning($"Degenerate parent scale for {name}.");
            placementCount++;
            return pivot.gameObject;
        }

        private Material AdaptMaterial(Material source, string key, GameObject asset)
        {
            if (modelMaterials.TryGetValue((key, source), out var cached)) return cached;
            Texture texture = null;
            if (source != null)
            {
                if (source.HasProperty("_BaseMap")) texture = source.GetTexture("_BaseMap");
                if (texture == null && source.HasProperty("_MainTex")) texture = source.GetTexture("_MainTex");
            }
            if (texture == null)
            {
                string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(asset))?.Replace('\\','/');
                if (!string.IsNullOrEmpty(folder))
                    texture = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => !new[] {"roughness", "metallic", "normal", "height", "occlusion"}.Any(t => p.Contains(t, StringComparison.OrdinalIgnoreCase)))
                        .Select(AssetDatabase.LoadAssetAtPath<Texture2D>).FirstOrDefault();
            }
            if (texture == null) return key.StartsWith("rock/") ? rock : key.StartsWith("vegetation/") ? moss : wood;
            var tint = key.StartsWith("vegetation/") || key.StartsWith("tree/") ? C("AFB9A6") :
                key.StartsWith("rock/") ? C("BCBDC3") : C("D2C4B1");
            var mat = Lit("Import " + key.Replace('/', '-'), tint, texture);
            modelMaterials[(key, source)] = mat;
            return mat;
        }
    }
}
