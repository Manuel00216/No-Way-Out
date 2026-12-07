using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowHalls.Editor
{
    public static partial class BuildFoundation
    {
        public static Transform CloseRoundedTowerSeamsInOpenScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open Foundation in Edit Mode first.");
            var facade = GameObject.Find("SchoolEnvironment/Exterior_MainBuilding").transform;
            var existing = facade.Find("RoundedCornerContinuousBands");
            if (existing != null) return existing;
            var bands = BuildRoundedTowerBands(facade,
                facade.Find("RoundedCornerLowerGlazing"),
                facade.Find("RoundedCornerUpperGlazing"),
                facade.Find("RoundedCornerRoofLip"),
                AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SchoolBlue.mat"));
            Undo.RegisterCreatedObjectUndo(bands.gameObject, "Close the rounded facade seams");
            return bands;
        }

        static Transform BuildRoundedTowerBands(Transform facade, Transform lower, Transform upper,
            Transform roof, Material material)
        {
            var low = lower.GetComponent<Renderer>().bounds;
            var high = upper.GetComponent<Renderer>().bounds;
            var roofEdge = roof.GetComponent<Renderer>().bounds;
            const float lip = .025f;
            // Stay behind the gold trim even between the corners of its cylinder.
            float radius = Mathf.Max(low.extents.x, high.extents.x) + .06f;
            var axis = new Vector3(high.center.x, 0f, high.center.z);
            var bands = new GameObject("RoundedCornerContinuousBands").transform;
            bands.SetParent(facade, false);
            bands.position = axis;
            BuildTowerRing("RoundedCornerMiddleInfill", bands, radius,
                low.max.y - lip, high.min.y + lip, material, true);
            BuildTowerRing("RoundedCornerRoofInfill", bands, radius,
                high.max.y - lip, roofEdge.min.y + lip, material);
            return bands;
        }

        static void BuildTowerRing(string name, Transform parent, float radius, float bottom, float top, Material material, bool room203DoorGap = false)
        {
            const int segments = 60;
            const float thickness = .18f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 Radial(int i)
            {
                float angle = i * 2f * Mathf.PI / segments;
                return new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                int start = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                normals.AddRange(new[] { na, nb, nc, nd });
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            for (int i = 0; i < segments; i++)
            {
                Vector3 a = Radial(i), b = Radial(i + 1);
                if (room203DoorGap)
                {
                    float midAngle = Mathf.Atan2((a.z + b.z) * 0.5f, (a.x + b.x) * 0.5f) * Mathf.Rad2Deg;
                    if (Mathf.Abs(Mathf.DeltaAngle(181.26f, midAngle)) <= 10.5f)
                        continue;
                }
                Vector3 oa = a * radius, ob = b * radius;
                Vector3 ia = a * (radius - thickness), ib = b * (radius - thickness);
                var low = Vector3.up * bottom;
                var high = Vector3.up * top;
                Quad(oa + low, oa + high, ob + high, ob + low, a, a, b, b);
                Quad(ib + low, ib + high, ia + high, ia + low, -b, -b, -a, -a);
                Quad(ia + high, ib + high, ob + high, oa + high,
                    Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                Quad(oa + low, ob + low, ib + low, ia + low,
                    Vector3.down, Vector3.down, Vector3.down, Vector3.down);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var ring = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(parent, false);
            ring.GetComponent<MeshFilter>().sharedMesh = SaveAsset(mesh, Root + "/Meshes/" + name + ".asset");
            ring.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}


