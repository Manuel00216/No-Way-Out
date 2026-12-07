using UnityEngine;

namespace HollowHalls.Editor
{
    public static partial class BuildFoundation
    {
        // Left-hand vehicle descent aligned to the ramp position in Foundation.
        static readonly Rect ParkingRamp = Rect.MinMaxRect(.305f, 18.4f, 4.055f, 25.45f);
        const float ParkingLeftWallThickness = .24f;
        const float ParkingFloorY = -2.85f;
        const float VisibleParkingEnd = 30.5f;

        static void BuildForecourtSurface(Transform facade, Material concrete, Rect cutout)
        {
            SurfaceAroundOpening("PavedForecourt", facade, concrete,
                Rect.MinMaxRect(-12f, -12f, 40f, 30f), cutout, -.045f, .08f);
        }

        static void SurfaceAroundOpening(string name, Transform parent, Material material,
            Rect outer, Rect opening, float centerY, float thickness)
        {
            var pieces = new[]
            {
                Rect.MinMaxRect(outer.xMin, outer.yMin, opening.xMin, outer.yMax),
                Rect.MinMaxRect(opening.xMax, outer.yMin, outer.xMax, outer.yMax),
                Rect.MinMaxRect(opening.xMin, outer.yMin, opening.xMax, opening.yMin),
                Rect.MinMaxRect(opening.xMin, opening.yMax, opening.xMax, outer.yMax)
            };
            foreach (var piece in pieces)
            {
                Box(name, new Vector3(piece.center.x, centerY, piece.center.y),
                    new Vector3(piece.width, thickness, piece.height), material, parent);
            }
        }

        static void PaintStrip(string name, Vector3 start, Vector3 end, float width,
            Material material, Transform parent)
        {
            var strip = Box(name, (start + end) * .5f, new Vector3(width, .016f, Vector3.Distance(start, end)),
                material, parent, false);
            strip.transform.rotation = Quaternion.LookRotation(end - start);
        }

        static void BuildCourtyardParking(Transform facade, Transform courtyardBase)
        {
            var concrete = courtyardBase.GetComponent<Renderer>().sharedMaterial;
            var parking = new GameObject("Courtyard_UndergroundParking").transform;
            parking.SetParent(facade, false);
            var baseSize = courtyardBase.lossyScale;
            var baseCenter = courtyardBase.position;
            SurfaceAroundOpening("CourtyardExteriorSubstrate", parking, concrete,
                Rect.MinMaxRect(baseCenter.x - baseSize.x / 2f, baseCenter.z - baseSize.z / 2f,
                    baseCenter.x + baseSize.x / 2f, baseCenter.z + baseSize.z / 2f),
                ParkingRamp, baseCenter.y, baseSize.y);

            float left = ParkingRamp.xMin;
            float right = ParkingRamp.xMax;
            float mouth = ParkingRamp.yMax;
            float startZ = ParkingRamp.yMin;
            float centerX = ParkingRamp.center.x;
            var start = new Vector3(centerX, -.01f, startZ);
            var end = new Vector3(centerX, ParkingFloorY, mouth);
            var axis = (end - start).normalized;
            var up = Vector3.Cross(axis, Vector3.right);
            var slope = Box("ConcreteParkingRamp", (start + end) * .5f - up * .11f,
                new Vector3(ParkingRamp.width, .22f, Vector3.Distance(start, end)), concrete, parking);
            slope.transform.rotation = Quaternion.LookRotation(axis, up);

            foreach (float x in new[] {left + .24f, right - .24f})
            {
                var lateral = Vector3.right * (x - centerX);
                PaintStrip("YellowRampEdge", start + lateral + up * .018f,
                    end + lateral + up * .018f, .08f, yellow, parking);
            }

            float dividerX = right + .15f;
            Box("BlueRampRetainingWall", new Vector3(dividerX, -1.44f, ParkingRamp.center.y),
                new Vector3(.30f, 2.90f, ParkingRamp.height), blue, parking);
            // Follow the curved cap visible at the street end of the divider.
            const int capSegments = 10;
            float DividerHeight(float t) => .94f * Mathf.SmoothStep(0f, 1f, Mathf.Min(t * 4f, 1f));
            for (int i = 0; i < capSegments; i++)
            {
                float a = i / (float)capSegments;
                float b = (i + 1) / (float)capSegments;
                var capStart = new Vector3(dividerX, DividerHeight(a), Mathf.Lerp(startZ, mouth, a));
                var capEnd = new Vector3(dividerX, DividerHeight(b), Mathf.Lerp(startZ, mouth, b));
                var span = capEnd - capStart;
                var cap = Box("WhiteRampDividerCap", (capStart + capEnd) * .5f,
                    new Vector3(.34f, .12f, span.magnitude + .02f), plaster, parking, false);
                cap.transform.rotation = Quaternion.LookRotation(span);
                if (i == 0) continue;
                float height = Mathf.Max(.04f, (capStart.y + capEnd.y) / 2f);
                Box("BlueRampDividerAboveGrade", new Vector3(dividerX, height / 2f, (capStart.z + capEnd.z) / 2f),
                    new Vector3(.3f, height, capEnd.z - capStart.z), blue, parking);
                var stripe = Box("YellowDividerTrim", (capStart + capEnd) * .5f + new Vector3(0f, -.09f, 0f),
                    new Vector3(.31f, .045f, span.magnitude), yellow, parking, false);
                stripe.transform.rotation = cap.transform.rotation;
            }

            float run = VisibleParkingEnd - mouth;
            float coveredCenter = (mouth + VisibleParkingEnd) / 2f;
            Box("CoveredParkingConcrete", new Vector3(centerX, ParkingFloorY - .12f, coveredCenter),
                new Vector3(ParkingRamp.width, .24f, run), concrete, parking);
            Box("ParkingEntryBlueLintel", new Vector3(centerX, -.14f, mouth + .10f),
                new Vector3(ParkingRamp.width + .35f, .32f, .26f), blue, parking);
            Box("ParkingLeftWall", new Vector3(left - ParkingLeftWallThickness / 2f, -.43f, (startZ + VisibleParkingEnd) / 2f),
                new Vector3(ParkingLeftWallThickness, 4.84f, VisibleParkingEnd - startZ), blue, parking);
            BuildParkingWallPattern(parking, left + .008f, startZ, mouth);
            Box("CoveredParkingRightWall", new Vector3(right + .12f, -1.43f, coveredCenter),
                new Vector3(.24f, 2.85f, run), plaster, parking);
            Box("LimitOfVisibleParking", new Vector3(centerX, -1.45f, VisibleParkingEnd),
                new Vector3(ParkingRamp.width, 2.8f, .2f), dark, parking);

            const float hazardStart = 22.0f;
            const float hazardEnd = 25.33f;
            float RampHeight(float z) => Mathf.Lerp(start.y, end.y, (z - startZ) / ParkingRamp.height);
            var hazardBed = Box("DarkHazardPanel", new Vector3(left + .009f, RampHeight((hazardStart + hazardEnd) / 2f) + .45f,
                (hazardStart + hazardEnd) / 2f), new Vector3(.023f, .94f, hazardEnd - hazardStart), dark, parking, false);
            hazardBed.transform.rotation = Quaternion.LookRotation(axis, up);
            for (float z = hazardStart; z < hazardEnd - .19f; z += .22f)
            {
                var bar = Box("RampHazardStripe", new Vector3(left + .025f, RampHeight(z) + .45f, z),
                    new Vector3(.020f, .87f, .11f), yellow, parking, false);
                bar.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);
            }
            Sign("NO PARKING", new Vector3(left + .022f, RampHeight(24.2f) + 1.18f, 24.2f),
                -90f, 1.25f, .30f, parent: parking);

            Box("ThresholdDrain", new Vector3(centerX, ParkingFloorY + .007f, mouth + .14f),
                new Vector3(ParkingRamp.width, .018f, .23f), dark, parking, false);
            for (float x = left + .10f; x < right; x += .11f)
                Box("ThresholdDrainSlot", new Vector3(x, ParkingFloorY + .018f, mouth + .14f),
                    new Vector3(.021f, .01f, .21f), metal, parking, false);

            // Gate leaves are folded open alongside the opening in the video.
            foreach (float x in new[] {left + .08f, right - .08f})
            {
                for (int i = 0; i < 8; i++)
                    Box("OpenGarageGateBar", new Vector3(x, ParkingFloorY + 1.11f, mouth + .05f + i * .14f),
                        new Vector3(.055f, 2.2f, .035f), metal, parking, false);
                foreach (float y in new[] {.08f, 2.16f})
                    Box("OpenGarageGateFrame", new Vector3(x, ParkingFloorY + y, mouth + .54f),
                        new Vector3(.06f, .075f, 1.12f), metal, parking, false);
            }

            for (int i = 0; i < 2; i++)
            {
                float x = left + 1.0f + i * .95f;
                float z = mouth + 2.55f + i * .64f;
                foreach (float dz in new[] {-.53f, .53f})
                {
                    var wheel = Cylinder("ParkedMotorcycleWheel", new Vector3(x, ParkingFloorY + .27f, z + dz),
                        .54f, .10f, dark, parking, false);
                    wheel.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                }
                Box("ParkedMotorcycleBody", new Vector3(x, ParkingFloorY + .57f, z),
                    new Vector3(.36f, .34f, 1.26f), dark, parking, false);
                Box("ParkedMotorcycleHeadlamp", new Vector3(x, ParkingFloorY + .82f, z - .48f),
                    new Vector3(.28f, .14f, .11f), metal, parking, false);
                Box("ParkedMotorcycleHandlebar", new Vector3(x, ParkingFloorY + .96f, z - .42f),
                    new Vector3(.62f, .035f, .07f), metal, parking, false);
            }
            BuildPedestrianApproach(parking);
            UndergroundParkingReconstruction.ApplyTo(parking, facade);
        }

        static void BuildPedestrianApproach(Transform parking)
        {
            // The light-gray gate is parked open, parallel to the pedestrian approach.
            const float gateStart = 23.44f;
            const float gateLength = 1.33f;
            foreach (float x in new[] {10.60f, 13.03f})
            {
                for (int i = 0; i <= 9; i++)
                    Box("PedestrianGateVertical", new Vector3(x, .92f, gateStart + i * gateLength / 9f),
                        new Vector3(.05f, 1.84f, .045f), metal, parking, false);
                foreach (float y in new[] {.065f, .92f, 1.81f})
                    Box("PedestrianGateHorizontal", new Vector3(x, y, gateStart + gateLength * .5f),
                        new Vector3(.065f, .06f, gateLength), metal, parking, false);
            }

            // Freestanding block letters sit on the outdoor paving beside the door.
            const float lettersZ = 24.55f;
            const float pavingY = -.005f;
            var letters = new GameObject("STI_EntranceLetters").transform;
            letters.SetParent(parking, false);
            letters.position = new Vector3(8.78f, pavingY, lettersZ);
            Box("LetterPlinth", new Vector3(8.78f, pavingY + .045f, lettersZ),
                new Vector3(2.69f, .09f, .24f), plaster, letters);
            void LetterBar(string name, float x, float y, float width, float height)
                => Box(name, new Vector3(x, pavingY + y, lettersZ), new Vector3(width, height, .16f), yellow, letters, false);
            foreach (float y in new[] {.19f, .61f, 1.02f}) LetterBar("YellowSTI_S", 7.93f, y, .74f, .19f);
            LetterBar("YellowSTI_S", 7.66f, .81f, .19f, .42f);
            LetterBar("YellowSTI_S", 8.20f, .41f, .19f, .42f);
            LetterBar("YellowSTI_T", 8.81f, 1.02f, .74f, .19f);
            LetterBar("YellowSTI_T", 8.81f, .57f, .19f, .96f);
            LetterBar("YellowSTI_I", 9.63f, 1.02f, .61f, .19f);
            LetterBar("YellowSTI_I", 9.63f, .19f, .61f, .19f);
            LetterBar("YellowSTI_I", 9.63f, .57f, .19f, .96f);
        }

        static void BuildParkingWallPattern(Transform parking, float wallX, float start, float end)
        {
            // White triangular panels alternate with the blue loading-side wall.
            const int bays = 4;
            var vertices = new Vector3[bays * 6];
            var triangles = new int[vertices.Length];
            for (int i = 0; i < bays; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)bays) + .035f;
                float b = Mathf.Lerp(start, end, (i + 1) / (float)bays) - .035f;
                float mid = (a + b) * .5f;
                int j = i * 6;
                vertices[j] = new Vector3(wallX, 1.82f, a);
                vertices[j + 1] = new Vector3(wallX, 1.82f, b);
                vertices[j + 2] = new Vector3(wallX, .91f, mid);
                vertices[j + 3] = new Vector3(wallX, .13f, a);
                vertices[j + 4] = new Vector3(wallX, .90f, mid);
                vertices[j + 5] = new Vector3(wallX, .13f, b);
            }
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "ParkingBoundaryWallPattern", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var pattern = new GameObject("BlueAndWhiteParkingBoundary", typeof(MeshFilter), typeof(MeshRenderer));
            pattern.transform.SetParent(parking, false);
            pattern.GetComponent<MeshFilter>().sharedMesh = SaveAsset(mesh, Root + "/Meshes/ParkingBoundaryWallPattern.asset");
            pattern.GetComponent<MeshRenderer>().sharedMaterial = plaster;
        }
    }
}
