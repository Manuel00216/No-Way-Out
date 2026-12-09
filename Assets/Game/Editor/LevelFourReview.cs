using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowHalls.Editor
{
    public static class LevelFourReview
    {
        static string ObjectPath(Transform t) => t.parent == null ? t.name : ObjectPath(t.parent)+"/"+t.name;
        static Dictionary<string,string> Structure() => UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(r=>r.GetComponentInParent<LevelOneGame>()==null&&r.GetComponentInParent<SwingDoorInteractable>()==null)
            .GroupBy(r=>ObjectPath(r.transform)).ToDictionary(g=>g.Key,g=>string.Join(";",g.Select(r=>r.transform.position.ToString("F4")+r.transform.rotation.ToString("F4")+r.transform.lossyScale.ToString("F4")+"|"+r.GetComponent<MeshFilter>()?.sharedMesh?.name+"|"+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name))).OrderBy(v=>v)));
        public static void Run()
        {
            EditorSceneManager.OpenScene(LevelThreeInstaller.ScenePath);var source=Structure();
            EditorSceneManager.OpenScene(LevelFourInstaller.ScenePath);var extreme=Structure();
            var changed=source.Keys.Union(extreme.Keys).Where(k=>!source.ContainsKey(k)||!extreme.ContainsKey(k)||source[k]!=extreme[k]).ToArray();
            if(changed.Length>0)throw new Exception("Existing structure changed: "+string.Join(";",changed.Take(8)));
            Debug.Log("[Level 4 structure] PASSED: "+source.Count+" existing architectural object groups preserve hierarchy, transforms, geometry and materials. Gameplay door lock/open states are configured separately; no building/slab/stair/ramp rebuild.");
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.3f,.3f,.3f);
            var sunlight=new GameObject("Review sunlight").AddComponent<Light>();sunlight.type=LightType.Directional;sunlight.intensity=1.4f;sunlight.transform.rotation=Quaternion.Euler(45,-35,0);
            var fill=new GameObject("Review fill").AddComponent<Light>();fill.type=LightType.Point;fill.intensity=14;fill.range=8;
            var camera=new GameObject("Review camera").AddComponent<Camera>();camera.nearClipPlane=.02f;camera.farClipPlane=80;camera.fieldOfView=58;camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var directory=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Level4Review");Directory.CreateDirectory(directory);
            fill.transform.position=new Vector3(14,5.7f,24);
            Shot(camera,directory,"finance-vault-closed",new Vector3(13.5f,5.15f,24.2f),new Vector3(14.8f,4.38f,22.2f));
            GameObject.Find("Finance vault door hinge").transform.localRotation*=Quaternion.Euler(0,105,0);
            UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Finance vault crowbar contents").gameObject.SetActive(true);
            Shot(camera,directory,"finance-vault-crowbar",new Vector3(14.7f,5.0f,23.8f),new Vector3(14.8f,4.38f,22.2f));
            fill.transform.position=new Vector3(6.8f,-1.2f,42.8f);
            Shot(camera,directory,"parking-container-closed",new Vector3(5.7f,-1.3f,43.1f),new Vector3(6.8f,-2.55f,41.7f));
            GameObject.Find("Container top-lid hinge").transform.localRotation=Quaternion.Euler(-105,0,0);
            UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Parking container clue contents").gameObject.SetActive(true);
            Shot(camera,directory,"parking-container-open",new Vector3(5.7f,-1.3f,43.1f),new Vector3(6.8f,-2.55f,41.7f));
            fill.transform.position=new Vector3(25.2f,9,13.5f);
            Shot(camera,directory,"room303-boarded",new Vector3(24.8f,8.95f,13.4f),new Vector3(26.95f,8.4f,12.4f));
            fill.transform.position=new Vector3(2.2f,-1.0f,28.5f);
            Shot(camera,directory,"underground-boarded-exit",new Vector3(3.3f,-1.25f,29),new Vector3(2.18f,-1.7f,25.8f));
            Debug.Log("[Level 4 review] Rendered Finance vault/crowbar, both container states, Room 303 boards and the underground exit under temporary bright review lighting. No review state saved to scenes.");
        }
        static void Shot(Camera camera,string directory,string name,Vector3 position,Vector3 target)
        {
            camera.transform.position=position;camera.transform.LookAt(target);
            var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;
            var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(directory,name+".png"),texture.EncodeToPNG());RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
