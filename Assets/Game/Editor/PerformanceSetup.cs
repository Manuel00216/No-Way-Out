using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowHalls.Editor
{
    public static class PerformanceSetup
    {
        [MenuItem("Hollow Halls/Graphics/Low")]
        public static void ApplyLow()
        {
            const string path="Assets/Game/Settings/LowSpecPipeline.asset";
            const string rendererPath="Assets/Game/Settings/LowSpecRenderer.asset";
            var source=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var sourceRenderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            var low=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(low==null){low=UnityEngine.Object.Instantiate(source);low.name="LowSpecPipeline";AssetDatabase.CreateAsset(low,path);}
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if(renderer==null){renderer=UnityEngine.Object.Instantiate(sourceRenderer);renderer.name="LowSpecRenderer";AssetDatabase.CreateAsset(renderer,rendererPath);}
            renderer.renderingMode=RenderingMode.Forward;
            renderer.rendererFeatures.Clear();
            var settings=new SerializedObject(low);
            settings.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue=renderer;
            settings.FindProperty("m_MainLightShadowsSupported").boolValue=false;
            settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue=false;
            settings.FindProperty("m_AdditionalLightsRenderingMode").intValue=(int)LightRenderingMode.PerPixel;
            settings.ApplyModifiedPropertiesWithoutUndo();
            low.renderScale=.5f;low.msaaSampleCount=1;low.supportsHDR=false;
            low.supportsCameraDepthTexture=false;low.supportsCameraOpaqueTexture=false;
            low.maxAdditionalLightsCount=2;low.shadowDistance=20;
            EditorUtility.SetDirty(low);EditorUtility.SetDirty(renderer);
            SetSceneGraphics(low,false);
        }

        [MenuItem("Hollow Halls/Graphics/Standard")]
        public static void ApplyStandard()
        {
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            SetSceneGraphics(pipeline,true);
        }

        static void SetSceneGraphics(UniversalRenderPipelineAsset pipeline,bool standard)
        {
            GraphicsSettings.defaultRenderPipeline=pipeline;
            QualitySettings.renderPipeline=pipeline;
            QualitySettings.shadows=standard?UnityEngine.ShadowQuality.All:UnityEngine.ShadowQuality.Disable;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            foreach(var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                camera.allowHDR=standard;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing=standard;
                EditorUtility.SetDirty(camera);
                EditorUtility.SetDirty(camera.GetUniversalAdditionalCameraData());
            }
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                light.shadows=standard && light.type!=LightType.Point?LightShadows.Soft:LightShadows.None;
                EditorUtility.SetDirty(light);
            }
            if(!EditorApplication.isPlaying) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[HollowHalls] Graphics preset: "+(standard?"Standard":"Low")+". Renderer: "+SystemInfo.graphicsDeviceName);
        }
    }
}
