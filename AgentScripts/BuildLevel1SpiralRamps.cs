using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildLevel1SpiralRamps
{
    const string Folder = "Assets/Models/Scenes/!SavedPrefab/";

    public static string Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Level1_Final" || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open Level1_Final in Edit Mode.");

        var groups = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true))
            .Where(x => x.gameObject.activeSelf && x.name.StartsWith("Ramp Segment ") &&
                int.TryParse(x.name.Substring(13), out _))
            .GroupBy(x => x.parent).ToArray();
        if (groups.Length == 0) throw new InvalidOperationException("No active ramp placeholders found.");
        foreach (var group in groups)
        {
            if (group.Count() < 2 || group.Any(t => t.GetComponent<BoxCollider>() == null))
                throw new InvalidOperationException("Missing ramp geometry in " + group.Key.name);
            if (AssetDatabase.LoadMainAssetAtPath(Folder + group.Key.name + " Spiral Ramp.prefab") != null)
                throw new InvalidOperationException("Ramp prefab already exists for " + group.Key.name);
        }

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Replace Level 1 Spiral Ramps");
        var wood = MaterialAsset("Spiral Ramp Wood", new Color(.47f,.24f,.10f));
        var darkWood = MaterialAsset("Spiral Ramp Dark Wood", new Color(.39f,.18f,.075f));
        var rope = MaterialAsset("Spiral Ramp Rope", new Color(.73f,.54f,.30f));
        foreach (var group in groups)
            Build(group.Key, group.OrderBy(t => int.Parse(t.name.Substring(13))).ToArray(), wood, darkWood, rope);

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        return groups.Length + " ramp prefabs, " + groups.Sum(g => g.Count()) + " placeholders replaced.";
    }

    static Material MaterialAsset(string name, Color color)
    {
        var path = Folder + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", .13f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void Build(Transform route, Transform[] segments, Material wood, Material darkWood, Material rope)
    {
        var centers = segments.Select(t => {
            var box = t.GetComponent<BoxCollider>();
            return route.InverseTransformPoint(t.TransformPoint(box.center + Vector3.up * box.size.y * .5f));
        }).ToArray();

        var mid = new Vector3[centers.Length + 1];
        var first = segments[0];
        var last = segments[segments.Length - 1];
        Vector3 End(Transform segment, Vector3 center, Vector3 direction)
        {
            Vector3 half = route.InverseTransformVector(segment.TransformVector(
                Vector3.forward * segment.GetComponent<BoxCollider>().size.z * .5f));
            return center + (Vector3.Dot(half, direction) >= 0 ? half : -half);
        }
        mid[0] = End(first, centers[0], centers[0] - centers[1]);
        mid[mid.Length - 1] = End(last, centers[centers.Length - 1], centers[centers.Length - 1] - centers[centers.Length - 2]);
        for (int i = 1; i < mid.Length - 1; i++) mid[i] = (centers[i - 1] + centers[i]) * .5f;

        var left = new Vector3[mid.Length];
        var right = new Vector3[mid.Length];
        for (int i = 0; i < mid.Length; i++)
        {
            var segment = segments[Mathf.Min(i, segments.Length - 1)];
            float halfWidth = route.InverseTransformVector(segment.TransformVector(
                Vector3.right * segment.GetComponent<BoxCollider>().size.x * .5f)).magnitude;
            Vector3 tangent = mid[Mathf.Min(i + 1, mid.Length - 1)] - mid[Mathf.Max(i - 1, 0)];
            Vector3 side = Vector3.Cross(tangent, Vector3.up).normalized * halfWidth;
            left[i] = mid[i] + side;
            right[i] = mid[i] - side;
        }

        string name = route.name + " Spiral Ramp";
        var root = new GameObject(name);
        root.layer = first.gameObject.layer;
        var deck = new Geometry();
        var rails = new Geometry();
        const float depth = .18f;
        Vector3 down = Vector3.down * depth;
        for (int i = 0; i < mid.Length - 1; i++)
        {
            for (int plank = 0; plank < 3; plank++)
            {
                float a = plank / 3f, b = (plank + 1) / 3f;
                var l0 = Vector3.Lerp(left[i], left[i + 1], a);
                var r0 = Vector3.Lerp(right[i], right[i + 1], a);
                var l1 = Vector3.Lerp(left[i], left[i + 1], b);
                var r1 = Vector3.Lerp(right[i], right[i + 1], b);
                deck.Quad(l0, l1, r1, r0, (i + plank) % 3 == 0 ? 1 : 0);
            }
            deck.Quad(left[i] + down, left[i + 1] + down, left[i + 1], left[i], 1);
            deck.Quad(right[i], right[i + 1], right[i + 1] + down, right[i] + down, 1);
            deck.Quad(right[i], right[i] + down, left[i] + down, left[i], 1);
            rails.Box(left[i] - Vector3.up*.12f, Vector3.Lerp(left[i], right[i], .55f) - Vector3.up*.52f, .16f, 1);
        }
        int end = mid.Length - 1;
        deck.Quad(left[end], left[end] + down, right[end] + down, right[end], 1);
        AddRailing(left);
        AddRailing(right);

        void AddRailing(Vector3[] edge)
        {
            for (int i = 0; i < edge.Length; i++)
            {
                Vector3 from = Vector3.Lerp(edge[i], mid[i], .08f);
                rails.Box(from, from + Vector3.up * .9f, .12f, 1);
                if (i == edge.Length - 1) continue;
                Vector3 a = from + Vector3.up * .78f;
                Vector3 b = Vector3.Lerp(edge[i + 1], mid[i + 1], .08f) + Vector3.up * .78f;
                Vector3 previous = a;
                for (int j = 1; j <= 5; j++)
                {
                    float t = j / 5f;
                    Vector3 next = Vector3.Lerp(a, b, t) - Vector3.up * (.44f * t * (1f - t));
                    rails.Box(previous, next, .055f, 0);
                    previous = next;
                }
            }
        }

        var deckMesh = SaveMesh(deck, name + " Deck");
        root.AddComponent<MeshFilter>().sharedMesh = deckMesh;
        root.AddComponent<MeshRenderer>().sharedMaterials = new[] { wood, darkWood };
        var collision = new Geometry();
        for (int i = 0; i < mid.Length - 1; i++) collision.Quad(left[i], left[i + 1], right[i + 1], right[i], 0);
        root.AddComponent<MeshCollider>().sharedMesh = SaveMesh(collision, name + " Collider");
        var rail = new GameObject("Posts, Braces and Rope Rails");
        rail.transform.SetParent(root.transform, false);
        rail.AddComponent<MeshFilter>().sharedMesh = SaveMesh(rails, name + " Rail");
        rail.AddComponent<MeshRenderer>().sharedMaterials = new[] { rope, darkWood };
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        if (prefab == null) throw new InvalidOperationException("Failed to create " + name);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, route);
        Undo.RegisterCreatedObjectUndo(instance, "Create Spiral Ramp");
        foreach (Transform old in segments)
        {
            Undo.RecordObject(old.gameObject, "Disable Ramp Placeholder");
            old.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);
        }
    }

    static Mesh SaveMesh(Geometry geometry, string name)
    {
        var mesh = new Mesh { name = name, subMeshCount = 2 };
        mesh.SetVertices(geometry.vertices);
        mesh.SetTriangles(geometry.triangles[0], 0);
        mesh.SetTriangles(geometry.triangles[1], 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var path = Folder + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        return existing;
    }

    public static string FitFoxPine()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Level1_Final" || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open Level1_Final in Edit Mode.");

        var objects = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var old = objects.Single(t => t.name == "Fox tree route Spiral Ramp");
        var fitted = objects.SingleOrDefault(t => t.name == "Fox Pine Spiral Ramp with Landing");
        var pine = objects.Single(t => t.name == "GiantPine");
        var landing = objects.Where(t => t.name == "PlankPlatform")
            .OrderBy(t => (t.position - pine.position).sqrMagnitude).First().GetComponent<Collider>().bounds;
        var terrain = Terrain.activeTerrains.Single(t => t.gameObject.scene == scene);
        var filter = pine.GetComponent<MeshFilter>();
        var mesh = filter.sharedMesh;
        var vertices = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
        var indices = mesh.triangles;
        Vector3 origin = new Vector3(pine.position.x, landing.max.y, pine.position.z);
        const float width = 2.8f;
        const int steps = 120;
        // Open ground on the hillside side of the approach shown in the reference.
        const float entryAngle = -55f * Mathf.Deg2Rad;
        const float entryRadius = 5.1f;
        var start = origin + new Vector3(Mathf.Cos(entryAngle), 0, Mathf.Sin(entryAngle)) * entryRadius;
        float bottom = terrain.SampleHeight(start) + terrain.transform.position.y + .035f;
        float TrunkRadius(float y)
        {
            float radius = 0f;
            for (int i = 0; i < indices.Length; i += 3)
                for (int j = 0; j < 3; j++)
                {
                    var a = vertices[indices[i + j]];
                    var b = vertices[indices[i + (j + 1) % 3]];
                    if ((a.y > y) == (b.y > y)) continue;
                    var p = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y)) - origin;
                    radius = Mathf.Max(radius, new Vector2(p.x, p.z).magnitude);
                }
            return radius;
        }

        var left = new Vector3[steps + 4];
        var right = new Vector3[left.Length];
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float y = Mathf.Lerp(bottom, landing.max.y, t);
            float angle = Mathf.Lerp(entryAngle, -Mathf.PI * .5f + 6f * Mathf.PI, t);
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            float preferred = Mathf.Lerp(entryRadius, 4.05f, t);
            float inset = Mathf.Max(TrunkRadius(y), TrunkRadius(y - .18f)) + width * .5f - .35f;
            float radius = Mathf.Max(preferred, inset);
            Vector3 center = radial * radius + Vector3.up * (y - origin.y);
            left[i] = center - radial * (width * .5f);
            right[i] = center + radial * (width * .5f);
        }
        var lip = (left[steps] + right[steps]) * .5f;
        if (origin.z + lip.z - width * .5f < landing.min.z ||
            origin.z + lip.z + width * .5f > landing.max.z)
            throw new InvalidOperationException("The ramp exit is wider than the available landing edge.");
        float exit = landing.min.x - origin.x + .6f;
        for (int i = 1; i <= 3; i++)
        {
            float x = Mathf.Lerp(lip.x, exit, i / 3f);
            left[steps + i] = left[steps] + Vector3.right * (x - lip.x);
            right[steps + i] = right[steps] + Vector3.right * (x - lip.x);
        }

        var deck = new Geometry();
        var collision = new Geometry();
        var rails = new Geometry();
        Vector3 down = Vector3.down * .18f;
        for (int i = 0; i < left.Length - 1; i++)
        {
            deck.Quad(left[i], left[i + 1], right[i + 1], right[i], i % 4 == 0 ? 1 : 0);
            collision.Quad(left[i], left[i + 1], right[i + 1], right[i], 0);
            deck.Quad(left[i]+down, left[i+1]+down, left[i+1], left[i], 1);
            deck.Quad(right[i], right[i+1], right[i+1]+down, right[i]+down, 1);
            deck.Quad(left[i]+down, right[i]+down, right[i+1]+down, left[i+1]+down, 1);
            if (i < steps && i % 5 == 0)
                rails.Box(left[i] + down, Vector3.Lerp(left[i], right[i], .55f) - Vector3.up*.54f, .14f, 1);
        }
        deck.Quad(right[0], right[0]+down, left[0]+down, left[0], 1);
        // Butt the visible planks against the platform while overlapping the walking surfaces.
        float visibleScale = (exit - lip.x - .6f) / (exit - lip.x);
        for (int i = steps * 16; i < (steps + 3) * 16; i++)
        {
            var vertex = deck.vertices[i];
            vertex.x = Mathf.LerpUnclamped(lip.x, vertex.x, visibleScale);
            deck.vertices[i] = vertex;
        }
        foreach (var edge in new[] { right })
        {
            for (int i = 0; i <= steps; i += 5)
            {
                rails.Box(edge[i], edge[i] + Vector3.up * .9f, .11f, 1);
                if (i == steps) continue;
                var previous = edge[i] + Vector3.up * .77f;
                for (int j = 1; j <= 5; j++)
                {
                    float t = j / 5f;
                    var next = edge[i+j] + Vector3.up * (.77f - .42f*t*(1f-t));
                    rails.Box(previous, next, .05f, 0);
                    previous = next;
                }
            }
        }

        const string name = "Fox Pine Spiral Ramp with Landing";
        if (fitted != null)
        {
            SaveMesh(deck, name + " Deck");
            SaveMesh(collision, name + " Collider");
            SaveMesh(rails, name + " Rails");
            AssetDatabase.SaveAssets();
            return $"Deck width {width:F2} m, entry {start.x:F2}, {bottom:F2}, {start.z:F2}, landing {landing.max.y:F3}";
        }
        var root = new GameObject(name);
        root.layer = old.gameObject.layer;
        root.AddComponent<MeshFilter>().sharedMesh = SaveMesh(deck, name + " Deck");
        var wood = MaterialAsset("Spiral Ramp Wood", new Color(.47f,.24f,.10f));
        var dark = MaterialAsset("Spiral Ramp Dark Wood", new Color(.39f,.18f,.075f));
        root.AddComponent<MeshRenderer>().sharedMaterials = new[] { wood, dark };
        root.AddComponent<MeshCollider>().sharedMesh = SaveMesh(collision, name + " Collider");
        var rail = new GameObject("Posts, Braces and Rope Rails");
        rail.transform.SetParent(root.transform, false);
        rail.AddComponent<MeshFilter>().sharedMesh = SaveMesh(rails, name + " Rails");
        rail.AddComponent<MeshRenderer>().sharedMaterials = new[] {
            MaterialAsset("Spiral Ramp Rope", new Color(.73f,.54f,.30f)), dark };
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        if (prefab == null) throw new InvalidOperationException("Could not save the fitted ramp.");

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fit Fox Ramp to Pine and Platform");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.position = origin;
        Undo.RegisterCreatedObjectUndo(instance, "Place Fitted Fox Ramp");
        Undo.SetTransformParent(instance.transform, old.parent, "Group Fitted Fox Ramp");
        Undo.RecordObject(old.gameObject, "Disable Previous Fox Ramp");
        old.gameObject.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        return $"Deck width {width:F2} m, terrain entry {bottom:F3}, landing {landing.max.y:F3}, platform overlap .60 m";
    }

    sealed class Geometry
    {
        public readonly List<Vector3> vertices = new();
        public readonly List<int>[] triangles = { new(), new() };
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            triangles[material].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        public void Box(Vector3 a, Vector3 b, float width, int material)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .95f ? Vector3.forward : Vector3.up).normalized * width * .5f;
            Vector3 v = Vector3.Cross(axis, u).normalized * width * .5f;
            Vector3[] ring = { u + v, -u + v, -u - v, u - v };
            for (int i = 0; i < 4; i++)
            {
                int n = (i + 1) % 4;
                Quad(a + ring[i], a + ring[n], b + ring[n], b + ring[i], material);
            }
            Quad(a + ring[3], a + ring[2], a + ring[1], a + ring[0], material);
            Quad(b + ring[0], b + ring[1], b + ring[2], b + ring[3], material);
        }
    }
}
