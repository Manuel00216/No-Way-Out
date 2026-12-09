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
    public static partial class LevelThreeInstaller
    {
        internal static readonly string[] RequiredItems = { "room101_key", "guidance_note", "second_floor_key", "vault_scroll", "lab_record", "rope", "grappling_hook", "deans_office_key", "avr_note", "room304_key", "exit_scroll", "deans_records", "exit_directions" };
        [MenuItem("No Way Out/Level 3/Validate Hard")]
        public static void Validate()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(ScenePath);Physics.SyncTransforms();
            var game=UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();Need(game!=null&&game.LevelNumber==3,"Hard controller is missing.");
            Need(GameObject.Find("Level2_Gameplay")==null,"Medium controller remains.");
            var pickups=game.GetComponentsInChildren<PickupInteractable>(true);
            Need(pickups.Select(p=>p.ItemId).Distinct().Count()==pickups.Length,"Duplicate pickup IDs.");
            Need(!pickups.Any(p=>p.ItemId.StartsWith("l1.")||p.ItemId.StartsWith("l2.")),"Earlier-level items remain.");
            foreach(var id in RequiredItems){var item=pickups.SingleOrDefault(p=>p.ItemId=="l3."+id);Need(item!=null,"Missing quest find: "+id);Need(item.GetComponentsInChildren<MeshRenderer>(true).Length>0,"Quest find is not 3D: "+id);}
            Need(Vector3.Distance(game.Player.transform.position,LevelOneGame.Room101Start)<.1f,"Hard starts outside ground-floor Room 101.");
            var cc=game.Player.GetComponent<CharacterController>();cc.enabled=false;Physics.SyncTransforms();
            Need(!Physics.CheckCapsule(game.Player.transform.position+Vector3.up*.32f,game.Player.transform.position+Vector3.up*1.48f,.27f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Room 101 spawn blocked.");cc.enabled=true;
            var gates=game.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("Gate ")).ToArray();Need(gates.Length==8,"Expected eight restricted approaches, including both gym entrances.");
            foreach(var gate in gates){Need(!gate.isTrigger&&gate.GetComponentsInChildren<TMP_Text>().Length>=2,"Missing solid glass/message: "+gate.name);Need(gate.Raycast(new Ray(gate.bounds.center+gate.transform.forward,-gate.transform.forward),out var hit,2),"Barrier collision failed: "+gate.name);}
            Need(game.GetComponentsInChildren<ClimbingAnchorInteractable>().Length==1,"Expected one shared climbing anchor.");
            var roomDoor=game.GetComponentsInChildren<SwingDoorInteractable>().Single(d=>d.name=="Door_L3_Room 304");
            var leaf=roomDoor.GetComponentInChildren<BoxCollider>();
            var head=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(r=>r.name=="Room 304 frame head");
            var middle=new Vector3(head.bounds.center.x,Third+1.05f,head.bounds.center.z);
            Need(leaf.Raycast(new Ray(middle+Vector3.right,-Vector3.right),out var doorHit,2),"Locked Room 304 leaf does not cover its actual doorway.");
            foreach(var gate in gates.Where(g=>g.name.StartsWith("Gate upstairs")||g.name.StartsWith("Gate third floor")))gate.gameObject.SetActive(false);
            foreach(var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))obstacle.enabled=false;
            var surface=game.GetComponent<NavMeshSurface>();Need(surface!=null&&surface.navMeshData!=null,"Hard navigation missing.");surface.BuildNavMesh();
            Need(NavMesh.SamplePosition(game.Player.transform.position,out var start,1,NavMesh.AllAreas),"Start is not navigable.");
            Need(NavMesh.SamplePosition(new Vector3(30,Third+.05f,38),out var gymTarget,.4f,NavMesh.AllAreas),"Gym interior audit point missing.");
            var gymPath=new NavMeshPath();Need(!NavMesh.CalculatePath(start.position,gymTarget.position,NavMesh.AllAreas,gymPath)||gymPath.status!=NavMeshPathStatus.PathComplete,"Gym remains reachable through an alternate approach in Hard.");
            foreach(var id in RequiredItems){var p=pickups.Single(i=>i.ItemId=="l3."+id);Need(Reachable(start.position,p.transform.position),"No three-floor route to "+id+" at "+p.transform.position);}
            foreach(var room in ThirdRooms)Need(Reachable(start.position,RoomPoint(room,Third)),"Third-floor room disconnected: "+room);
            var patrols=game.GetComponentsInChildren<LevelOnePatrol>();Need(patrols.Length==3&&patrols.All(p=>p.SpeedMultiplier>1),"Hard needs three faster stair patrols.");
            foreach(var patrol in patrols)
            {
                Need(ExactReachable(start.position,patrol.transform.position),"Patrol spawn disconnected: "+patrol.name);
                var data=new SerializedObject(patrol);var points=data.FindProperty("patrolPoints");
                for(int i=0;i<points.arraySize;i++)Need(ExactReachable(start.position,points.GetArrayElementAtIndex(i).vector3Value),"Patrol waypoint disconnected: "+patrol.name+" "+i+" "+points.GetArrayElementAtIndex(i).vector3Value);
                Need(ExactReachable(start.position,data.FindProperty("retreatPoint").vector3Value),"Patrol retreat disconnected: "+patrol.name);
            }
            Debug.Log("[Level 3 validation] PASSED: "+pickups.Length+" unique volumetric pickups, 13 mandatory finds and all nine third-floor rooms connected, locked Room 304 covers its doorway, eight glass barriers, disconnected gym interior and four faster patrols.");
        }
        static bool ExactReachable(Vector3 start,Vector3 point)
        {
            if(!NavMesh.SamplePosition(point,out var target,.4f,NavMesh.AllAreas)||Mathf.Abs(target.position.y-point.y)>.35f)return false;
            var path=new NavMeshPath();return NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        static bool Reachable(Vector3 start,Vector3 point)
        {
            float floor=point.y>6?Third+.02f:point.y>3?3.8f:.02f;
            for(int ring=0;ring<4;ring++)for(int i=0;i<24;i++)
            {float a=i*Mathf.PI/12;var candidate=new Vector3(point.x+Mathf.Cos(a)*(.6f+ring*.5f),floor,point.z+Mathf.Sin(a)*(.6f+ring*.5f));if(!NavMesh.SamplePosition(candidate,out var target,.3f,NavMesh.AllAreas)||Mathf.Abs(target.position.y-floor)>.3f)continue;var path=new NavMeshPath();if(NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return true;}
            return false;
        }
        static void Need(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
    }
}
