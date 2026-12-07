using System.Collections.Generic;
using System.Linq;
using TwoTails.Blockout;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TwoTails.Level1
{
    public sealed partial class BuildNightForest
    {
        private static int EventFor(int id) => id switch
        {
            36 => 1, 37 or 38 or 47 or 50 or 52 or 53 or 54 or 55 or 56 => 3,
            39 or 40 or 63 => 4, 41 or 51 or 59 or 61 or 62 or 68 => 5,
            42 or 64 or 69 => 6, 44 or 45 or 46 or 66 => 7, 43 or 65 => 8,
            48 or 49 or 57 or 58 or 70 => 9, 67 => 10, _ => 2
        };

        private void BuildTerrain()
        {
            foreach (var pair in geometry)
            {
                var marker = pair.Value;
                if (!marker.gameObject.activeInHierarchy) continue;
                int id = pair.Key;
                int zone = EventFor(id);
                var source = marker.transform;
                bool boards = id is 47 or 48 or 49 or 50 or 51 or 52 or 53 or 68 or 70;
                Material face = boards ? wood : id is 54 or 46 ? vine : id is >= 55 and <= 59 ? bark : rock;
                bool cap = marker.geometryType == GeometryKind.Terrain || id is 44 or 45 or 66 or 67;
                Skin(source, cap ? (id == 43 ? earth : moss) : face, face, marker.QualifiedId);
                if (marker.geometryType == GeometryKind.Terrain || id is 44 or 45)
                    AddSkirt(source, rocksByZone[zone], id == 36 ? 12f : id is 39 or 42 ? 8f : 6f, marker.QualifiedId);
            }

            foreach (var target in preexisting.Where(t => t.parent != null && t.parent.name.StartsWith("L1-E02") &&
                        t.name.StartsWith("Landing ")))
            {
                Skin(target, moss, rock, target.name);
                AddSkirt(target, rocksByZone[2], target.position.y - Mathf.Max(1f, target.position.y * .33f), target.name);
            }

            // Keep the existing ground collider as the unchanged fail-floor. The horizon and ravine
            // now supply the visual floor, with none of their hills able to catch a falling controller.
            var reference = Existing("Gound Reference");
            if (reference != null && reference.TryGetComponent<Renderer>(out var floor)) floor.enabled = false;
            BackgroundRelief("Western forest ridge", -105, -47, -248, 32, 1);
            BackgroundRelief("Eastern forest ridge", 57, 122, -268, 22, 8);
            BackgroundRelief("Far mountain silhouettes", -85, 88, -297, -245, 16);
            BackgroundRelief("Sanctuary distant hills", -52, 67, 9, 62, 11);
        }

        private Mesh MeshAsset(string name, List<Vector3> verts, List<Vector2> uv, List<int> faces,
            List<int> top = null)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = top == null ? 1 : 2;
            mesh.SetTriangles(faces, 0);
            if (top != null) mesh.SetTriangles(top, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Asset(mesh, $"{++meshNumber:000} {name}");
        }

        private void Skin(Transform source, Material top, Material side, string identifier)
        {
            if (source == null || !source.TryGetComponent<MeshFilter>(out var filter) ||
                !source.TryGetComponent<MeshRenderer>(out var original) || !original.enabled ||
                filter.sharedMesh == null) return;
            var mesh = filter.sharedMesh;
            var raw = mesh.vertices;
            var triangles = mesh.triangles;
            var vertices = new List<Vector3>(triangles.Length);
            var uv = new List<Vector2>(triangles.Length);
            var sides = new List<int>();
            var caps = new List<int>();
            const float metresPerTile = 3.6f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = raw[triangles[i]];
                var b = raw[triangles[i + 1]];
                var c = raw[triangles[i + 2]];
                var normal = Vector3.Cross(source.TransformVector(b - a), source.TransformVector(c - a)).normalized;
                var indices = normal.y > .54f ? caps : sides;
                foreach (var v in new[] { a, b, c })
                {
                    indices.Add(vertices.Count);
                    vertices.Add(v);
                    var point = source.TransformVector(v);
                    uv.Add(Mathf.Abs(normal.y) > .54f ? new Vector2(point.x, point.z) / metresPerTile :
                        new Vector2(Mathf.Abs(normal.x) > .55f ? point.z : point.x, point.y) / metresPerTile);
                }
            }
            if (vertices.Count == 0) return;
            var skin = Visual("Surface • " + identifier.Split('/').Last(), source,
                MeshAsset($"Surface {source.name}", vertices, uv, sides, caps), side);
            var renderer = skin.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { side, top };
            renderer.shadowCastingMode = original.shadowCastingMode;
            renderer.receiveShadows = original.receiveShadows;
            original.enabled = false;
            mapping.Add($"{identifier} -> {source.name}/Surface ({mesh.vertexCount} source vertices, physical mesh retained)");
        }

        private void AddSkirt(Transform source, Transform parent, float depth, string identifier)
        {
            var mesh = source.GetComponent<MeshFilter>().sharedMesh;
            var raw = mesh.vertices;
            var tri = mesh.triangles;
            var edgeUses = new Dictionary<(Vector3Int, Vector3Int), int>();
            var edges = new List<(Vector3 a, Vector3 b, (Vector3Int, Vector3Int) key)>();
            static Vector3Int Quantize(Vector3 point) => Vector3Int.RoundToInt(point * 1000f);
            static bool First(Vector3Int a, Vector3Int b) =>
                a.x < b.x || a.x == b.x && (a.y < b.y || a.y == b.y && a.z < b.z);
            for (int i = 0; i < tri.Length; i += 3)
            {
                var a = source.TransformPoint(raw[tri[i]]);
                var b = source.TransformPoint(raw[tri[i+1]]);
                var c = source.TransformPoint(raw[tri[i+2]]);
                if (Vector3.Cross(b - a, c - a).normalized.y < .70f) continue;
                foreach (var edge in new[] { (a,b), (b,c), (c,a) })
                {
                    var q = Quantize(edge.Item1);
                    var r = Quantize(edge.Item2);
                    var key = First(q,r) ? (q,r) : (r,q);
                    edgeUses.TryGetValue(key, out int count);
                    edgeUses[key] = count + 1;
                    edges.Add((edge.Item1, edge.Item2, key));
                }
            }
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            var uv = new List<Vector2>();
            foreach (var (a,b,key) in edges.Where(edge => edgeUses[edge.key] == 1))
            {
                float length = Vector3.Distance(a, b);
                int segments = Mathf.Clamp(Mathf.CeilToInt(length / 2.2f), 1, 24);
                Vector3 outward = Vector3.Cross(Vector3.up, b - a).normalized;
                int begin = vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    Vector3 p = Vector3.Lerp(a,b,i/(float)segments);
                    // Noise in world coordinates keeps the rings welded at adjacent top-edge corners.
                    float f = Mathf.PerlinNoise(p.x*.31f+36f,p.z*.33f+12f);
                    float g = Mathf.PerlinNoise(p.x*.48f+6f,p.z*.43f+23f);
                    Vector3 inner = Vector3.ProjectOnPlane(source.position - p, Vector3.up).normalized;
                    if (inner.sqrMagnitude <= .01f) inner = -outward;
                    vertices.Add(p + Vector3.down * .18f);
                    vertices.Add(p + Vector3.down * (depth * .19f + f * .52f) + inner * (.05f + f * .64f));
                    vertices.Add(p + Vector3.down * (depth * (.52f + f * .14f)) + inner * (.24f + g * 1.7f));
                    vertices.Add(p + Vector3.down * (depth * (.84f + g * .22f)) + inner * (.2f + f * 1.3f));
                    for (int j=0;j<4;j++) uv.Add(new Vector2(i * length / segments, vertices[vertices.Count-4+j].y) / 4f);
                    if (i == segments) continue;
                    for (int ring = 0; ring < 3; ring++)
                    {
                        int k = begin + i*4 + ring;
                        faces.AddRange(new[] {k,k+1,k+4,k+4,k+1,k+5});
                    }
                }
            }
            if (faces.Count == 0) return;
            var m = cliffMaterial != null ? cliffMaterial : NewCliffMaterial();
            Visual("Layered escarpment • " + identifier.Split('/').Last(), parent,
                MeshAsset($"Escarpment {source.name}",vertices,uv,faces),m);
            mapping.Add($"{identifier} -> cliff derived from {edges.Count(e => edgeUses[e.key] == 1)} welded mesh boundary edges");
        }

        private Material cliffMaterial;
        private Material NewCliffMaterial()
        {
            cliffMaterial = Lit("Two-sided shale", C("DEE1E6"), rock.GetTexture("_BaseMap"));
            cliffMaterial.SetFloat("_Cull", 0);
            EditorUtility.SetDirty(cliffMaterial);
            return cliffMaterial;
        }

        private void BackgroundRelief(string label, float minX, float maxX, float minZ, float maxZ, float high)
        {
            const int u = 16, v = 24;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            for (int z=0;z<=v;z++)
            for (int x=0;x<=u;x++)
            {
                float px=Mathf.Lerp(minX,maxX,x/(float)u), pz=Mathf.Lerp(minZ,maxZ,z/(float)v);
                float envelope=Mathf.Sin(x/(float)u*Mathf.PI)*Mathf.Sin(z/(float)v*Mathf.PI);
                float ridge=Mathf.PerlinNoise(px*.045f+5f,pz*.05f+12f);
                float hill=-2f + envelope*(ridge*20f+high);
                vertices.Add(new Vector3(px,hill,pz));
                uv.Add(new Vector2(px,pz)/9f);
                if (x==u||z==v) continue;
                int k=z*(u+1)+x;
                faces.AddRange(new[]{k,k+u+1,k+1,k+1,k+u+1,k+u+2});
            }
            Visual(label,background,MeshAsset(label,vertices,uv,faces),rock);
        }
    }
}
