using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowHalls.Editor
{
    public static class LevelFiveReview
    {
        static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
        static bool GymLeafPart(Renderer r)=>r.name=="Open gym gate leaf"||r.name.StartsWith("Gym gate horizontal frame")||r.name.StartsWith("Gym gate diagonal brace")||((r.name=="Stairs door leaf"||r.name=="Stairs door handle")&&r.bounds.center.y>7);
        static bool Held(Transform t){for(;t!=null;t=t.parent)if(t.name.StartsWith("Animated held "))return true;return false;}
        static Dictionary<string,string> Structure()=>UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(r=>r.GetComponentInParent<LevelOneGame>()==null&&r.GetComponentInParent<SwingDoorInteractable>()==null&&!GymLeafPart(r)&&!Held(r.transform))
            .GroupBy(r=>PathOf(r.transform)).ToDictionary(g=>g.Key,g=>string.Join(";",g.Select(r=>r.transform.position.ToString("F4")+r.transform.rotation.ToString("F4")+r.transform.lossyScale.ToString("F4")+"|"+r.GetComponent<MeshFilter>()?.sharedMesh?.name+"|"+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name))).OrderBy(v=>v)));
        static string[] DoorGeometry()=>UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(GymLeafPart)
            .Select(r=>r.name+"|"+r.GetComponent<MeshFilter>()?.sharedMesh?.name+"|"+r.transform.lossyScale.ToString("F4")+"|"+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name))).OrderBy(s=>s).ToArray();
        public static void Run()
        {
            EditorSceneManager.OpenScene(LevelFourInstaller.ScenePath);var source=Structure();var leaves=DoorGeometry();
            EditorSceneManager.OpenScene(LevelFiveInstaller.ScenePath);var destination=Structure();var changed=source.Keys.Union(destination.Keys).Where(k=>!source.ContainsKey(k)||!destination.ContainsKey(k)||source[k]!=destination[k]).ToArray();
            if(changed.Length>0)throw new Exception("Existing structure changed: "+string.Join(";",changed.Take(8)));
            if(!leaves.SequenceEqual(DoorGeometry()))throw new Exception("Original gym leaf/frame geometry, dimensions or materials changed.");
            Debug.Log("[Level 5 structure] PASSED: "+source.Count+" existing architectural object groups unchanged. Original gym leaf/frame parts preserve geometry, dimensions and materials; hinges/door poses are configured separately. No wall, slab, stair, ramp or room rebuild.");
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.25f,.25f,.25f);
            var sunlight=new GameObject("Review sunlight").AddComponent<Light>();sunlight.type=LightType.Directional;sunlight.intensity=1.25f;sunlight.transform.rotation=Quaternion.Euler(48,-35,0);
            var fill=new GameObject("Review fill").AddComponent<Light>();fill.type=LightType.Point;fill.intensity=10;fill.range=9;fill.shadows=LightShadows.None;
            var camera=new GameObject("Review camera").AddComponent<Camera>();camera.nearClipPlane=.02f;camera.farClipPlane=90;camera.fieldOfView=58;camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var folder=System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Level5Review");Directory.CreateDirectory(folder);
            GameObject.Find("Finance vault door hinge").transform.localRotation*=Quaternion.Euler(0,105,0);
            UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Finance vault reusable tools").gameObject.SetActive(true);
            fill.transform.position=new Vector3(14.8f,5.4f,24);
            Shot(camera,folder,"finance-vault-two-tools",new Vector3(14.9f,5.0f,23.8f),new Vector3(14.8f,4.38f,22.2f));
            Shot(camera,folder,"bolt-cutters-geometry",new Vector3(14.8f,4.95f,22.95f),new Vector3(14.80f,4.37f,22.36f),43);
            fill.transform.position=new Vector3(25.4f,9.0f,26.4f);
            Shot(camera,folder,"gym-main-boards-chains",new Vector3(25.45f,8.95f,24.3f),new Vector3(25.45f,8.50f,28.1f));
            fill.transform.position=new Vector3(38.6f,9,26.2f);
            Shot(camera,folder,"gym-stair-boards-chains",new Vector3(38.75f,8.95f,25.1f),new Vector3(38.75f,8.50f,28.1f));
            var bell=UnityEngine.Object.FindObjectsByType<NightmareSwitch>(FindObjectsSortMode.None).Single(s=>!s.IsPowerSwitch);
            var normal=-bell.transform.forward;fill.transform.position=bell.transform.position+normal*1.1f+Vector3.up*.3f;
            bell.Lever.localRotation=Quaternion.Euler(-38,0,0);
            Shot(camera,folder,"room303-bell-on",bell.transform.position+normal*.90f+Vector3.up*.05f,bell.transform.position,48);
            bell.Lever.localRotation=Quaternion.Euler(38,0,0);
            var bellData=new SerializedObject(bell);((Light)bellData.FindProperty("greenIndicator").objectReferenceValue).enabled=false;((Light)bellData.FindProperty("redIndicator").objectReferenceValue).enabled=true;
            Shot(camera,folder,"room303-bell-off",bell.transform.position+normal*.90f+Vector3.up*.05f,bell.transform.position,48);
            fill.transform.position=new Vector3(31,9.6f,31);
            Shot(camera,folder,"gym-power-terminal-off",new Vector3(31.2f,9.2f,32),new Vector3(31.2f,9.0f,28.55f));
            var power=UnityEngine.Object.FindObjectsByType<NightmareSwitch>(FindObjectsSortMode.None).Single(s=>s.IsPowerSwitch);power.Lever.localRotation=Quaternion.Euler(-38,0,0);
            var powerData=new SerializedObject(power);((Light)powerData.FindProperty("greenIndicator").objectReferenceValue).enabled=true;((Light)powerData.FindProperty("redIndicator").objectReferenceValue).enabled=false;
            var presentation=UnityEngine.Object.FindFirstObjectByType<NightmarePresentation>();var data=new SerializedObject(presentation);
            ((TMPro.TMP_Text)data.FindProperty("circuits").objectReferenceValue).text="CIRCUIT DISPLAY\nGATE = 6    LIGHTS = 3\nEXIT = 2    BELL = 8";
            ((TMPro.TMP_Text)data.FindProperty("countdown").objectReferenceValue).text="GYM CIRCUIT  60s";
            Shot(camera,folder,"gym-power-terminal-on",new Vector3(31.2f,9.2f,32),new Vector3(31.2f,9.0f,28.55f));
            foreach(var gate in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Gate gym")).ToArray())gate.gameObject.SetActive(false);
            foreach(var obstruction in UnityEngine.Object.FindObjectsByType<NightmareObstruction>(FindObjectsSortMode.None).Where(o=>o.name.Contains("gym",StringComparison.OrdinalIgnoreCase)))
            {
                obstruction.GetComponent<BoxCollider>().enabled=false;
                foreach(Transform child in obstruction.transform)child.gameObject.SetActive(child.name=="Cut chain loose ends"||child.name.StartsWith("Chain attachment")||child.name.StartsWith("Chain anchor"));
            }
            foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Nightmare gym ")))
            {var serialized=new SerializedObject(door);door.transform.localRotation*=Quaternion.Euler(0,serialized.FindProperty("openAngle").floatValue,0);}
            fill.transform.position=new Vector3(25.45f,9.0f,27.5f);
            Shot(camera,folder,"gym-cleared-open",new Vector3(25.45f,8.95f,24.3f),new Vector3(25.45f,8.50f,28.6f));
            Debug.Log("[Level 5 review] Rendered nine actual 3D views: both vault tools, cutter geometry, both gym approaches, bell on/off, gym power off/on and cleared gate. Bright review lighting/posed states were not saved to gameplay scenes.");
        }
        static void Shot(Camera camera,string folder,string name,Vector3 position,Vector3 target,float fov=58)
        {
            camera.fieldOfView=fov;camera.transform.position=position;camera.transform.LookAt(target);
            var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;
            var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),texture.EncodeToPNG());
            RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
