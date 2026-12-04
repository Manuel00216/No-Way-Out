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
            GroundFloorBuilder.Build(environment,
                new[] {plaster,blue,tile,wood,dark,green,glass,metal,lamp},font,worldText);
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
        static void Exterior()
        {
            var facade=new GameObject("Exterior_ProvisionalMassing").transform;facade.SetParent(environment);
            // Upper floors are closed volumes until their floor plans are supplied.
            Box("UpperFrontWing",new Vector3(22,7.15f,12.8f),new Vector3(18.5f,6.7f,26),plaster,facade);
            Box("UpperRearWing",new Vector3(15.2f,7.15f,37.2f),new Vector3(30.7f,6.7f,22.8f),plaster,facade);
            for(int floor=1;floor<=2;floor++)
            {
                float y=floor*3.5f;
                Box("FrontBlueBelt",new Vector3(22,y+.6f,-.12f),new Vector3(20,.9f,.18f),blue,facade);
                Box("FrontYellowTrim",new Vector3(22,y+1.15f,-.15f),new Vector3(20,.16f,.2f),yellow,facade);
                for(int i=0;i<5;i++)
                {
                    float x=14.5f+i*3.2f;
                    Box("FrontWindow",new Vector3(x,y+2.25f,-.13f),new Vector3(2.3f,1.5f,.1f),glass,facade);
                    Box("FrontWindowMullion",new Vector3(x,y+2.25f,-.22f),new Vector3(.07f,1.55f,.08f),metal,facade);
                }
                for(int i=0;i<9;i++) Box("SideWindow",new Vector3(12.7f,y+2.2f,2+i*2.6f),new Vector3(.08f,1.4f,1.7f),glass,facade);
            }
            Box("EntryCanopy",new Vector3(21.5f,3.4f,-1.5f),new Vector3(11,.45f,3.1f),blue,facade);
            Box("CanopyYellowFascia",new Vector3(21.5f,3.75f,-3),new Vector3(11,.6f,.18f),yellow,facade);
            for(int i=0;i<2;i++) Box("EntranceColumn",new Vector3(17+i*9,1.7f,-2),new Vector3(.4f,3.4f,.4f),plaster,facade);
            Sign("STI COLLEGE BALIUAG",new Vector3(21.5f,3.42f,-3.15f),0,9,.45f);
            Box("RoofCap",new Vector3(22,10.65f,12.8f),new Vector3(19.2f,.25f,26.7f),metal,facade);
            Box("RearRoofCap",new Vector3(15.2f,10.65f,37.2f),new Vector3(31.4f,.25f,23.5f),metal,facade);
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
