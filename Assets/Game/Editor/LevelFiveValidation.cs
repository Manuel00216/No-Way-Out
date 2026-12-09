using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls.Editor
{
    public static partial class LevelFiveInstaller
    {
        internal static readonly string[] RequiredItems = {"room101_key","guidance_note","deans_office_key","second_floor_key","stock_room_key","underground_key","library_route_note","third_floor_key","adjustment_note","vault_scroll","lab_factors","crowbar","bolt_cutters","bell_note","gym_note","circuit_order","final_scroll","exit_instructions"};
        [MenuItem("No Way Out/Level 5/Validate Nightmare")]
        public static void Validate()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.OpenScene(ScenePath);Physics.SyncTransforms();
            var game=UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();Need(game!=null&&game.IsNightmare,"Nightmare controller missing");
            Need(UnityEngine.Object.FindObjectsByType<LevelOneGame>(FindObjectsSortMode.None).Length==1,"Duplicate run controllers");
            Need(Vector3.Distance(game.Player.transform.position,LevelOneGame.Room101Start)<.1f,"Fresh start is not Room 101");
            var pickups=game.GetComponentsInChildren<PickupInteractable>(true);
            Need(pickups.Select(p=>p.ItemId).Distinct().Count()==pickups.Length,"Duplicate pickup IDs");
            Need(pickups.All(p=>p.GetComponentsInChildren<MeshFilter>(true).Any(m=>m.sharedMesh!=null)),"A pickup has no volumetric geometry");
            Need(!pickups.Any(p=>p.ItemId.StartsWith("l4.")),"Extreme quest ID survived into Nightmare");
            foreach(var id in RequiredItems)Need(pickups.Count(p=>p.ItemId=="l5."+id)==1,"Mandatory item missing/duplicated: "+id);
            Need(game.GetComponentsInChildren<NightmareObstruction>(true).Length==5,"Expected Room 303 boards and two paired gym board/chain sets");
            Need(!game.GetComponentsInChildren<BoardObstructionInteractable>(true).Any(),"Legacy board behavior remains");
            Need(game.GetComponentsInChildren<NightmareSwitch>(true).Count(s=>s.IsPowerSwitch)==1&&game.GetComponentsInChildren<NightmareSwitch>(true).Length==2,"Both animated switch controls required");
            Need(game.GetComponentsInChildren<CodeLockInteractable>(true).Length==3,"Expected vault, gym terminal and powered exit");
            Need(game.GetComponentsInChildren<NightmareKeypadMotion>(true).Length==3,"Every keypad needs button animation");
            Need(game.GetComponent<NightmareToolMotion>()!=null&&game.GetComponent<NightmarePresentation>()!=null,"Held-tool/display presentation missing");
            var gates=game.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("Gate ")).ToArray();Need(gates.Length==8,"All eight area approaches must be gated");
            Need(gates.All(c=>!c.isTrigger&&c.enabled&&c.GetComponentsInChildren<TMP_Text>().Length>=2),"Gate collision/reason text missing");
            Need(gates.Where(c=>c.name.StartsWith("Gate gym")).All(c=>c.GetComponent<NavMeshModifier>().ignoreFromBuild&&c.GetComponent<NavMeshObstacle>()!=null),"Gym has a permanently baked blockage");
            foreach(var barrier in gates)barrier.gameObject.SetActive(false);
            foreach(var obstruction in game.GetComponentsInChildren<NightmareObstruction>())obstruction.gameObject.SetActive(false);
            foreach(var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))obstacle.enabled=false;
            game.GetComponent<NavMeshSurface>().BuildNavMesh();
            foreach(var link in game.GetComponentsInChildren<NavMeshLink>(true))link.enabled=true;
            Need(NavMesh.SamplePosition(LevelOneGame.Room101Start,out var start,.6f,NavMesh.AllAreas),"Start navigation absent");
            foreach(var pickup in pickups)Need(HasReachableApproach(start.position,pickup.transform.position),"No navigation approach: "+pickup.ItemId);
            foreach(var target in new[]{new Vector3(25.45f,Third+.03f,30),new Vector3(38.75f,Third+.03f,30),new Vector3(30,Third+.03f,30),new Vector3(32,Third+.03f,30),new Vector3(7.9f,Parking+.03f,34)})Need(ExactReachable(start.position,target),"Gym/parking route disconnected: "+target);
            var patrols=game.GetComponentsInChildren<LevelOnePatrol>();Need(patrols.Length==6&&patrols.All(p=>p.GetComponent<NightmareGait>()!=null&&p.SpeedMultiplier>1),"Six animated faster patrols required");
            foreach(var patrol in patrols)
            {
                var points=new SerializedObject(patrol).FindProperty("patrolPoints");
                for(int i=0;i<points.arraySize;i++)Need(ExactReachable(start.position,points.GetArrayElementAtIndex(i).vector3Value),"Patrol waypoint disconnected: "+patrol.name);
            }
            Debug.Log("[Level 5 validation] PASSED: "+pickups.Length+" unique 3D pickups, 18 mandatory finds, eight temporary gates, both gym approaches, five tool obstructions, three animated keypads, two animated switches and six connected animated patrols.");
        }
        internal static bool ExactReachable(Vector3 start,Vector3 position)
        {
            if(!NavMesh.SamplePosition(position,out var hit,.5f,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-position.y)>.35f)return false;
            var path=new NavMeshPath();return NavMesh.CalculatePath(start,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        static bool HasReachableApproach(Vector3 start,Vector3 item)
        {
            float floor=item.y<-.5f?Parking+.02f:item.y>6?Third+.02f:item.y>3?Second+.02f:.02f;
            for(int ring=0;ring<4;ring++)for(int i=0;i<24;i++)
            {float a=i*Mathf.PI/12;var p=new Vector3(item.x+Mathf.Cos(a)*(.8f+ring*.7f),floor,item.z+Mathf.Sin(a)*(.8f+ring*.7f));if(ExactReachable(start,p))return true;}
            return false;
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
