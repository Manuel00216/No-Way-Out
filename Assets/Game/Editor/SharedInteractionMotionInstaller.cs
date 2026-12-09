using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static HollowHalls.Editor.GameplayProps;

namespace HollowHalls.Editor
{
    // Adds presentation components to saved routes; it never invokes a foundation or level installer.
    public static class SharedInteractionMotionInstaller
    {
        internal static readonly string[] Scenes={"Assets/Game/Scenes/Foundation.unity","Assets/Game/Scenes/Level2Medium.unity","Assets/Game/Scenes/Level3Hard.unity","Assets/Game/Scenes/Level4Extreme.unity"};
        sealed class RenderPose
        {
            public MeshRenderer renderer;
            public Vector3 position,scale;
            public Quaternion rotation;
            public Mesh mesh;
            public Material[] materials;
            public bool enabled;
        }
        static Mesh MeshOf(MeshRenderer renderer)
        {
            if(renderer.GetComponent<TMP_Text>()!=null)return null;
            var filter=renderer.GetComponent<MeshFilter>();return filter==null?null:filter.sharedMesh;
        }
        [MenuItem("No Way Out/Animation/Apply Shared Motion to Levels 1-4")]
        public static void ApplyAll()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            foreach(var path in Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path);
                var game=UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
                if(game==null)throw new InvalidOperationException("Saved route controller missing: "+path);
                var poses=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(r=>new RenderPose{renderer=r,position=r.transform.position,rotation=r.transform.rotation,scale=r.transform.lossyScale,mesh=MeshOf(r),materials=r.sharedMaterials,enabled=r.enabled}).ToArray();
                var semantic=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                    .Where(m=>m is LevelOneGame||m is PickupInteractable||m is SwingDoorInteractable||m is CodeLockInteractable||m is HidingSpotInteractable||m is LevelOneEventTrigger||m is LevelOneDoorEvent||m is FloorAccessInteractable||m is KeyedAreaAccessInteractable||m is BoardObstructionInteractable||m is ParkingContainerInteractable||m is FirstPersonMotor||m is NavMeshSurface)
                    .ToDictionary(m=>m,m=>EditorJsonUtility.ToJson(m));
                var colliders=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None).ToDictionary(c=>c,c=>new Bounds(c.bounds.center,c.bounds.size));
                EnsureScene(game);
                EnsureScene(game); // Authoring pass must be idempotent.
                foreach(var entry in poses)
                {
                    var r=entry.renderer;
                    Need(r!=null&&Vector3.Distance(entry.position,r.transform.position)<.0001f&&Quaternion.Angle(entry.rotation,r.transform.rotation)<.01f&&Vector3.Distance(entry.scale,r.transform.lossyScale)<.0001f&&entry.mesh==MeshOf(r)&&entry.materials.SequenceEqual(r.sharedMaterials)&&entry.enabled==r.enabled,"Existing rendered geometry changed: "+r?.name);
                }
                foreach(var entry in semantic)Need(entry.Key!=null&&entry.Value==EditorJsonUtility.ToJson(entry.Key),"Quest/door/gate/interaction configuration changed: "+entry.Key?.name);
                Physics.SyncTransforms();foreach(var entry in colliders)Need(entry.Key!=null&&Vector3.Distance(entry.Value.center,entry.Key.bounds.center)<.0001f&&Vector3.Distance(entry.Value.size,entry.Key.bounds.size)<.0001f,"Existing collider changed: "+entry.Key?.name);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,path);
                Debug.Log("[Shared motion install] PASS: Level "+game.LevelNumber+" preserves "+poses.Length+" existing rendered parts, "+semantic.Count+" route/interaction records and "+colliders.Count+" colliders. Repeated installation creates no duplicate motion components.");
            }
            AssetDatabase.SaveAssets();Debug.Log("[Shared motion install] PASSED: presentation added to saved Levels 1-4; no route/building regeneration or navigation bake.");
        }
        internal static void EnsureScene(LevelOneGame game)
        {
            UseRoot(game.transform);var player=game.Player;
            var camera=(Camera.main!=null?Camera.main:UnityEngine.Object.FindFirstObjectByType<Camera>()).transform;
            var pickups=game.GetComponentsInChildren<PickupInteractable>(true);
            var toolMotion=game.GetComponent<NightmareToolMotion>();
            var current=toolMotion==null?null:new SerializedObject(toolMotion);
            Transform Existing(string field)=>current==null?null:(Transform)current.FindProperty(field).objectReferenceValue;
            var heldTorch=Existing("flashlightModel");
            if(heldTorch==null)
            {
                var torch=pickups.Single(p=>p.ItemId=="flashlight");
                heldTorch=camera.Find("Animated held flashlight");
                if(heldTorch==null)heldTorch=LevelFiveInstaller.HeldModel(torch.transform,camera,"Animated held flashlight",Quaternion.Euler(0,-90,0),.8f);
            }
            var pry=pickups.FirstOrDefault(p=>p.ItemId==game.Id("crowbar"));var heldPry=Existing("crowbar");
            if(pry!=null&&heldPry==null)heldPry=LevelFiveInstaller.HeldModel(pry.transform,camera,"Animated held crowbar",Quaternion.Euler(0,0,65),.75f);
            var climbing=Existing("climbingTools");
            if(game.LevelNumber==3&&climbing==null)
            {
                climbing=Group("Animated held climbing tools",camera.position,camera).transform;climbing.localPosition=Vector3.zero;climbing.localRotation=Quaternion.identity;
                foreach(var suffix in new[]{"rope","grappling_hook"})
                {
                    var item=pickups.Single(p=>p.ItemId==game.Id(suffix));
                    var part=LevelFiveInstaller.HeldModel(item.transform,climbing,"Climbing equipment "+suffix,Quaternion.identity,.75f);
                    part.localPosition=new Vector3(suffix=="rope"?-.08f:.10f,0,0);part.gameObject.SetActive(true);
                }
                climbing.gameObject.SetActive(false);
            }
            if(game.LevelNumber!=3&&climbing!=null){UnityEngine.Object.DestroyImmediate(climbing.gameObject);climbing=null;}
            var light=(Light)new SerializedObject(player).FindProperty("flashlight").objectReferenceValue;
            if(toolMotion==null)toolMotion=game.gameObject.AddComponent<NightmareToolMotion>();
            toolMotion.Configure(heldPry,null,Array.Empty<Transform>(),heldTorch,light,climbing);
            if(player.GetComponent<NightmareViewMotion>()==null)player.gameObject.AddComponent<NightmareViewMotion>();
            foreach(var keypad in game.GetComponentsInChildren<CodeLockInteractable>(true))ConfigureKeypad(keypad);
            foreach(var spot in game.GetComponentsInChildren<HidingSpotInteractable>(true))
            {
                if(spot.GetComponent<NightmareHidingMotion>()!=null)continue;
                var leaves=spot.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Closet left door"||t.name=="Closet right door").OrderBy(t=>t.position.x).ToArray();
                if(leaves.Length==0)continue;
                var pivots=leaves.Select((leaf,i)=>{var bounds=leaf.GetComponent<Renderer>().bounds;var pivot=Group("Animated closet leaf hinge",new Vector3(i==0?bounds.min.x:bounds.max.x,spot.transform.position.y,bounds.center.z),spot.transform).transform;leaf.SetParent(pivot,true);return pivot;}).ToArray();
                spot.gameObject.AddComponent<NightmareHidingMotion>().Configure(pivots);
            }
            foreach(var patrol in game.GetComponentsInChildren<LevelOnePatrol>(true))LevelFiveInstaller.AddGait(patrol);
            if(game.LevelNumber==3)
            {
                var installed=(GameObject)new SerializedObject(game).FindProperty("installedClimbingTools").objectReferenceValue;
                Need(installed!=null,"Hard's installed climbing equipment missing");
                if(installed.GetComponent<ToolPlacementMotion>()==null)installed.AddComponent<ToolPlacementMotion>();
            }
        }
        static void ConfigureKeypad(CodeLockInteractable keypad)
        {
            var labels=keypad.GetComponentsInChildren<TMP_Text>(true).Where(t=>t.text.Length==1&&char.IsDigit(t.text[0])).ToArray();
            var buttons=keypad.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.GetComponent<TMP_Text>()==null&&r.name.IndexOf("button",StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            foreach(var button in buttons)
            {
                var digit=labels.OrderBy(t=>Vector3.Distance(t.transform.position,button.bounds.center)).FirstOrDefault();
                Need(digit!=null,"Keypad button has no existing numeric label");
                button.name="Raised keypad button "+digit.text;
                if(digit.transform.parent!=button.transform)digit.transform.SetParent(button.transform,true);
            }
            if(!keypad.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.text=="----"))
            {
                var p=keypad.transform.position+Vector3.up*.155f-keypad.transform.forward*.095f;
                Box("Four-digit display",p,new Vector3(.20f,.045f,.015f),dark,keypad.transform,false);
                var rotation=labels.Length>0?labels[0].transform.rotation:keypad.transform.rotation;
                Label(keypad.transform,"----",p-keypad.transform.forward*.01f,rotation,.30f,.18f,.04f);
            }
            if(keypad.GetComponent<NightmareKeypadMotion>()==null)keypad.gameObject.AddComponent<NightmareKeypadMotion>();
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
