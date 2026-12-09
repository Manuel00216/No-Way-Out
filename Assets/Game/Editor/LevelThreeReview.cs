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
    public static class LevelThreeReview
    {
        static bool ArchitectureMesh(MeshRenderer r)=>r.GetComponentInParent<LevelOneGame>()==null&&r.name!="adminOfficeDesk"&&!r.name.EndsWith(" door leaf",StringComparison.Ordinal)&&!r.name.EndsWith(" door handle",StringComparison.Ordinal);
        static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
        static Dictionary<string,string> Snapshot()=>UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(ArchitectureMesh).GroupBy(r=>PathOf(r.transform)).ToDictionary(g=>g.Key,g=>string.Join(";",g.Select(r=>
            r.transform.position.ToString("F4")+r.transform.rotation.ToString("F4")+r.transform.lossyScale.ToString("F4")+"|"+r.GetComponent<MeshFilter>()?.sharedMesh?.name+"|"+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name))).OrderBy(value=>value)));
        public static void Run()
        {
            EditorSceneManager.OpenScene(LevelTwoInstaller.ScenePath);var baseline=Snapshot();
            EditorSceneManager.OpenScene(LevelThreeInstaller.ScenePath);var hard=Snapshot();
            var differences=baseline.Keys.Union(hard.Keys).Where(k=>!baseline.ContainsKey(k)||!hard.ContainsKey(k)||baseline[k]!=hard[k]).ToArray();
            if(differences.Length!=0)throw new Exception("Architecture changed: "+string.Join(";",differences.Take(10)));
            Debug.Log("[Level 3 structure] PASSED: "+baseline.Count+" existing architectural object groups retain hierarchy, transforms, geometry references and materials. Third-floor door leaves/handles are configured separately as gameplay doors; the loose Administration desk shifts one metre east to clear its doorway in Hard only.");
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.3f,.3f,.3f);
            var light=new GameObject("Review light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.6f;light.transform.rotation=Quaternion.Euler(45,-35,0);
            var fill=new GameObject("Review fill").AddComponent<Light>();fill.type=LightType.Point;fill.intensity=14;fill.range=8;
            var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.nearClipPlane=.02f;camera.farClipPlane=80;camera.fieldOfView=58;camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Level3Review");Directory.CreateDirectory(dir);
            fill.transform.position=new Vector3(26.7f,2.1f,11);
            Shot(camera,dir,"administration-vault-closed",new Vector3(26.5f,1.6f,11.4f),new Vector3(27.6f,.65f,9.4f));
            var hinge=GameObject.Find("Administration vault door hinge").transform;hinge.localRotation*=Quaternion.Euler(0,105,0);
            UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Administration vault climbing tools").gameObject.SetActive(true);
            Shot(camera,dir,"administration-vault-tools",new Vector3(27.5f,1.35f,10.9f),new Vector3(27.6f,.65f,9.4f));
            var anchor=GameObject.Find("Third-floor climbing anchor").transform;
            var anchorCamera=anchor.position-anchor.forward*2f+Vector3.up*.2f;
            fill.transform.position=anchorCamera+Vector3.up*.5f;
            Shot(camera,dir,"stair-anchor-unsecured",anchorCamera,anchor.position);
            UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Secured rope and hook").gameObject.SetActive(true);
            foreach(var gate in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Gate third floor",StringComparison.Ordinal)))gate.gameObject.SetActive(false);
            Shot(camera,dir,"stair-anchor-secured",anchorCamera,anchor.position);
            fill.transform.position=new Vector3(25,9,9.5f);
            Shot(camera,dir,"room304-keyed-door",new Vector3(25.4f,8.95f,10.7f),new Vector3(23.85f,8.4f,9.4f));
            Debug.Log("[Level 3 review] Rendered Administration vault/tools, both anchor states and Room 304 door under temporary review lighting. No review scene changes saved.");
        }
        static void Shot(Camera camera,string dir,string name,Vector3 p,Vector3 target)
        {
            camera.transform.position=p;camera.transform.LookAt(target);var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(dir,name+".png"),texture.EncodeToPNG());RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
