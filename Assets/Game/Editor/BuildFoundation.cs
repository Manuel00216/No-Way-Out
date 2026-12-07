using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using TMPro;

namespace HollowHalls.Editor
{
    /// <summary>Creates an editable initial scene. Rebuilding replaces Foundation.unity.</summary>
    public static partial class BuildFoundation
    {
        const string Root = "Assets/Game";
        const string ScenePath = Root + "/Scenes/Foundation.unity";
        static Transform environment;
        static Material plaster, blue, yellow, tile, wood, dark, green, glass, metal, lamp, red, windowGlow;
        static TMP_FontAsset font;
        static Material worldText;

        [MenuItem("No Way Out/Build Phase 1 Foundation")]
        public static void BuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild foundation?", "This replaces the Foundation scene. Save or commit edits first.", "Rebuild", "Cancel")) Build();
        }

        [MenuItem("No Way Out/Update Exterior Building")]
        public static void UpdateExteriorInOpenScene()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before updating the exterior.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "Foundation")
                throw new System.InvalidOperationException("Open Foundation.unity before updating the exterior.");
            environment = GameObject.Find("SchoolEnvironment")?.transform;
            if (environment == null) throw new System.InvalidOperationException("SchoolEnvironment was not found in Foundation.unity.");

            plaster = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/PaleBluePlaster.mat");
            blue = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SchoolBlue.mat");
            yellow = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SchoolYellow.mat");
            glass = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/TintedGlazing.mat");
            metal = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Aluminum.mat");
            dark = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/DarkCeilingAndComputers.mat");
            tile = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/FloorTile.mat");
            lamp = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/FluorescentLens.mat");
            windowGlow = Mat("ExteriorWindowGlow", HorrorPalette.SchoolYellow, .2f, true);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            worldText = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/WorldText.mat");
            if (plaster == null || blue == null || yellow == null || glass == null || metal == null ||
                dark == null || tile == null || lamp == null || windowGlow == null || font == null || worldText == null)
                throw new System.InvalidOperationException("Exterior materials or lettering assets are missing.");

            var oldExterior = environment.Find("Exterior_MainBuilding");
            var provisionalExterior = environment.Find("Exterior_ProvisionalMassing");
            var replacement = CreateExteriorRoot();
            try
            {
                PopulateExterior(replacement);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(replacement.gameObject);
                throw;
            }
            if (oldExterior != null) UnityEngine.Object.DestroyImmediate(oldExterior.gameObject);
            if (provisionalExterior != null) UnityEngine.Object.DestroyImmediate(provisionalExterior.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Unity could not save the Foundation scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("[HollowHalls] Updated the Foundation exterior, upper levels and parking.");
        }

        public static string Build()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before building.");
            foreach (var dir in new[] {"Scenes", "Materials", "Textures", "Settings", "Prefabs"})
                System.IO.Directory.CreateDirectory(Root + "/" + dir);
            AssetDatabase.Refresh();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            environment = new GameObject("SchoolEnvironment").transform;
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) throw new System.InvalidOperationException("Import TMP Essential Resources first.");
            Materials();
            GroundFloorBuilder.Build(environment,
                new[] {plaster,blue,tile,wood,dark,green,glass,metal,lamp},font,worldText);
            Exterior();
            Atmosphere();
            PlayerAndHUD();
            PerformanceSetup.ApplyLow();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.productName = "NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED";
            PlayerSettings.companyName = "No Way Out Team";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Root + "/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[HollowHalls] Foundation scene built and saved.");
            return ScenePath;
        }

        static Material Mat(string name, Color color, float smoothness = .2f, bool emissive = false)
        {
            var path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (emissive) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 2.5f); }
            return material;
        }

        static T SaveAsset<T>(T generated, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(generated, path); return generated; }
            EditorUtility.CopySerialized(generated, existing);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static void Materials()
        {
            plaster = Mat("PaleBluePlaster", HorrorPalette.Plaster);
            blue = Mat("SchoolBlue", HorrorPalette.SchoolBlue);
            yellow = Mat("SchoolYellow", HorrorPalette.SchoolYellow);
            tile = Mat("FloorTile", HorrorPalette.Tile, .35f);
            wood = Mat("WornDeskWood", HorrorPalette.Wood);
            dark = Mat("DarkCeilingAndComputers", HorrorPalette.Shadow);
            green = Mat("GreenPlasticChair", HorrorPalette.GreenChair, .3f);
            glass = Mat("TintedGlazing", new Color(HorrorPalette.Glass.r,HorrorPalette.Glass.g,HorrorPalette.Glass.b,.3f), .75f);
            glass.SetFloat("_Surface",1); glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha); glass.SetFloat("_ZWrite",0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue = 3000;
            metal = Mat("Aluminum", HorrorPalette.Tile * .8f, .5f);
            lamp = Mat("FluorescentLens", HorrorPalette.Fluorescent, .2f, true);
            windowGlow = Mat("ExteriorWindowGlow", HorrorPalette.SchoolYellow, .2f, true);
            red = Mat("EmergencyRed", HorrorPalette.Emergency, .2f, true);
            worldText = new Material(font.material);
            worldText.SetFloat("_ZTestMode", (float)CompareFunction.LessEqual);
            worldText = SaveAsset(worldText,Root+"/Materials/WorldText.mat");
            var texture = new Texture2D(128,128, TextureFormat.RGB24,false);
            for (int y=0;y<128;y++) for (int x=0;x<128;x++)
            {
                float v = (x<2 || y<2) ? .45f : .95f + Mathf.PerlinNoise(x*.4f,y*.4f)*.06f;
                texture.SetPixel(x,y,new Color(v,v,v,1));
            }
            texture.Apply();
            var texPath = Root + "/Textures/TilePattern.png";
            System.IO.File.WriteAllBytes(texPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texPath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.wrapMode=TextureWrapMode.Repeat; importer.SaveAndReimport();
            tile.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        }

        static GameObject Box(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool collision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name; go.transform.SetParent(parent != null ? parent : environment);
            go.transform.position=position; go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static Transform CreateExteriorRoot()
        {
            var facade = new GameObject("Exterior_MainBuilding").transform;
            facade.SetParent(environment, false);
            return facade;
        }

        static void Exterior() => PopulateExterior(CreateExteriorRoot());

        static void PopulateExterior(Transform facade)
        {
            var courtyardBase = environment.Find("GroundFloor_FromReference/Courtyard");
            if (courtyardBase == null)
                throw new System.InvalidOperationException("The courtyard paving base is missing.");

            // Long ground-floor shutters, with the front doorway left open between them.
            Shutter("LeftRollerShutter", new Vector3(16.9f, 1.75f, -.43f), 3.55f, 3.2f, facade);
            Shutter("RightRollerShutter", new Vector3(26.1f, 1.75f, -.43f), 3.55f, 3.2f, facade);
            FrontWindow("LeftEntryGlazing", new Vector3(12.65f, 1.95f, -.39f), 2.7f, 2.65f, facade);
            FrontWindow("RightEntryGlazing", new Vector3(30.25f, 1.95f, -.39f), 2.1f, 2.65f, facade);

            // The wide yellow canopy, blue angled fascia, trust lettering, columns and brackets.
            Box("CanopyYellowRoof", new Vector3(21.55f, 5.12f, -1.65f), new Vector3(12.8f, .34f, 4.1f), yellow, facade, false);
            Box("CanopyYellowFrontFascia", new Vector3(21.55f, 4.82f, -3.62f), new Vector3(12.3f, .72f, .25f), yellow, facade, false);
            var canopyFace = Box("CanopyBlueAngledFace", new Vector3(21.55f, 4.12f, -3.55f), new Vector3(11.8f, .88f, .24f), blue, facade, false);
            canopyFace.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);
            Box("CanopyBlueSoffit", new Vector3(21.55f, 3.67f, -2.72f), new Vector3(11.8f, .14f, 2.25f), blue, facade, false);
            for (int i = 0; i < 2; i++)
            {
                float x = 15.6f + i * 11.9f;
                Box("CanopySupportColumn", new Vector3(x, 2.22f, -2.25f), new Vector3(.32f, 4.35f, .34f), plaster, facade, false);
                var brace = Box("CanopySteelBrace", new Vector3(x + (i == 0 ? 1.1f : -1.1f), 4.45f, -2.45f), new Vector3(2.2f, .12f, .12f), metal, facade, false);
                brace.transform.rotation = Quaternion.Euler(0f, 0f, i == 0 ? -25f : 25f);
            }
            // The lettering is embedded in the photographed canopy face.

            // Rounded glass corner tower with blue spandrels and gold floor bands.
            const float towerX = 30.5f;
            const float towerZ = .45f;
            const float towerDiameter = 7.15f;
            var lowerTowerGlass = Cylinder("RoundedCornerLowerGlazing", new Vector3(towerX, 2.1f, towerZ), towerDiameter, 3.4f, glass, facade, false);
            Cylinder("RoundedCornerBase", new Vector3(towerX, .55f, towerZ), towerDiameter + .16f, 1.1f, blue, facade, false);
            Cylinder("RoundedCornerMidBand", new Vector3(towerX, 4.0f, towerZ), towerDiameter + .28f, .26f, yellow, facade, false);
            var upperTowerGlass = Cylinder("RoundedCornerUpperGlazing", new Vector3(towerX, 6.85f, towerZ), towerDiameter, 3.5f, glass, facade, false);
            Cylinder("RoundedCornerUpperBlueBand", new Vector3(towerX, 8.95f, towerZ), towerDiameter + .24f, .3f, blue, facade, false);
            Cylinder("RoundedCornerUpperGoldBand", new Vector3(towerX, 9.18f, towerZ), towerDiameter + .34f, .13f, yellow, facade, false);
            var towerRoofLip = Cylinder("RoundedCornerRoofLip", new Vector3(towerX, 9.42f, towerZ), towerDiameter + .48f, .24f, metal, facade, false);
            BuildRoundedTowerBands(facade, lowerTowerGlass.transform, upperTowerGlass.transform, towerRoofLip.transform, blue);
            Box("RoundedTowerWarmWindow", new Vector3(towerX, 6.85f, -2.78f), new Vector3(1.15f, 1.15f, .035f), windowGlow, facade, false);
            for (int i = 0; i <= 8; i++)
            {
                float angle = Mathf.Lerp(-72f, 72f, i / 8f);
                float radians = angle * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Sin(radians), 0f, -Mathf.Cos(radians));
                float yaw = 180f - angle;
                foreach (var level in new[] { new Vector2(2.12f, 3.2f), new Vector2(6.82f, 3.25f) })
                {
                    var mullion = Box("RoundedTowerMullion", new Vector3(towerX, level.x, towerZ) + radial * (towerDiameter * .5f + .05f),
                        new Vector3(.065f, level.y, .08f), metal, facade, false);
                    mullion.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                }
            }

            // Roofline, logo board and the vertical enrollment sign from the reference facade.
            Box("FrontRoofCap", new Vector3(22f, 10.62f, 2.3f), new Vector3(20.6f, .28f, 5.3f), metal, facade, false);
            Box("STISignMast", new Vector3(34.6f, 10.7f, .35f), new Vector3(.12f, 2.45f, .12f), metal, facade, false);
            // The roof sign uses the panel from the street recording.
            BuildStreetFront(facade, ParkingRamp);
            BuildCourtyardFacade(facade);
            BuildUpperFloors(facade);
            BuildCourtyardParking(facade, courtyardBase);
            courtyardBase.gameObject.SetActive(false);
            OpenRegistrarGroundStairApproach(environment,
                facade.Find("UpperFloors_OpenLayout/CurvedStair_GroundToSecond"));
        }

        static void BuildCourtyardFacade(Transform facade)
        {
            // Courtyard side captured in STI_ENTRANCE_FROM_OUTSIDE.MOV:
            // a closed rear block and a glazed wing wrapping along the right.
            // Leave the pedestrian approach clear where it meets the existing side hall.
            foreach (var section in new[] {new Vector2(-.15f, 10.68f), new Vector2(12.96f, 30.55f)})
            {
                float width = section.y - section.x;
                float center = (section.x + section.y) * .5f;
                Box("CourtyardRearGroundFloor", new Vector3(center, 1.78f, 25.63f),
                    new Vector3(width, 3.56f, .34f), plaster, facade);
                float trimStart = Mathf.Max(section.x, ParkingRamp.xMin - ParkingLeftWallThickness);
                Box("CourtyardRearBlueBase", new Vector3((trimStart + section.y) / 2f, .30f, 25.47f),
                    new Vector3(section.y - trimStart, .60f, .16f), blue, facade, false);
            }
            Box("RearPedestrianDoorHeader", new Vector3(11.82f, 3.08f, 25.63f),
                new Vector3(2.28f, .96f, .34f), plaster, facade);
            Box("CourtyardRearBlueBand", new Vector3(15.2f, 3.67f, 25.47f), new Vector3(30.7f, .62f, .18f), blue, facade, false);
            Box("CourtyardRearYellowLine", new Vector3(15.2f, 4.02f, 25.47f), new Vector3(30.7f, .12f, .14f), yellow, facade, false);
            Box("CourtyardRearSecondFloorBand", new Vector3(6.40f, 7.10f, 25.69f), new Vector3(13.1f, .37f, .16f), blue, facade, false);
            Box("CourtyardRearSecondFloorYellowLine", new Vector3(6.40f, 7.32f, 25.68f), new Vector3(13.1f, .10f, .17f), yellow, facade, false);
            // The footage shows broad connected glass bays, not evenly repeated room windows.
            FrontWindow("CourtyardRearLeftGlazing", new Vector3(6.10f, 1.95f, 25.60f), 7.7f, 2.45f, facade);
            FrontWindow("CourtyardRearRightGlazing", new Vector3(19.45f, 1.95f, 25.60f), 9.6f, 2.45f, facade);
            foreach (float x in new[] {3.8f, 8.6f, 15.8f, 18.2f, 20.7f, 23.2f})
                Box("CourtyardRearGroundMullion", new Vector3(x, 1.95f, 25.43f), new Vector3(.065f, 2.45f, .06f), metal, facade, false);
            Box("CourtyardRearBlueColumn", new Vector3(.55f, 5.1f, 25.48f), new Vector3(1.4f, 7.6f, .42f), blue, facade, false);
            for (int i = 0; i < 4; i++)
                Box("CourtyardRearYellowFin", new Vector3(2.1f + i * .75f, 6.1f, 25.23f), new Vector3(.28f, 2.55f, .32f), yellow, facade, false);

            // Right-hand glazed wing, with projecting blue soffit, yellow edge and AC units.
            Box("CourtyardRightGroundFloorMass", new Vector3(35.25f, 1.75f, 12.9f), new Vector3(9.4f, 3.5f, 25.8f), plaster, facade, true);
            Box("CourtyardRightWingGroundPlinth", new Vector3(30.48f, .34f, 12.9f), new Vector3(.2f, .68f, 25.8f), blue, facade, false);
            Box("CourtyardRightWingBlueBand", new Vector3(30.54f, 3.52f, 12.9f), new Vector3(.2f, .62f, 25.8f), blue, facade, false);
            Box("CourtyardRightWingYellowLine", new Vector3(30.50f, 3.88f, 12.9f), new Vector3(.14f, .12f, 25.8f), yellow, facade, false);
            Box("CourtyardRightSecondFloorBlueBand", new Vector3(30.42f, 7.02f, 6.30f), new Vector3(.24f, .62f, 13f), blue, facade, false);
            Box("CourtyardRightSecondFloorYellowLine", new Vector3(30.40f, 7.38f, 6.30f), new Vector3(.24f, .12f, 13f), yellow, facade, false);
            Box("CourtyardRightWingBlueSoffit", new Vector3(30.06f, 3.38f, 12.9f), new Vector3(1.10f, .22f, 25.8f), blue, facade, false);
            for (int i = 0; i < 8; i++)
            {
                float z = 1.65f + i * 3.15f;
                Box("CourtyardRightGroundWindowFrame", new Vector3(30.48f, 1.86f, z), new Vector3(.10f, 2.55f, 2.76f), metal, facade, false);
                Box("CourtyardRightGroundGlazing", new Vector3(30.50f, 1.86f, z), new Vector3(.04f, 2.35f, 2.56f), glass, facade, false);
                Box("CourtyardRightGroundMullion", new Vector3(30.45f, 1.86f, z), new Vector3(.035f, 2.35f, .06f), metal, facade, false);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = 3f + i * 5.7f;
                Box("CourtyardAirConditioner", new Vector3(29.95f, 3.85f, z), new Vector3(.64f, .72f, .98f), metal, facade, false);
                Box("CourtyardAirConditionerGrille", new Vector3(29.58f, 3.85f, z), new Vector3(.035f, .54f, .68f), dark, facade, false);
                Box("CourtyardAirConditionerBracket", new Vector3(30.55f, 3.40f, z), new Vector3(.62f, .09f, 1.12f), metal, facade, false);
            }
        }

        static void FrontWindow(string name, Vector3 center, float width, float height, Transform parent)
        {
            float frame = .075f;
            var glassPosition = center + Vector3.back * .08f;
            var framePosition = center + Vector3.back * .14f;
            Box(name + "Glass", glassPosition, new Vector3(width, height, .04f), glass, parent, false);
            Box(name + "FrameLeft", framePosition + Vector3.left * (width * .5f + frame * .5f), new Vector3(frame, height + frame * 2f, .075f), metal, parent, false);
            Box(name + "FrameRight", framePosition + Vector3.right * (width * .5f + frame * .5f), new Vector3(frame, height + frame * 2f, .075f), metal, parent, false);
            Box(name + "FrameTop", framePosition + Vector3.up * (height * .5f + frame * .5f), new Vector3(width, frame, .075f), metal, parent, false);
            Box(name + "FrameBottom", framePosition + Vector3.down * (height * .5f + frame * .5f), new Vector3(width, frame, .075f), metal, parent, false);
            Box(name + "MullionV", framePosition + Vector3.back * .025f, new Vector3(.055f, height, .055f), metal, parent, false);
            Box(name + "MullionH", framePosition + Vector3.back * .025f, new Vector3(width, .055f, .055f), metal, parent, false);
        }

        static void Shutter(string name, Vector3 center, float width, float height, Transform parent)
        {
            Box(name + "Panel", center, new Vector3(width, height, .08f), metal, parent, false);
            int slats = 12;
            for (int i = 0; i <= slats; i++)
            {
                float y = center.y - height * .5f + height * i / slats;
                Box(name + "Slat", new Vector3(center.x, y, center.z - .055f), new Vector3(width - .08f, .025f, .035f), dark, parent, false);
            }
            Box(name + "Header", new Vector3(center.x, center.y + height * .5f + .12f, center.z - .06f), new Vector3(width + .2f, .22f, .16f), blue, parent, false);
        }

        static void FacadeRail(string name, float xMin, float xMax, float y, float z, Transform parent)
        {
            float width = xMax - xMin;
            float center = (xMin + xMax) * .5f;
            Box(name + "Top", new Vector3(center, y + .52f, z), new Vector3(width, .075f, .075f), metal, parent, false);
            Box(name + "Bottom", new Vector3(center, y + .12f, z), new Vector3(width, .06f, .06f), metal, parent, false);
            int posts = Mathf.CeilToInt(width / .72f);
            for (int i = 0; i <= posts; i++)
            {
                float x = Mathf.Lerp(xMin, xMax, i / (float)posts);
                Box(name + "Baluster", new Vector3(x, y + .32f, z), new Vector3(.045f, .42f, .045f), metal, parent, false);
            }
        }

        static GameObject Cylinder(string name, Vector3 position, float diameter, float height, Material material, Transform parent, bool collision)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.transform.localScale = new Vector3(diameter, height * .5f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Atmosphere()
        {
            var sky=new Material(Shader.Find("HollowHalls/OvercastSky"));
            sky.SetColor("_Horizon",HorrorPalette.Shadow*1.3f);sky.SetColor("_Zenith",HorrorPalette.Shadow*.4f);
            sky.SetColor("_CloudColor",HorrorPalette.Moonlight*.25f);
            RenderSettings.skybox=SaveAsset(sky,Root+"/Materials/OvercastSky.mat");
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=HorrorPalette.Moonlight*.4f;
            RenderSettings.ambientEquatorColor=HorrorPalette.Moonlight*.23f;
            RenderSettings.ambientGroundColor=HorrorPalette.Shadow*.6f;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=HorrorPalette.Shadow;RenderSettings.fogDensity=.014f;
            var moon=new GameObject("OvercastMoonlight").AddComponent<Light>();
            moon.type=LightType.Directional;moon.color=HorrorPalette.Moonlight;moon.intensity=.45f;
            moon.transform.rotation=Quaternion.Euler(32,-35,0);moon.shadows=LightShadows.Soft;
            RenderSettings.sun=moon;
            var volume=new GameObject("HorrorPostProcessing").AddComponent<Volume>();volume.isGlobal=true;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.22f);bloom.threshold.Override(1.1f);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.25f);
            var adjustments=profile.Add<ColorAdjustments>(true);adjustments.saturation.Override(-14);adjustments.contrast.Override(8);
            // Volume components are stored as subassets so overrides survive a fresh clone.
            var savedProfile=SaveAsset(profile,Root+"/Settings/HorrorVolume.asset");
            foreach(var component in savedProfile.components)
                if(!AssetDatabase.Contains(component)) AssetDatabase.AddObjectToAsset(component,savedProfile);
            volume.sharedProfile=savedProfile;
            var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(urp!=null){urp.supportsHDR=true;urp.shadowDistance=55;EditorUtility.SetDirty(urp);}
        }

        static void PlayerAndHUD()
        {
            var go=new GameObject("Player");go.transform.SetPositionAndRotation(new Vector3(15f,.05f,7f),Quaternion.Euler(0f,32f,0f));
            var cc=go.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.28f;cc.center=new Vector3(0,.9f,0);cc.stepOffset=.25f;cc.skinWidth=.03f;
            var target=new GameObject("ViewTarget").transform;target.SetParent(go.transform);target.localPosition=new Vector3(0,1.65f,0);
            var torch=new GameObject("Flashlight").AddComponent<Light>();torch.transform.SetParent(target);torch.transform.localPosition=Vector3.zero;
            torch.transform.localRotation=Quaternion.identity;torch.type=LightType.Spot;torch.color=HorrorPalette.Text;
            torch.intensity=4.2f;torch.range=18;torch.spotAngle=58;torch.innerSpotAngle=24;torch.shadows=LightShadows.Soft;
            var motor=go.AddComponent<FirstPersonMotor>();motor.Configure(target,torch);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";
            camera.transform.position=target.position;camera.fieldOfView=75;camera.nearClipPlane=.05f;camera.farClipPlane=180;
            camera.gameObject.AddComponent<AudioListener>();camera.gameObject.AddComponent<CinemachineBrain>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            camera.GetUniversalAdditionalCameraData().volumeLayerMask=1;
            var rig=new GameObject("FirstPersonCameraRig").AddComponent<CinemachineCamera>();rig.Follow=target;
            rig.Lens.FieldOfView=75;rig.Lens.NearClipPlane=.05f;rig.Lens.FarClipPlane=180;
            var follow=rig.gameObject.AddComponent<CinemachineFollow>();follow.FollowOffset=Vector3.zero;
            follow.TrackerSettings.PositionDamping=Vector3.zero;
            rig.gameObject.AddComponent<CinemachineRotateWithFollowTarget>().Damping=0;
            var canvasGO=new GameObject("ExplorationHUD",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
            var canvas=canvasGO.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasGO.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            UILabel(canvasGO.transform,"NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED",new Vector2(30,-26),new Vector2(760,35),18,new Vector2(0,1));
            UILabel(canvasGO.transform,"STI COLLEGE BALIUAG  /  GROUND FLOOR",new Vector2(30,-65),new Vector2(700,30),13,new Vector2(0,1));
            UILabel(canvasGO.transform,"WASD  Move     MOUSE  Look     SHIFT  Sprint     F  Flashlight     ESC  Pause",new Vector2(30,26),new Vector2(1000,30),14,Vector2.zero);
            var pause=new GameObject("PausePanel",typeof(RectTransform),typeof(UnityEngine.UI.Image));pause.transform.SetParent(canvasGO.transform,false);
            var rect=pause.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            var color=HorrorPalette.Shadow;color.a=.94f;pause.GetComponent<UnityEngine.UI.Image>().color=color;
            UILabel(pause.transform,"PAUSED",new Vector2(-180,40),new Vector2(360,70),42,new Vector2(.5f,.5f));
            UILabel(pause.transform,"Press ENTER or ESC to resume",new Vector2(-180,-40),new Vector2(500,40),18,new Vector2(.5f,.5f));
            pause.SetActive(false);canvasGO.AddComponent<ExplorationHUD>().Configure(motor,pause);
        }
        static void UILabel(Transform parent,string text,Vector2 pos,Vector2 size,int fontSize,Vector2 anchor)
        {
            var label=new GameObject(text,typeof(RectTransform)).AddComponent<TextMeshProUGUI>();label.transform.SetParent(parent,false);
            label.font=font;label.text=text;label.fontSize=fontSize;label.color=HorrorPalette.Text;label.raycastTarget=false;
            var rt=label.rectTransform;rt.anchorMin=rt.anchorMax=anchor;rt.pivot=anchor;rt.anchoredPosition=pos;rt.sizeDelta=size;
        }
        static void Sign(string text,Vector3 position,float yaw,float width,float height,Color? textColor=null,Transform parent=null)
        {
            var backing=Box(text+"SignBoard",position,new Vector3(width,height,.035f),blue,parent ?? environment,false);
            backing.transform.rotation=Quaternion.Euler(0,yaw,0);
            var label=new GameObject(text).AddComponent<TextMeshPro>();label.transform.SetParent(backing.transform,false);
            // Counter the backing scale so text dimensions remain in world units.
            label.transform.localScale=new Vector3(1/width,1/height,1/.035f);
            label.transform.localPosition=new Vector3(0,0,-.7f);label.font=font;label.text=text;
            label.fontSharedMaterial=worldText;
            label.fontSize=2;label.enableAutoSizing=true;label.fontSizeMin=.7f;label.fontSizeMax=2.5f;
            label.rectTransform.sizeDelta=new Vector2(width-.1f,height-.025f);label.alignment=TextAlignmentOptions.Center;
            label.color=textColor ?? HorrorPalette.Text;
        }
        static void Fixture(string name,Vector3 position,float intensity)
        {
            Box(name+"Housing",position,new Vector3(.28f,.1f,1.25f),metal);
            Box(name+"Lens",position+Vector3.down*.06f,new Vector3(.2f,.025f,1.15f),lamp,null,false);
            Point(name,position+Vector3.down*.2f,HorrorPalette.Fluorescent,intensity,5.5f);
        }
        static void Point(string name,Vector3 position,Color color,float intensity,float range)
        {
            var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(environment);l.transform.position=position;
            l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
        }
    }
}
