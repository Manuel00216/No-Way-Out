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
    public static class BuildFoundation
    {
        const string Root = "Assets/Game";
        const string ScenePath = Root + "/Scenes/Foundation.unity";
        static Transform environment;
        static Material plaster, blue, yellow, tile, wood, dark, green, glass, metal, lamp, red;
        static TMP_FontAsset font;
        static Material worldText;

        [MenuItem("Hollow Halls/Build Phase 1 Foundation")]
        public static void BuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild foundation?", "This replaces the Foundation scene. Save or commit edits first.", "Rebuild", "Cancel")) Build();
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
            Grounds();
            GroundFloor();
            ComputerLab();
            Exterior();
            Atmosphere();
            PlayerAndHUD();
            PerformanceSetup.ApplyLow();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.productName = "The Hollow Halls";
            PlayerSettings.companyName = "Hollow Halls Team";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath, true)};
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
        static void Floor(string name, float x0,float x1,float z0,float z1)
        {
            var go=Box(name,new Vector3((x0+x1)/2,-.12f,(z0+z1)/2),new Vector3(x1-x0,.24f,z1-z0),tile);
            var instance=new Material(tile); instance.name=name+"Tiles";
            instance.SetTextureScale("_BaseMap",new Vector2((x1-x0)/.6f,(z1-z0)/.6f));
            go.GetComponent<Renderer>().sharedMaterial=SaveAsset(instance,Root+"/Materials/"+name+"Tiles.mat");
        }
        static void Wall(string name,float x0,float z0,float x1,float z1)
        {
            float width=Mathf.Max(.15f,Mathf.Abs(x1-x0)), depth=Mathf.Max(.15f,Mathf.Abs(z1-z0));
            Box(name,new Vector3((x0+x1)/2,1.8f,(z0+z1)/2),new Vector3(width,3.6f,depth),plaster);
            Box(name+"Skirting",new Vector3((x0+x1)/2,.17f,(z0+z1)/2),new Vector3(width+.02f,.34f,depth+.02f),blue);
        }
        static void WallDoor(string name,float x0,float z0,float x1,float z1,float at)
        {
            const float half=.75f;
            if(Mathf.Abs(x1-x0)>.2f)
            {
                Wall(name+"A",x0,z0,at-half,z1); Wall(name+"B",at+half,z0,x1,z1);
                Box(name+"Lintel",new Vector3(at,3.05f,z0),new Vector3(1.5f,1.1f,.15f),plaster);
                Sign(name,new Vector3(at,2.85f,z0-.1f),0,1.8f,.3f);
            }
            else
            {
                Wall(name+"A",x0,z0,x1,at-half); Wall(name+"B",x0,at+half,x1,z1);
                Box(name+"Lintel",new Vector3(x0,3.05f,at),new Vector3(.15f,1.1f,1.5f),plaster);
                float yaw=x0<21.5f?-90:90;
                Sign(name,new Vector3(x0+(yaw<0?.12f:-.12f),2.85f,at),yaw,1.9f,.3f);
            }
        }
        static void Room(string name,float x0,float x1,float z0,float z1,string side,float doorAt)
        {
            var xs=new[]{x0,x1,x0,x0}; var zs=new[]{z0,z0,z0,z1};
            var xe=new[]{x0,x1,x1,x1}; var ze=new[]{z1,z1,z0,z1};
            var names=new[]{"W","E","S","N"};
            for(int i=0;i<4;i++)
                if(names[i]==side) WallDoor(name,xs[i],zs[i],xe[i],ze[i],doorAt);
                else Wall(name+names[i],xs[i],zs[i],xe[i],ze[i]);
            Box(name+"Ceiling",new Vector3((x0+x1)/2,3.65f,(z0+z1)/2),new Vector3(x1-x0,.2f,z1-z0),dark);
            Fixture(name+"Light",new Vector3((x0+x1)/2,3.25f,(z0+z1)/2),.8f);
            Box(name+"Desk",new Vector3(x0+1.3f,.78f,z1-1.2f),new Vector3(1.8f,.12f,.8f),wood);
            Box(name+"Cabinet",new Vector3(x1-.5f,.95f,z1-.6f),new Vector3(.65f,1.9f,.8f),dark);
        }

        static void Grounds()
        {
            Box("Courtyard",new Vector3(16,-.3f,22),new Vector3(70,.3f,85),Mat("CourtyardConcrete",HorrorPalette.Tile*.6f));
            Floor("FrontWingFloor",12,32,0,30);
            Floor("RearWingFloor",0,32,29,51);
            for(int i=0;i<6;i++) Box("FrontStep",new Vector3(21.5f,-.02f-i*.035f,-.35f-i*.35f),new Vector3(4,.12f,.36f),plaster);
        }
        static void GroundFloor()
        {
            Room("ROOM 103",12,20,0,7,"E",3.5f);
            Room("GUIDANCE",12,20,7,16,"E",11.5f);
            Room("REGISTRAR",12,20,16,29,"E",22);
            Room("ROOM 102",23,32,0,8,"W",4);
            Room("ADMINISTRATION",23,32,8,14,"W",11);
            Room("SHS FACULTY",23,32,14,20,"W",17);
            Room("CLINIC",23,32,20,29,"W",24);
            Room("ROOM 102 REAR",0,10,32,44,"S",5);
            Room("ADMISSION",12,17,32,39,"S",14.5f);
            Room("ROOM 101",20,24,32,39,"S",22);
            Room("KITCHEN",0,8,46,51,"S",4);
            Room("COLLEGE FACULTY",8,16,46,51,"S",12);
            Room("DEANS OFFICE",16,21,46,51,"S",18.5f);
            Room("STOCK ROOM",21,26,46,51,"S",23.5f);
            Room("HOTEL MOCK ROOM",26,32,46,51,"S",29);
            Box("HallCeiling",new Vector3(21.5f,3.65f,14.5f),new Vector3(3,.2f,29),dark);
            Box("CrossHallCeiling",new Vector3(16,3.65f,30.5f),new Vector3(32,.2f,3),dark);
            WallDoor("FRONT ENTRANCE",12,0,32,0,21.5f);
            for(int i=0;i<5;i++) Fixture("HallFluorescent",new Vector3(21.5f,3.28f,3+i*5.5f),i%2==0?1.8f:.5f);
            for(int i=0;i<5;i++) Fixture("CrossHallFluorescent",new Vector3(3+i*6.3f,3.28f,30.5f),1.3f);
            Sign("EMERGENCY EXIT",new Vector3(1,2.8f,29),0,2.1f,.35f);
            Point("ExitEmergency",new Vector3(1.5f,2.7f,30),HorrorPalette.Emergency,1.5f,6);
            // A blocked stair landmark preserves location without implying playable upper floors.
            for(int i=0;i<10;i++) Box("RearStairStep",new Vector3(6,.1f+i*.18f,33+i*.3f),new Vector3(2,.2f+i*.36f,.3f),metal);
            Box("StairTemporaryBarrier",new Vector3(6,1.1f,33),new Vector3(2.2f,2.2f,.15f),blue);
            Sign("STAIRS",new Vector3(6,2.8f,32.85f),0,1.8f,.3f);
        }

        static void ComputerLab()
        {
            var lab=new GameObject("ComputerLab1_ReferenceBlockout").transform; lab.SetParent(environment);
            Wall("LabWest",24,32,24,46); Wall("LabEast",32,32,32,46); Wall("LabNorth",24,46,32,46);
            // Glass entry and partition retain the reference's aluminum mullions and frosted base.
            Box("LabEntryGlazing",new Vector3(29.2f,1.7f,32),new Vector3(5.5f,3.4f,.07f),glass,lab);
            Box("LabFrostedBase",new Vector3(29.2f,.6f,31.96f),new Vector3(5.5f,1.2f,.08f),glass,lab);
            foreach(float x in new[]{24f,26.45f,28.3f,30.1f,32f})
                Box("EntryAluminumUpright",new Vector3(x,1.7f,31.95f),new Vector3(.06f,3.4f,.08f),metal,lab);
            Box("EntryTransom",new Vector3(28,2.8f,31.95f),new Vector3(8,.07f,.08f),metal,lab);
            Sign("COMPUTER LAB 1",new Vector3(25.2f,3.1f,31.85f),0,2.2f,.3f);
            Box("LabCeiling",new Vector3(28,3.7f,39),new Vector3(8,.18f,14),dark,lab);
            for(int i=0;i<6;i++)
            {
                float z=33.5f+i*2.05f;
                Desk(lab,new Vector3(24.8f,0,z),-90);
                Desk(lab,new Vector3(31.25f,0,z),90);
                if(i>0 && i<5)
                {
                    Desk(lab,new Vector3(27.5f,0,z),90);
                    Desk(lab,new Vector3(28.6f,0,z),-90);
                }
                Box("CeilingCrossBeam",new Vector3(28,3.42f,z),new Vector3(8,.22f,.12f),metal,lab);
                Fixture("LabFluorescent",new Vector3(i%2==0?26:30,3.15f,z),i%3==0?1.6f:.65f);
            }
            Box("CeilingLongBeam",new Vector3(28,3.4f,39),new Vector3(.15f,.2f,14),metal,lab);
            var screen=Mat("ProjectorScreen",HorrorPalette.Text,.05f);
            Box("ScreenFrame",new Vector3(28,2.1f,45.84f),new Vector3(3,1.95f,.08f),dark,lab);
            Box("ProjectionScreen",new Vector3(28,2.1f,45.78f),new Vector3(2.85f,1.8f,.04f),screen,lab);
            Box("CeilingProjector",new Vector3(28,3.05f,42),new Vector3(.5f,.2f,.4f),metal,lab);
            Box("ProjectorMount",new Vector3(28,3.3f,42),new Vector3(.06f,.4f,.06f),metal,lab);
            Box("SplitAirConditioner",new Vector3(25.8f,2.85f,45.8f),new Vector3(1.8f,.42f,.27f),plaster,lab);
            Box("WindowAirConditioner",new Vector3(24.2f,2.5f,42),new Vector3(.35f,.7f,.9f),metal,lab);
            var curtain=Mat("GreenCurtain",HorrorPalette.GreenChair*.75f);
            for(int i=0;i<3;i++)
            {
                float z=34+i*3.8f;
                Box("WindowCurtain",new Vector3(24.12f,2,z),new Vector3(.07f,2,2.5f),curtain,lab,false);
                Box("WindowFrame",new Vector3(24.2f,3,z),new Vector3(.1f,.08f,2.6f),metal,lab,false);
                var fan=GameObject.CreatePrimitive(PrimitiveType.Cylinder);fan.name="CeilingFan";fan.transform.SetParent(lab);
                fan.transform.position=new Vector3(25.8f,2.95f,z);fan.transform.localScale=new Vector3(.45f,.045f,.45f);
                fan.GetComponent<Renderer>().sharedMaterial=metal;UnityEngine.Object.DestroyImmediate(fan.GetComponent<Collider>());
                Box("FanSupport",new Vector3(25.8f,3.15f,z),new Vector3(.04f,.35f,.04f),metal,lab,false);
            }
            Box("GlassPartition",new Vector3(31.87f,2,39),new Vector3(.05f,2,10),glass,lab,false);
            for(int i=0;i<6;i++) Box("PartitionMullion",new Vector3(31.82f,1.8f,33.8f+i*2),new Vector3(.07f,3.3f,.06f),metal,lab,false);
        }

        static void Desk(Transform parent,Vector3 position,float yaw)
        {
            var desk=new GameObject("ComputerWorkstation").transform;desk.SetParent(parent);desk.position=position;
            void Part(string n,Vector3 p,Vector3 s,Material m,bool solid=true) => Box(n,position+p,s,m,desk,solid);
            Part("Desktop",new Vector3(0,.77f,0),new Vector3(1.55f,.08f,.65f),wood);
            Part("LeftDeskSupport",new Vector3(-.68f,.38f,0),new Vector3(.1f,.76f,.6f),wood);
            Part("RightDeskSupport",new Vector3(.68f,.38f,0),new Vector3(.1f,.76f,.6f),wood);
            Part("Monitor",new Vector3(0,1.12f,.1f),new Vector3(.55f,.34f,.045f),dark,false);
            Part("MonitorStand",new Vector3(0,.87f,.1f),new Vector3(.08f,.15f,.1f),metal,false);
            Part("Keyboard",new Vector3(0,.825f,-.17f),new Vector3(.43f,.025f,.13f),dark,false);
            Part("Mouse",new Vector3(.38f,.835f,-.17f),new Vector3(.06f,.035f,.1f),dark,false);
            Part("ComputerTower",new Vector3(.45f,.3f,.02f),new Vector3(.2f,.5f,.45f),dark);
            Part("ChairSeat",new Vector3(0,.45f,-.85f),new Vector3(.43f,.06f,.43f),green);
            Part("ChairBack",new Vector3(0,.72f,-1.02f),new Vector3(.43f,.5f,.05f),green);
            foreach(float x in new[]{-.16f,.16f}) foreach(float z in new[]{-.68f,-1.02f})
                Part("ChairLeg",new Vector3(x,.23f,z),new Vector3(.035f,.43f,.035f),green);
            desk.rotation=Quaternion.Euler(0,yaw,0);
        }

        static void Exterior()
        {
            var facade=new GameObject("Exterior_ProvisionalMassing").transform;facade.SetParent(environment);
            // Upper floors are closed volumes until their floor plans are supplied.
            Box("UpperFrontWing",new Vector3(22,7.15f,15),new Vector3(20,6.7f,30),plaster,facade);
            Box("UpperRearWing",new Vector3(16,7.15f,40),new Vector3(32,6.7f,22),plaster,facade);
            for(int floor=1;floor<=2;floor++)
            {
                float y=floor*3.5f;
                Box("FrontBlueBelt",new Vector3(22,y+.6f,-.12f),new Vector3(20,.9f,.18f),blue,facade);
                Box("FrontYellowTrim",new Vector3(22,y+1.15f,-.15f),new Vector3(20,.16f,.2f),yellow,facade);
                for(int i=0;i<5;i++)
                {
                    float x=14+i*3.5f;
                    Box("FrontWindow",new Vector3(x,y+2.25f,-.13f),new Vector3(2.3f,1.5f,.1f),glass,facade);
                    Box("FrontWindowMullion",new Vector3(x,y+2.25f,-.22f),new Vector3(.07f,1.55f,.08f),metal,facade);
                }
                for(int i=0;i<9;i++) Box("SideWindow",new Vector3(11.88f,y+2.2f,2+i*3),new Vector3(.08f,1.4f,1.7f),glass,facade);
            }
            Box("EntryCanopy",new Vector3(21.5f,3.4f,-1.5f),new Vector3(11,.45f,3.1f),blue,facade);
            Box("CanopyYellowFascia",new Vector3(21.5f,3.75f,-3),new Vector3(11,.6f,.18f),yellow,facade);
            for(int i=0;i<2;i++) Box("EntranceColumn",new Vector3(17+i*9,1.7f,-2),new Vector3(.4f,3.4f,.4f),plaster,facade);
            Sign("STI COLLEGE BALIUAG",new Vector3(21.5f,3.42f,-3.15f),0,9,.45f);
            Box("RoofCap",new Vector3(22,10.65f,15),new Vector3(20.7f,.25f,30.7f),metal,facade);
            Box("RearRoofCap",new Vector3(16,10.65f,40),new Vector3(32.7f,.25f,22.7f),metal,facade);
            // Curved front volume is a recognisable photo landmark, with estimated dimensions.
            for(int f=0;f<2;f++)
            {
                for(int i=0;i<14;i++)
                {
                    float a=Mathf.Lerp(-75,75,i/13f)*Mathf.Deg2Rad;
                    var p=new Vector3(29+Mathf.Sin(a)*2.4f,5.3f+f*3.5f,-Mathf.Cos(a)*2.4f);
                    var panel=Box("RoundedFacadePanel",p,new Vector3(.55f,2.3f,.12f),glass,facade);
                    panel.transform.rotation=Quaternion.Euler(0,Mathf.Lerp(-75,75,i/13f),0);
                    var trim=Box("RoundedYellowBand",p+Vector3.down*1.2f,new Vector3(.57f,.18f,.18f),yellow,facade);
                    trim.transform.rotation=panel.transform.rotation;
                }
            }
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
            var go=new GameObject("Player");go.transform.position=new Vector3(21.5f,.05f,-5);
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
            UILabel(canvasGO.transform,"THE HOLLOW HALLS",new Vector2(30,-26),new Vector2(500,35),24,new Vector2(0,1));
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
        static void Sign(string text,Vector3 position,float yaw,float width,float height)
        {
            var backing=Box(text+"SignBoard",position,new Vector3(width,height,.035f),blue,null,false);
            backing.transform.rotation=Quaternion.Euler(0,yaw,0);
            var label=new GameObject(text).AddComponent<TextMeshPro>();label.transform.SetParent(backing.transform,false);
            // Counter the backing scale so text dimensions remain in world units.
            label.transform.localScale=new Vector3(1/width,1/height,1/.035f);
            label.transform.localPosition=new Vector3(0,0,-.7f);label.font=font;label.text=text;
            label.fontSharedMaterial=worldText;
            label.fontSize=2;label.enableAutoSizing=true;label.fontSizeMin=.7f;label.fontSizeMax=2.5f;
            label.rectTransform.sizeDelta=new Vector2(width-.1f,height-.025f);label.alignment=TextAlignmentOptions.Center;
            label.color=HorrorPalette.Text;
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
