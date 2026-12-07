using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowHalls.Editor
{
    public static partial class UndergroundParkingReconstruction
    {
        const string StairwellName = "Ground floor to underground parking stair";
        const float GroundEdge = 9.24f;
        const float DescentZ = 33.06f;
        const float ReturnZ = 31.49f;
        const int ReturnRisers = 5;
        static readonly Rect Shaft = Rect.MinMaxRect(5.84f, 30.82f, GroundEdge, 33.68f);

        static Transform FindAdmissionFlight(Transform school) =>
            school.Find("Admission_WinderStaircase/Ground to Second/Left straight flight");

        [MenuItem("No Way Out/Refit Underground Stairwell")]
        public static void RefitUndergroundStairwell()
        {
            var school = GameObject.Find("SchoolEnvironment")?.transform;
            var parking = school?.Find("Exterior_MainBuilding/Courtyard_UndergroundParking");
            var basement = parking?.Find("ReferenceVideo_BasementParking");
            if (basement == null || FindAdmissionFlight(school) == null)
                throw new InvalidOperationException("Open Foundation with the Admission stair and underground parking before refitting the stairwell.");
            FitStairwell(parking, school, basement);
            EditorSceneManager.MarkSceneDirty(basement.gameObject.scene);
        }

        static void FitStairwell(Transform parking, Transform school, Transform basement)
        {
            var source = FindAdmissionFlight(school);
            var sourceRamp = source.Find("Continuous walkable stair collision").GetComponent<BoxCollider>();
            var half = sourceRamp.size * .5f;
            Vector3 low = sourceRamp.transform.TransformPoint(sourceRamp.center + new Vector3(0, half.y, -half.z));
            Vector3 high = sourceRamp.transform.TransformPoint(sourceRamp.center + new Vector3(0, half.y, half.z));
            float width = sourceRamp.size.x;
            float going = Mathf.Abs(high.x - low.x) / 10f;
            float turnX = GroundEdge - Mathf.Abs(high.x - low.x);
            float turnY = low.y - high.y;
            var treads = source.Find("Even treads and slip strips");
            var tread = treads.Find("Tread 01");
            var nosing = treads.Find("Recessed stainless nosing");
            var rail = source.GetComponentsInChildren<Renderer>().First(r => r.name == "Round brushed stainless handrail");
            var post = source.GetComponentsInChildren<Renderer>().First(r => r.name == "Stainless post");
            var glass = source.GetComponentsInChildren<Renderer>().First(r => r.name == "Tempered glass panel");
            var structure = source.Find("Solid concrete flight and sloped soffit").GetComponent<Renderer>().sharedMaterial;
            var floor = school.Find("GroundFloor_FromReference/Room_rear102/Floor");
            var wall = school.Find("Admission_WinderStaircase/Ground entrance across from Admission/Stair north enclosure");
            var skirting = school.Find("Admission_WinderStaircase/Ground entrance across from Admission/North blue stair skirting");
            var landingSource = source.parent.Find("Flat 180-degree intermediate landing/Concrete intermediate landing slab");

            foreach (string name in new[] { StairwellName, "Room 102 tiled floor around basement stair" })
            {
                var old = basement.Find(name);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            }

            var stair = NewGroup(StairwellName, basement);
            var slabCuts = NewGroup("Slabs around stair opening", stair);
            CutInteriorStairOpening(school, basement, Shaft);
            CutSlabs(parking, "CourtyardExteriorSubstrate", Shaft, slabCuts);
            CutSlabs(basement, "Low concrete roof", Shaft, slabCuts);
            CutSlabs(basement, "Exposed long beam", Rect.MinMaxRect(Shaft.xMin, Shaft.yMin, 9.47f, Shaft.yMax), slabCuts);

            // The existing left flight is turned around horizontally, so its intact upper end
            // becomes the entry to the descent while its glass follows the inside edge.
            var descent = UnityEngine.Object.Instantiate(source.gameObject, stair);
            descent.name = "Wall-side flight (matching Admission stair)";
            var rotation = Quaternion.Euler(0, 180, 0);
            descent.transform.SetPositionAndRotation(
                new Vector3(GroundEdge, 0, DescentZ) + rotation * (source.position - high),
                rotation * source.rotation);
            Undo.RegisterCreatedObjectUndo(descent, "Fit the matching basement stair flight");

            float thresholdStart = GroundEdge - going * .5f;
            FloorBox("Flush tiled stair threshold", thresholdStart, 9.55f, DescentZ - width * .5f,
                Shaft.yMax, 0, .09f, floor.GetComponent<Renderer>().sharedMaterial, stair);
            float landingEnd = turnX + going * .5f;
            float landingZ = ReturnZ - width * .5f;
            float landingNorth = DescentZ + width * .5f;
            float slabThickness = landingSource.localScale.y;
            float finish = tread.localScale.y;
            FloorBox("Concrete intermediate landing slab", Shaft.xMin, landingEnd, landingZ, landingNorth,
                turnY - finish, slabThickness, landingSource.GetComponent<Renderer>().sharedMaterial, stair);
            FloorBox("Charcoal finish on the intermediate landing", Shaft.xMin, landingEnd, landingZ, landingNorth,
                turnY, finish, tread.GetComponent<Renderer>().sharedMaterial, stair);

            var returnFlight = NewGroup("Return flight to garage", stair);
            BuildReturnFlight(landingEnd, turnY, going, width, tread, nosing, structure, returnFlight);
            float returnEnd = landingEnd + going * ReturnRisers;
            AddGuard(new Vector3(returnEnd, Floor, ReturnZ + width * .5f),
                new Vector3(landingEnd, turnY, ReturnZ + width * .5f), glass.sharedMaterial, rail, post, returnFlight);

            // Continue the existing stair bay's walls and skirting below the ground floor.
            var wallMaterial = wall.GetComponent<Renderer>().sharedMaterial;
            var baseMaterial = skirting.GetComponent<Renderer>().sharedMaterial;
            float depth = -Floor;
            float shaftZ = Shaft.center.y;
            Box("West stair enclosure", new Vector3(Shaft.xMin - .08f, Floor * .5f, shaftZ),
                new Vector3(.16f, depth, Shaft.height), wallMaterial, stair);
            foreach (float edge in new[] { Shaft.yMin, Shaft.yMax })
            {
                float sign = edge < shaftZ ? -1 : 1;
                Box("Stair bay wall", new Vector3(Shaft.center.x, Floor * .5f, edge + sign * .06f),
                    new Vector3(Shaft.width, depth, .12f), wallMaterial, stair);
                Box("Blue stair skirting", new Vector3(Shaft.center.x, Floor + .125f, edge - sign * .002f),
                    new Vector3(Shaft.width, .25f, .012f), baseMaterial, stair, false);
            }

            // Enclose the exposed rim. Leave the wall-side flight's entry open.
            AddGuard(new Vector3(Shaft.xMin, 0, Shaft.yMin), new Vector3(GroundEdge, 0, Shaft.yMin),
                glass.sharedMaterial, rail, post, stair);
            AddGuard(new Vector3(GroundEdge, 0, Shaft.yMin), new Vector3(GroundEdge, 0, DescentZ - .54f),
                glass.sharedMaterial, rail, post, stair);

            // The rim guard ends beside the descending rail, without leaving a drop between flights.
            AddGuard(new Vector3(GroundEdge, 0, DescentZ - .54f),
                new Vector3(GroundEdge - .29f, -.22f, DescentZ - .54f), glass.sharedMaterial, rail, post, stair);
        }

        static void CutSlabs(Transform parent, string name, Rect opening, Transform result)
        {
            foreach (var part in parent.Cast<Transform>().Where(t => t.name == name).ToArray())
            {
                if (part.GetComponent<BoxCollider>() is not BoxCollider box) continue;
                Vector3 center = part.TransformPoint(box.center);
                Vector3 half = Vector3.Scale(part.lossyScale, box.size) * .5f;
                var slab = Rect.MinMaxRect(center.x - half.x, center.z - half.z, center.x + half.x, center.z + half.z);
                var cut = Rect.MinMaxRect(Mathf.Max(slab.xMin, opening.xMin), Mathf.Max(slab.yMin, opening.yMin),
                    Mathf.Min(slab.xMax, opening.xMax), Mathf.Min(slab.yMax, opening.yMax));
                if (cut.width < .001f || cut.height < .001f) continue;
                var material = part.GetComponent<Renderer>().sharedMaterial;
                FloorBox(name + " west of stair", slab.xMin, cut.xMin, slab.yMin, slab.yMax, center.y + half.y, half.y * 2, material, result);
                FloorBox(name + " east of stair", cut.xMax, slab.xMax, slab.yMin, slab.yMax, center.y + half.y, half.y * 2, material, result);
                FloorBox(name + " south of stair", cut.xMin, cut.xMax, slab.yMin, cut.yMin, center.y + half.y, half.y * 2, material, result);
                FloorBox(name + " north of stair", cut.xMin, cut.xMax, cut.yMax, slab.yMax, center.y + half.y, half.y * 2, material, result);
                Toggle(part.gameObject, false);
            }
        }

        static void FloorBox(string name, float x0, float x1, float z0, float z1, float top, float thickness,
            Material material, Transform parent)
        {
            if (x1 - x0 < .001f || z1 - z0 < .001f) return;
            Box(name, new Vector3((x0 + x1) * .5f, top - thickness * .5f, (z0 + z1) * .5f),
                new Vector3(x1 - x0, thickness, z1 - z0), material, parent);
        }

        static void BuildReturnFlight(float start, float top, float going, float width, Transform tread,
            Transform nosing, Material structure, Transform parent)
        {
            float length = going * ReturnRisers;
            float rise = (top - Floor) / ReturnRisers;
            var treadSize = tread.localScale;
            var nosingSize = nosing.localScale;
            var treadMaterial = tread.GetComponent<Renderer>().sharedMaterial;
            var nosingMaterial = nosing.GetComponent<Renderer>().sharedMaterial;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();

            // Make a closed concrete profile with vertical risers and a single sloped soffit.
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0) (b, d) = (d, b);
                int i = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            }
            float left = ReturnZ - width * .5f, right = ReturnZ + width * .5f;
            float Soffit(float x) => top - (x - start) * rise / going - .28f;
            for (int i = 0; i < ReturnRisers; i++)
            {
                float x0 = start + i * going, x1 = x0 + going;
                float surface = top - (i + 1) * rise;
                float y = surface - treadSize.y;
                var a = new Vector3(x0, y, left);
                var b = new Vector3(x1, y, left);
                var c = new Vector3(x1, y, right);
                var d = new Vector3(x0, y, right);
                Quad(a, b, c, d, Vector3.up);
                Quad(a, d, d + Vector3.up * rise, a + Vector3.up * rise, Vector3.right);
                Quad(a, b, new Vector3(x1, Soffit(x1), left), new Vector3(x0, Soffit(x0), left), Vector3.back);
                Quad(d, c, new Vector3(x1, Soffit(x1), right), new Vector3(x0, Soffit(x0), right), Vector3.forward);
                if (i == ReturnRisers - 1) continue;
                Box($"Tread {i + 1:00}", new Vector3((x0 + x1) * .5f, surface - treadSize.y * .5f, ReturnZ),
                    treadSize, treadMaterial, parent, false);
                Box("Recessed stainless nosing", new Vector3(x1 - .023f, surface + nosingSize.y * .5f, ReturnZ + .02f),
                    nosingSize, nosingMaterial, parent, false);
            }
            float end = start + length;
            Quad(new Vector3(start, Soffit(start), left), new Vector3(start, Soffit(start), right),
                new Vector3(end, Soffit(end), right), new Vector3(end, Soffit(end), left), Vector3.down);
            AddMesh("Solid concrete flight and sloped soffit", parent, structure, vertices, triangles, uvs);

            // Use the same continuous collision surface as the upper stair so step edges do not snag the player.
            var ceilingEnd = new Vector3(start, top, ReturnZ);
            var floorEnd = new Vector3(end, Floor, ReturnZ);
            var slope = new GameObject("Continuous walkable stair collision", typeof(BoxCollider));
            slope.transform.SetParent(parent, false);
            slope.transform.rotation = Quaternion.LookRotation(ceilingEnd - floorEnd);
            slope.transform.position = (ceilingEnd + floorEnd) * .5f - slope.transform.up * .06f;
            slope.GetComponent<BoxCollider>().size = new Vector3(width, .12f, Vector3.Distance(ceilingEnd, floorEnd));
        }

        static GameObject AddMesh(string name, Transform parent, Material material, List<Vector3> vertices,
            List<int> triangles, List<Vector2> uvs)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static void AddGuard(Vector3 start, Vector3 end, Material glazing, Renderer rail, Renderer post, Transform parent)
        {
            const float height = 1.04f;
            var group = NewGroup("Glass and stainless guard", parent);
            int count = Mathf.Max(1, Mathf.CeilToInt(Vector3.ProjectOnPlane(end - start, Vector3.up).magnitude / .74f));
            for (int i = 0; i <= count; i++)
            {
                var point = Vector3.Lerp(start, end, i / (float)count);
                Box("Stainless post", point + Vector3.up * height * .5f, new Vector3(.034f, height, .034f), post.sharedMaterial, group);
                if (i == count) break;
                var next = Vector3.Lerp(start, end, (i + 1f) / count);
                var delta = next - point;
                var horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
                // Shear the glazing to follow the rail pitch while keeping its ends vertical.
                var panel = Box("Tempered glass panel", (point + next) * .5f + Vector3.up * .51f,
                    Vector3.one, glazing, group, false);
                panel.transform.rotation = Quaternion.LookRotation(horizontal);
                var mesh = UnityEngine.Object.Instantiate(panel.GetComponent<MeshFilter>().sharedMesh);
                var vertices = mesh.vertices;
                for (int j = 0; j < vertices.Length; j++)
                {
                    var v = vertices[j];
                    vertices[j] = new Vector3(v.x * .022f, v.y * .91f + v.z * delta.y,
                        v.z * (horizontal.magnitude - .016f));
                }
                mesh.name = "Tempered glass guard panel";
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                panel.GetComponent<MeshFilter>().sharedMesh = mesh;
                panel.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            var handrail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handrail.name = "Round brushed stainless handrail";
            handrail.transform.SetParent(group, false);
            handrail.transform.SetPositionAndRotation((start + end) * .5f + Vector3.up * height,
                Quaternion.FromToRotation(Vector3.up, end - start));
            handrail.transform.localScale = new Vector3(.046f, Vector3.Distance(start, end) * .5f + .01f, .046f);
            handrail.GetComponent<MeshRenderer>().sharedMaterial = rail.sharedMaterial;
            UnityEngine.Object.DestroyImmediate(handrail.GetComponent<Collider>());
        }
    }
}
