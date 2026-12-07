using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowHalls.Editor
{
    public static partial class BuildFoundation
    {
        public static Transform AddRegistrarConcreteWallInOpenScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open Foundation in Edit Mode first.");
            var upper = GameObject.Find("SchoolEnvironment/Exterior_MainBuilding/UpperFloors_OpenLayout").transform;
            var existing = upper.Find("RegistrarCurvedConcreteWall");
            if (existing != null) return existing;

            var wall = BuildRegistrarConcreteWall(upper);
            Undo.RegisterCreatedObjectUndo(wall.gameObject, "Add the curved concrete stair wall");
            return wall;
        }

        static Transform BuildRegistrarConcreteWall(Transform upper)
        {
            const int segments = 48;
            const int doorwaySegments = 10;
            const float outerRadius = 3.55f;
            const float innerRadius = 3.34f;
            const float doorwayHeight = 2.42f;
            const float plinthHeight = .40f;
            const float grade = -.005f;
            var pivot = new Vector3(RegistrarCurve.x, 0f, RegistrarCurve.y);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var concreteFaces = new List<int>();
            var blueFaces = new List<int>();

            Vector3 P(float a, float radius, float y) => StairPoint(a, radius, y) - pivot;
            Vector3 Radial(float a) => new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a) / 1.15f).normalized;
            Vector3 Tangent(float a) => new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a) * 1.15f).normalized;
            float Angle(int index) => Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, index / (float)segments);

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc,
                Vector3 nd, List<int> faces)
            {
                int index = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                normals.AddRange(new[] { na, nb, nc, nd });
                faces.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
            }

            void FlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, List<int> faces)
                => Quad(a, b, c, d, normal, normal, normal, normal, faces);

            void CurvedFaces(float a, float b, float bottom, float top, List<int> faces)
            {
                var na = Radial(a);
                var nb = Radial(b);
                Quad(P(a, outerRadius, bottom), P(a, outerRadius, top), P(b, outerRadius, top),
                    P(b, outerRadius, bottom), na, na, nb, nb, faces);
                Quad(P(b, innerRadius, bottom), P(b, innerRadius, top), P(a, innerRadius, top),
                    P(a, innerRadius, bottom), -nb, -nb, -na, -na, faces);
            }

            for (int i = 0; i < segments; i++)
            {
                float a = Angle(i);
                float b = Angle(i + 1);
                bool overDoorway = i < doorwaySegments;
                float bottom = overDoorway ? doorwayHeight : grade;
                if (!overDoorway) CurvedFaces(a, b, grade, plinthHeight, blueFaces);
                CurvedFaces(a, b, overDoorway ? doorwayHeight : plinthHeight, SecondFloorY, concreteFaces);
                FlatQuad(P(a, innerRadius, SecondFloorY), P(b, innerRadius, SecondFloorY),
                    P(b, outerRadius, SecondFloorY), P(a, outerRadius, SecondFloorY), Vector3.up, concreteFaces);
                FlatQuad(P(a, outerRadius, bottom), P(b, outerRadius, bottom),
                    P(b, innerRadius, bottom), P(a, innerRadius, bottom), Vector3.down, concreteFaces);
            }

            float first = Angle(0);
            float jamb = Angle(doorwaySegments);
            float last = Angle(segments);
            FlatQuad(P(first, outerRadius, doorwayHeight), P(first, innerRadius, doorwayHeight),
                P(first, innerRadius, SecondFloorY), P(first, outerRadius, SecondFloorY), -Tangent(first), concreteFaces);
            FlatQuad(P(jamb, outerRadius, grade), P(jamb, innerRadius, grade),
                P(jamb, innerRadius, doorwayHeight), P(jamb, outerRadius, doorwayHeight), -Tangent(jamb), concreteFaces);
            FlatQuad(P(last, innerRadius, grade), P(last, outerRadius, grade),
                P(last, outerRadius, SecondFloorY), P(last, innerRadius, SecondFloorY), Tangent(last), concreteFaces);

            var mesh = new Mesh { name = "RegistrarCurvedConcreteWall", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(concreteFaces, 0);
            mesh.SetTriangles(blueFaces, 1);
            mesh.RecalculateBounds();
            mesh = SaveAsset(mesh, Root + "/Meshes/RegistrarCurvedConcreteWall.asset");

            var wall = new GameObject("RegistrarCurvedConcreteWall", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            wall.transform.SetParent(upper, false);
            wall.transform.position = pivot;
            wall.GetComponent<MeshFilter>().sharedMesh = mesh;
            wall.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/PaleBluePlaster.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SchoolBlue.mat")
            };
            wall.GetComponent<MeshCollider>().sharedMesh = mesh;
            return wall.transform;
        }
    }
}
