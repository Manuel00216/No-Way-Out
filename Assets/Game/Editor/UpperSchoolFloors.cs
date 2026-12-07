using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowHalls.Editor
{
    public static partial class BuildFoundation
    {
        const float SecondFloorY = 3.78f;
        const float ThirdFloorY = 7.28f;
        const float RearFacadeZ = 25.8f;
        const int GroundStairSteps = 22;
        const float GroundStairInnerRadius = 1.38f;
        const float GroundStairOuterRadius = 3.28f;
        const float GroundStairLandingGlazingEnd = 13.37f;
        const float SecondFloorSouthGuardEnd = 15.91f;
        static readonly Vector2 RegistrarCurve = new Vector2(12.96f, 17.28f);

        static void UpperPanel(string name, Vector3 a, Vector3 b, float bottom, float top,
            float thickness, Material material, Transform parent, bool collision = true)
        {
            var along = b - a;
            var midpoint = (a + b) * .5f + Vector3.up * ((bottom + top) * .5f);
            var panel = Box(name, midpoint, new Vector3(along.magnitude, top - bottom, thickness),
                material, parent, collision);
            panel.transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up));
        }

        static void UpperDeck(string name, Rect footprint, float surfaceY, Material material, Transform parent)
        {
            const float thickness = .16f;
            Box(name, new Vector3(footprint.center.x, surfaceY - thickness / 2f, footprint.center.y),
                new Vector3(footprint.width, thickness, footprint.height), material, parent);
        }

        static void GlazedUpperBay(string name, Vector3 a, Vector3 b, float floorY,
            float topY, float sill, float lintel, Transform parent)
        {
            UpperPanel(name + "BlueBase", a, b, floorY, floorY + .49f, .20f, blue, parent);
            if (sill > .49f)
                UpperPanel(name + "Sill", a, b, floorY + .49f, floorY + sill, .20f, plaster, parent);
            UpperPanel(name + "Glazing", a, b, floorY + sill, lintel, .06f, glass, parent);
            UpperPanel(name + "Header", a, b, lintel, topY, .20f, plaster, parent);
            UpperPanel(name + "SillFrame", a, b, floorY + sill - .02f, floorY + sill + .02f, .10f, metal, parent, false);
            foreach (var post in new[] { a, (a + b) * .5f, b })
                Box(name + "Mullion", post + Vector3.up * ((floorY + sill + lintel) * .5f),
                    new Vector3(.07f, lintel - floorY - sill, .07f), metal, parent, false);
        }

        static void BuildUpperFloors(Transform facade)
        {
            var upper = new GameObject("UpperFloors_OpenLayout").transform;
            upper.SetParent(facade, false);
            BuildOpenLevel("SecondFloor", SecondFloorY, ThirdFloorY, upper, false);
            BuildOpenLevel("ThirdFloor", ThirdFloorY, 10.5f, upper, true);
            BuildCurvedUpperStair(upper);
            BuildRegistrarGroundFlight(upper);
            BuildRegistrarConcreteWall(upper);
            BuildThirdFloorCourt(upper);
        }

        static void BuildOpenLevel(string name, float floor, float ceiling, Transform upper, bool isThirdFloor)
        {
            var level = new GameObject(name).transform;
            level.SetParent(upper, false);
            Vector3 At(float x, float z) => new Vector3(x, 0, z);

            UpperDeck("StreetGallery", Rect.MinMaxRect(12.10f, -.20f, 30.55f, 4.8f), floor, tile, level);
            UpperDeck("LongSideGallery", Rect.MinMaxRect(30.55f, -.20f, 39.95f, RearFacadeZ), floor, tile, level);
            UpperDeck("RegistrarLanding", Rect.MinMaxRect(RegistrarCurve.x, 12.8f, 30.55f, RearFacadeZ), floor, tile, level);
            float rearStart = isThirdFloor ? 22f : -.15f;
            UpperDeck("RearOpenGallery", Rect.MinMaxRect(rearStart, RearFacadeZ, 39.95f, 48.6f), floor, tile, level);
            if (!isThirdFloor)
                UpperPanel("RearGalleryWestWall", At(-.15f, RearFacadeZ), At(-.15f, 48.6f), floor, ceiling, .24f, plaster, level);

            UpperPanel("StreetGalleryWestReturn", At(12.1f, -.2f), At(12.1f, 4.8f), floor, ceiling, .22f, plaster, level);
            UpperPanel("StreetGalleryBack", At(12.1f, 4.8f), At(30.55f, 4.8f), floor, ceiling, .22f, plaster, level);
            UpperPanel("FarSideExteriorWall", At(39.95f, -.2f), At(39.95f, 48.6f), floor, ceiling, .24f, plaster, level);
            UpperPanel("RearExteriorWall", At(rearStart, 48.6f), At(39.95f, 48.6f), floor, ceiling, .24f, plaster, level);

            // The recording shows grouped glazing behind the canopy and a
            // tall upper window bay separated from the balcony by blank wall.
            if (isThirdFloor)
            {
                UpperPanel("StreetThirdLeftPier", At(12.1f, -.2f), At(13.35f, -.2f), floor, ceiling, .22f, plaster, level);
                GlazedUpperBay("StreetThirdTallWindow", At(13.35f, -.2f), At(18.1f, -.2f),
                    floor, ceiling, .72f, ceiling - .32f, level);
                UpperPanel("StreetThirdPaleWall", At(18.1f, -.2f), At(26.3f, -.2f), floor, ceiling, .22f, plaster, level);
                GlazedUpperBay("StreetRecessedUpperBalcony", At(26.3f, .38f), At(30.55f, .38f),
                    floor, ceiling, .56f, ceiling - .45f, level);
                FacadeRail("StreetThirdBalconyRail", 26.3f, 30.55f, floor, -.10f, level);
            }
            else
            {
                UpperPanel("StreetSecondLeftPier", At(12.1f, -.2f), At(13.0f, -.2f), floor, ceiling, .22f, plaster, level);
                GlazedUpperBay("CanopyBackGlazing", At(13.0f, -.2f), At(22.6f, -.2f),
                    floor, ceiling, .66f, ceiling - .38f, level);
                UpperPanel("StreetSecondPier", At(22.6f, -.2f), At(25.85f, -.2f), floor, ceiling, .22f, plaster, level);
                GlazedUpperBay("StreetSecondBalconyGlazing", At(25.85f, -.2f), At(30.55f, -.2f),
                    floor, ceiling, .62f, ceiling - .50f, level);
            }
            UpperPanel("FrontBlueFascia", At(12.1f, -.32f), At(39.95f, -.32f), floor, floor + .46f, .15f, blue, level, false);
            if (!isThirdFloor)
            {
                UpperPanel("FrontYellowTrim", At(12.1f, -.40f), At(31.9f, -.40f),
                    floor + .46f, floor + .60f, .13f, yellow, level, false);
                UpperDeck("StreetBalcony", Rect.MinMaxRect(14f, -1.26f, 28.4f, -.2f), floor, metal, level);
                FacadeRail("StreetBalconyRail", 14f, 28.4f, floor, -1.21f, level);
            }
            // A solid return lies behind the street-facing rounded bay.
            UpperPanel("StreetWingReturn", At(30.55f, -.2f), At(39.95f, -.2f), floor, ceiling, .22f, plaster, level);

            for (int bay = 0; bay < 8; bay++)
            {
                float fromZ = Mathf.Lerp(-.2f, RearFacadeZ, bay / 8f);
                float toZ = Mathf.Lerp(-.2f, RearFacadeZ, (bay + 1) / 8f);
                if (fromZ < 12.8f)
                {
                    float wallEnd = Mathf.Min(toZ, 12.8f);
                    GlazedUpperBay("SideGalleryGlazing", At(30.55f, fromZ), At(30.55f, wallEnd),
                        floor, ceiling, isThirdFloor ? 1.20f : .68f, ceiling - .36f, level);
                }
            }
            UpperPanel("OpenLandingFrontReturn", At(RegistrarCurve.x, 12.8f), At(30.55f, 12.8f),
                floor, ceiling, .22f, plaster, level);
            GlazedUpperBay("LandingWestGlazingSouth", At(RegistrarCurve.x, 12.8f),
                At(RegistrarCurve.x, isThirdFloor ? 14.05f : GroundStairLandingGlazingEnd),
                floor, ceiling, .60f, ceiling - .36f, level);
            GlazedUpperBay("LandingWestGlazingNorth", At(RegistrarCurve.x, 20.51f), At(RegistrarCurve.x, RearFacadeZ),
                floor, ceiling, .60f, ceiling - .36f, level);
            if (!isThirdFloor)
            {
                GlazedUpperBay("RearCourtyardPictureWindow", At(-.15f, RearFacadeZ), At(12.96f, RearFacadeZ),
                    floor, ceiling, .62f, ceiling - .35f, level);
            }
            else
            {
                UpperDeck("LongGalleryRoof", Rect.MinMaxRect(30.55f, -.2f, 39.95f, 48.6f), ceiling, metal, level);
                UpperDeck("RearGalleryRoof", Rect.MinMaxRect(22f, RearFacadeZ, 30.55f, 48.6f), ceiling, metal, level);
                UpperDeck("LandingRoof", Rect.MinMaxRect(RegistrarCurve.x, 12.8f, 30.55f, RearFacadeZ), ceiling, metal, level);
                UpperDeck("CurvedBayRoof", Rect.MinMaxRect(9.5f, 14.05f, RegistrarCurve.x, 20.51f), ceiling, metal, level);
            }
        }

        static Vector3 StairPoint(float angle, float radius, float y)
            => new Vector3(RegistrarCurve.x - Mathf.Cos(angle) * radius, y,
                RegistrarCurve.y - Mathf.Sin(angle) * radius * 1.15f);

        static void BuildCurvedUpperStair(Transform upper)
        {
            var stair = new GameObject("CurvedStair_SecondToThird").transform;
            stair.SetParent(upper, false);
            BuildCurvedStairFlight(stair, SecondFloorY, ThirdFloorY, -90f, 90f, 21, "RegistrarCurvedStairTreads");

            const int glazingBays = 12;
            for (int i = 0; i < glazingBays; i++)
            {
                float start = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, i / (float)glazingBays);
                float end = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, (i + 1) / (float)glazingBays);
                var a = StairPoint(start, 3.55f, 0f);
                var b = StairPoint(end, 3.55f, 0f);
                GlazedUpperBay("CurvedStairGlazing", a, b, SecondFloorY, 10.5f, .49f, 10.13f, stair);
            }
            UpperLandingGuard(20.46f, 15.70f, ThirdFloorY, stair);
            UpperLandingGuard(18.85f, SecondFloorSouthGuardEnd, SecondFloorY, stair);
        }

        static Transform BuildRegistrarGroundFlight(Transform upper)
        {
            var stair = new GameObject("CurvedStair_GroundToSecond").transform;
            stair.SetParent(upper, false);
            BuildCurvedStairFlight(stair, 0f, SecondFloorY, -68f, 90f, GroundStairSteps,
                "RegistrarWideGroundStairTreads", GroundStairEdge, GroundStairInnerRadius, GroundStairOuterRadius,
                fittedGroundFlight: true);
            return stair;
        }

        static Vector3 GroundStairEdge(int station, float radius, float y)
        {
            const int blendSteps = 6;
            float Angle(int index) => Mathf.Lerp(-68f, 90f, index / (float)GroundStairSteps) * Mathf.Deg2Rad;
            if (station >= blendSteps) return StairPoint(Angle(station), radius, y);

            // Blend from the full hallway width to the curved flight.
            float joinAngle = Angle(blendSteps);
            var joinDirection = new Vector3(Mathf.Sin(joinAngle), 0f, -Mathf.Cos(joinAngle) * 1.15f).normalized;
            float t = station / (float)blendSteps;
            Vector3 BlendEdge(float bendRadius, float frontX)
            {
                var first = new Vector3(frontX, y, 20.86f);
                var firstControl = first + Vector3.back * .59f;
                var last = StairPoint(joinAngle, bendRadius, y);
                var lastControl = last - joinDirection * .55f;
                var a = Vector3.Lerp(first, firstControl, t);
                var b = Vector3.Lerp(firstControl, lastControl, t);
                var c = Vector3.Lerp(lastControl, last, t);
                return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
            }

            var inside = BlendEdge(GroundStairInnerRadius, 12.82f);
            // Keep the first two tread edges close to the straight registrar wall.
            float eastFit = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (station - 1f) / (blendSteps - 1f)));
            inside.x = Mathf.Lerp(inside.x, 12.82f, eastFit);
            var outside = BlendEdge(GroundStairOuterRadius, 10.82f);
            const float radiusAtConcrete = 3.34f;
            float sine = Mathf.Clamp((RegistrarCurve.y - outside.z) / (radiusAtConcrete * 1.15f), -1f, 1f);
            float concreteEdge = RegistrarCurve.x - radiusAtConcrete * Mathf.Sqrt(1f - sine * sine) + .04f;
            float returnEdge = 10.798f + Mathf.Clamp(21.29f - outside.z, 0f, .88f) * .21f;
            if (outside.z >= 20.37f)
                concreteEdge = returnEdge;
            outside.x = Mathf.Max(outside.x, concreteEdge);
            return Vector3.LerpUnclamped(inside, outside,
                (radius - GroundStairInnerRadius) / (GroundStairOuterRadius - GroundStairInnerRadius));
        }

        static void OpenRegistrarGroundStairApproach(Transform school, Transform groundFlight)
        {
            HideRegistrarStairPlaceholders(school);
            var walls = school.Find("GroundFloor_FromReference/SharedWalls");
            foreach (string name in new[] { "side-stair-end", "side-stair-endSkirting" })
            {
                var blocker = walls.Find(name).gameObject;
                if (!blocker.activeSelf) continue;
                Undo.RecordObject(blocker, "Open the registrar stair approach");
                blocker.SetActive(false);
            }
            if (groundFlight.Find("RegistrarGroundLanding") == null)
            {
                tile ??= AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/FloorTile.mat");
                UpperDeck("RegistrarGroundLanding", Rect.MinMaxRect(10.72f, 19.05f, 12.96f, 21.24f),
                    .003f, tile, groundFlight);
                Undo.RegisterCreatedObjectUndo(groundFlight.Find("RegistrarGroundLanding").gameObject,
                    "Extend the hallway floor to the curved stair");
            }
            BuildRegistrarHallwayReturn(groundFlight);
        }

        static void BuildRegistrarHallwayReturn(Transform groundFlight)
        {
            if (groundFlight.Find("RegistrarHallwayWallReturn") != null) return;
            plaster ??= AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/PaleBluePlaster.mat");
            blue ??= AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SchoolBlue.mat");
            var wall = new GameObject("RegistrarHallwayWallReturn").transform;
            wall.SetParent(groundFlight, false);
            // Bridge the straight hallway wall to the concrete jamb at the edge of the curved opening.
            var endOfHall = new Vector3(10.68f, 0f, 21.29f);
            var curvedJamb = StairPoint(-52.5f * Mathf.Deg2Rad, 3.445f, 0f);
            UpperPanel("Concrete return", endOfHall, curvedJamb, .33f, 3.60f, .19f, plaster, wall);
            UpperPanel("Blue base trim", endOfHall, curvedJamb, -.005f, .33f, .22f, blue, wall);
            Undo.RegisterCreatedObjectUndo(wall.gameObject, "Join the hallway wall to the curved stair");
        }

        static void HideRegistrarStairPlaceholders(Transform school)
        {
            var stairs = school.Find("GroundFloor_FromReference/StairLandmarks");
            if (stairs == null) return;
            foreach (Transform marker in stairs)
            {
                if (marker.name != "RegistrarCurvedStair" || !marker.gameObject.activeSelf) continue;
                Undo.RecordObject(marker.gameObject, "Replace registrar stair placeholder");
                marker.gameObject.SetActive(false);
            }
        }

        public static Transform AddRegistrarGroundFlightInOpenScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new System.InvalidOperationException("Open Foundation in Edit Mode first.");
            var school = GameObject.Find("SchoolEnvironment").transform;
            var upper = school.Find("Exterior_MainBuilding/UpperFloors_OpenLayout");
            var existing = upper.Find("CurvedStair_GroundToSecond");
            if (existing != null)
            {
                OpenRegistrarGroundStairApproach(school, existing);
                return existing;
            }

            metal = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Aluminum.mat");
            var stair = BuildRegistrarGroundFlight(upper);
            Undo.RegisterCreatedObjectUndo(stair.gameObject, "Add curved stair to ground floor");
            OpenRegistrarGroundStairApproach(school, stair);
            var existingFlight = upper.Find("CurvedStair_SecondToThird");
            foreach (Transform part in existingFlight)
            {
                if (!part.name.StartsWith("LandingGuard", System.StringComparison.Ordinal) || part.position.y > 5f) continue;
                Undo.RecordObject(part, "Open the second-floor stair landing");
                var position = part.position;
                var size = part.localScale;
                position.z = (18.85f + SecondFloorSouthGuardEnd) / 2f;
                size.x = 18.85f - SecondFloorSouthGuardEnd;
                part.position = position;
                part.localScale = size;
            }
            return stair;
        }

        public static Transform AlignRegistrarGroundFlightInOpenScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new System.InvalidOperationException("Open Foundation in Edit Mode first.");
            var school = GameObject.Find("SchoolEnvironment").transform;
            var upper = school.Find("Exterior_MainBuilding/UpperFloors_OpenLayout");
            var oldFlight = upper.Find("CurvedStair_GroundToSecond");
            if (oldFlight == null)
                throw new System.InvalidOperationException("The lower registrar stair is missing.");

            metal = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Aluminum.mat");
            var newFlight = BuildRegistrarGroundFlight(upper);
            Undo.RegisterCreatedObjectUndo(newFlight.gameObject, "Align the ground-floor curved stair");
            OpenRegistrarGroundStairApproach(school, newFlight);
            ClearGroundStairLanding(upper.Find("SecondFloor"));
            foreach (Transform part in upper.Find("CurvedStair_SecondToThird"))
            {
                if (!part.name.StartsWith("LandingGuard", System.StringComparison.Ordinal) || part.position.y > 5f) continue;
                Undo.RecordObject(part, "Fit the landing rail to the widened stairs");
                var position = part.position;
                var size = part.localScale;
                position.z = (18.85f + SecondFloorSouthGuardEnd) / 2f;
                size.x = 18.85f - SecondFloorSouthGuardEnd;
                part.position = position;
                part.localScale = size;
            }
            Undo.DestroyObjectImmediate(oldFlight.gameObject);
            return newFlight;
        }

        static void ClearGroundStairLanding(Transform level)
        {
            const string name = "LandingWestGlazingSouth";
            var bay = new List<Transform>();
            float first = float.PositiveInfinity;
            float last = float.NegativeInfinity;
            foreach (Transform part in level)
            {
                if (!part.name.StartsWith(name, System.StringComparison.Ordinal)) continue;
                bay.Add(part);
                if (!part.name.EndsWith("Mullion", System.StringComparison.Ordinal)) continue;
                first = Mathf.Min(first, part.position.z);
                last = Mathf.Max(last, part.position.z);
            }
            if (last <= GroundStairLandingGlazingEnd || first >= GroundStairLandingGlazingEnd) return;
            float ratio = (GroundStairLandingGlazingEnd - first) / (last - first);
            foreach (var part in bay)
            {
                Undo.RecordObject(part, "Clear the full width of the second-floor stair landing");
                var position = part.position;
                position.z = first + (position.z - first) * ratio;
                part.position = position;
                if (part.name.EndsWith("Mullion", System.StringComparison.Ordinal)) continue;
                var size = part.localScale;
                size.x *= ratio;
                part.localScale = size;
            }
        }

        static void BuildCurvedStairFlight(Transform stair, float fromY, float toY, float startAngle,
            float endAngle, int numSteps, string meshName, System.Func<int, float, float, Vector3> edge = null,
            float inner = 1.5f, float outer = 3.2f, bool fittedGroundFlight = false)
        {
            float Angle(int index) => Mathf.Lerp(startAngle, endAngle, index / (float)numSteps) * Mathf.Deg2Rad;
            float Height(int index) => Mathf.Lerp(fromY, toY, index / (float)numSteps);
            Vector3 At(int index, float radius, float y) => edge == null
                ? StairPoint(Angle(index), radius, y)
                : edge(index, radius, y);
            float[] railEdges = fittedGroundFlight ? new[] { inner + .065f, outer - .065f } : new[] { inner, outer };
            if (fittedGroundFlight)
                foreach (float radius in railEdges)
                    Box("GroundStairNewel", At(0, radius, fromY + .51f), new Vector3(.06f, 1.02f, .06f), metal, stair, false);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            for (int step = 0; step < numSteps; step++)
            {
                float top = Height(step + 1);
                float bottom = fittedGroundFlight ? Height(step) - .035f : top - .075f;
                Vector3 a = At(step, inner, top);
                Vector3 b = At(step, outer, top);
                Vector3 c = At(step + 1, outer, top);
                Vector3 d = At(step + 1, inner, top);
                var down = Vector3.down * (top - bottom);
                Quad(a, d, c, b);
                Quad(a + down, b + down, c + down, d + down);
                Quad(a + down, a, b, b + down);
                Quad(b + down, b, c, c + down);
                Quad(c + down, c, d, d + down);
                Quad(d + down, d, a, a + down);
                foreach (float radius in railEdges)
                {
                    Vector3 edgeStart = At(step, radius, Height(step));
                    Vector3 edgeEnd = At(step + 1, radius, top);
                    if (fittedGroundFlight)
                        UpperRailBar("GroundStairStringer", edgeStart - Vector3.up * .045f,
                            edgeEnd - Vector3.up * .045f, .09f, stair);
                    foreach (float y in new[] { .42f, .72f, 1.02f })
                        UpperRailBar("CurvedStairRail", edgeStart + Vector3.up * y, edgeEnd + Vector3.up * y, .045f, stair);
                    if (step % 2 == 0 || step == numSteps - 1)
                        Box("StairRailPost", At(step + 1, radius, top + .52f),
                            new Vector3(.05f, 1.05f, .05f), metal, stair, false);
                    var barrier = new GameObject("StairEdgeCollider").transform;
                    barrier.SetParent(stair, false);
                    barrier.position = (edgeStart + edgeEnd) * .5f + Vector3.up * .52f;
                    barrier.rotation = Quaternion.LookRotation(edgeEnd - edgeStart);
                    barrier.gameObject.AddComponent<BoxCollider>().size =
                        new Vector3(.045f, 1.05f, Vector3.Distance(edgeStart, edgeEnd) + .04f);
                }
            }
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = SaveAsset(mesh, Root + "/Meshes/" + meshName + ".asset");
            var treadObject = new GameObject("OpenFanTreads", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            treadObject.transform.SetParent(stair, false);
            treadObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            treadObject.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/WornDeskWood.mat") ?? metal;
            treadObject.GetComponent<MeshCollider>().sharedMesh = mesh;

        }

        static void UpperLandingGuard(float startZ, float endZ, float floor, Transform parent)
        {
            var a = new Vector3(RegistrarCurve.x, 0f, startZ);
            var b = new Vector3(RegistrarCurve.x, 0f, endZ);
            UpperPanel("LandingGuardGlass", a, b, floor + .08f, floor + 1.02f, .055f, glass, parent);
            UpperPanel("LandingGuardTop", a, b, floor + .98f, floor + 1.04f, .065f, metal, parent, false);
        }

        static void UpperRailBar(string name, Vector3 start, Vector3 end, float width, Transform parent)
        {
            var bar = Box(name, (start + end) * .5f, new Vector3(width, width, Vector3.Distance(start, end) + .015f),
                metal, parent, false);
            bar.transform.rotation = Quaternion.LookRotation(end - start);
        }

        static void BuildThirdFloorCourt(Transform upper)
        {
            var court = new GameObject("ThirdFloor_OpenSportsCourt").transform;
            court.SetParent(upper, false);
            const float left = -.15f;
            const float right = 22f;
            const float back = 48.6f;
            const float roof = 12.60f;
            Vector3 At(float x, float z) => new Vector3(x, 0f, z);
            var floor = Mat("UpperCourtBlue", new Color(.18f, .41f, .54f), .42f);
            UpperDeck("BlueCourtDeck", Rect.MinMaxRect(left, RearFacadeZ, right, back), ThirdFloorY, floor, court);
            var playingSurface = Mat("UpperCourtPlayingSurface", new Color(.24f, .29f, .32f), .45f);
            Box("CourtCentralPlayingSurface", new Vector3(11f, ThirdFloorY + .002f, 37.2f),
                new Vector3(16f, .004f, 17.4f), playingSurface, court, false);
            UpperDeck("RaisedCourtMetalRoof", Rect.MinMaxRect(left - .20f, RearFacadeZ - .2f, right + .20f, back + .2f), roof, metal, court);

            Vector3 fa = At(left, RearFacadeZ), fb = At(right, RearFacadeZ);
            Vector3 ba = At(left, back), bb = At(right, back);
            foreach (var side in new[] { (fa, fb), (fa, ba), (ba, bb), (fb, bb) })
            {
                for (int index = 0; index < 5; index++)
                {
                    var a = Vector3.Lerp(side.Item1, side.Item2, index / 5f);
                    var b = Vector3.Lerp(side.Item1, side.Item2, (index + 1) / 5f);
                    bool galleryEntry = side.Item1 == fb && side.Item2 == bb && index == 0;
                    if (!galleryEntry)
                    {
                        UpperPanel("CourtWallBlueBase", a, b, ThirdFloorY, ThirdFloorY + .43f, .21f, blue, court);
                        bool windowBay = side.Item1 != fa && (index == 1 || index == 3);
                        if (windowBay)
                        {
                            var insetA = Vector3.Lerp(a, b, .33f);
                            var insetB = Vector3.Lerp(a, b, .67f);
                            UpperPanel("CourtPaleWindowLeft", a, insetA, ThirdFloorY + .43f, 9.42f, .21f, plaster, court);
                            UpperPanel("CourtPaleWindowRight", insetB, b, ThirdFloorY + .43f, 9.42f, .21f, plaster, court);
                            UpperPanel("CourtPaleWindowSill", insetA, insetB, ThirdFloorY + .43f, 8.19f, .21f, plaster, court);
                            UpperPanel("CourtPaleWindowHeader", insetA, insetB, 8.91f, 9.42f, .21f, plaster, court);
                            UpperPanel("CourtWindowGlazing", insetA, insetB, 8.19f, 8.91f, .05f, glass, court);
                        }
                        else
                        {
                            UpperPanel("CourtPalePerimeter", a, b, ThirdFloorY + .43f, 9.42f, .21f, plaster, court);
                        }
                    }
                    Box("CourtSteelPost", a + Vector3.up * ((ThirdFloorY + roof) * .5f),
                        new Vector3(.16f, roof - ThirdFloorY, .16f), dark, court);
                    UpperPanel("CourtScreen", a, b, 9.77f, roof - .12f, .055f, dark, court);
                    for (int strip = 1; strip < 5; strip++)
                    {
                        var p = Vector3.Lerp(a, b, strip / 5f);
                        Box("ScreenVertical", p + Vector3.up * 11.11f, new Vector3(.035f, 2.64f, .035f), metal, court, false);
                    }
                    UpperPanel("ScreenClerestory", a, b, 9.43f, 9.77f, .05f, glass, court);
                }
            }
            for (int frame = 0; frame < 6; frame++)
            {
                float z = Mathf.Lerp(RearFacadeZ, back, frame / 5f);
                UpperPanel("ExposedCourtRoofBeam", At(left, z), At(right, z), roof - .45f, roof - .14f, .16f, dark, court, false);
                if (frame == 1 || frame == 4)
                    foreach (float x in new[] {5.5f, 16.5f})
                        Box("CourtFluorescentFixture", new Vector3(x, roof - .52f, z),
                            new Vector3(1.15f, .08f, .17f), lamp, court, false);
            }
            const float lineY = ThirdFloorY + .012f;
            Vector3 Mark(float x, float z) => new Vector3(x, lineY, z);
            PaintStrip("CourtSideline", Mark(3f, 28.5f), Mark(3f, 45.9f), .055f, yellow, court);
            PaintStrip("CourtSideline", Mark(19f, 28.5f), Mark(19f, 45.9f), .055f, yellow, court);
            foreach (float z in new[] {28.5f, 37.2f, 45.9f})
                PaintStrip("CourtCrossLine", Mark(3f, z), Mark(19f, z), .055f, yellow, court);
            foreach (float z in new[] {31.3f, 37.2f, 43.0f})
            {
                Box("PerimeterBenchSeat", new Vector3(.65f, ThirdFloorY + .46f, z),
                    new Vector3(.43f, .075f, 2.3f), metal, court);
                foreach (float dz in new[] {-.86f, .86f})
                    Box("PerimeterBenchLeg", new Vector3(.65f, ThirdFloorY + .22f, z + dz),
                        new Vector3(.07f, .44f, .07f), dark, court);
            }
        }
    }
}
