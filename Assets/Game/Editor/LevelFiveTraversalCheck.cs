using System;
using System.Linq;
using HollowHalls;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class LevelFiveTraversalCheck
{
    const string Active="LevelFiveTraversalCheck.Active";
    static readonly string[] Prefs={LevelOneGame.SaveKeyForLevel(5),"NoWayOut.ActiveRunLevel","HollowHalls.HasSave"};
    static readonly Vector3[] Goals={new Vector3(18.5f,.03f,43),new Vector3(23.3f,.03f,45),new Vector3(28.5f,7.33f,13.6f),new Vector3(22.2f,7.33f,1.1f),new Vector3(20.5f,3.83f,11.8f),new Vector3(25.45f,7.33f,30.5f),new Vector3(30,7.33f,30.2f),new Vector3(32.1f,7.33f,30.2f),new Vector3(38.75f,7.33f,30.5f),new Vector3(38.75f,6.96f,27.1f),new Vector3(38.75f,7.33f,30.5f),new Vector3(25.45f,7.33f,26.8f),new Vector3(9.65f,.03f,33.06f),new Vector3(8.9f,-2.80f,31.5f),new Vector3(6.8f,-2.8f,42.8f),new Vector3(2.18f,-2.8f,26.8f),new Vector3(2.18f,.03f,17.4f),new Vector3(7.9f,-2.8f,34),new Vector3(9.65f,.03f,33.06f),new Vector3(20.5f,.03f,31.15f)};
    static NavMeshPath path;
    static int leg,corner;
    static bool prepared,finished;
    static Vector3 progress;
    static double progressAt,deadline;
    static LevelFiveTraversalCheck(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        for(int i=0;i<Prefs.Length;i++){SessionState.SetBool(Active+i+".has",PlayerPrefs.HasKey(Prefs[i]));SessionState.SetString(Active+i,i==0?PlayerPrefs.GetString(Prefs[i]):PlayerPrefs.GetInt(Prefs[i]).ToString());}
        PlayerPrefs.SetString(Prefs[0],JsonUtility.ToJson(new LevelOneGame.RunSave{level=5}));RunSelection.AllowEditorDevelopmentRun(5);SessionState.SetBool(Active,true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelFiveInstaller.ScenePath);EditorApplication.isPlaying=true;
    }
    static void Need(bool condition,string reason){if(!condition)throw new Exception(reason);}
    static void NextLeg(FirstPersonMotor player)
    {
        Need(NavMesh.SamplePosition(player.transform.position,out var start,.6f,NavMesh.AllAreas),"Walking start not on navigation: "+player.transform.position);
        Need(NavMesh.SamplePosition(Goals[leg],out var target,.6f,NavMesh.AllAreas),"Walking goal missing: "+leg);
        path=new NavMeshPath();Need(NavMesh.CalculatePath(start.position,target.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"No physical route to leg "+leg+" at "+Goals[leg]);
        if(leg==9||leg==10){float length=0;for(int i=1;i<path.corners.Length;i++)length+=Vector3.Distance(path.corners[i-1],path.corners[i]);Need(length<6,"Stair-side gym entrance routes around the main gate instead of crossing directly");}
        corner=1;progress=player.transform.position;progressAt=EditorApplication.timeSinceStartup;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||finished)return;
        var game=LevelOneGame.Instance;if(game==null||!game.Ready)return;
        try
        {
            var player=game.Player;player.SetPaused(false);
            if(!prepared)
            {
                foreach(var patrol in game.GetComponentsInChildren<LevelOnePatrol>()){patrol.enabled=false;patrol.GetComponent<NavMeshAgent>().isStopped=true;}
                var inventory=player.GetComponent<PlayerInventory>();UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);
                foreach(var suffix in new[]{"room101_key","guidance_note","deans_office_key","second_floor_key","stock_room_key","underground_key","third_floor_key","crowbar","bolt_cutters","bell_note","gym_note","vault_scroll","lab_factors","adjustment_note"})inventory.Add("l5."+suffix);
                foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))door.RestoreState(true,true);
                game.RecordEvent("l5.room101_exited");game.RecordEvent("l5.deans_office_unlocked");game.RecordEvent("l5.stock_room_unlocked");
                Need(game.TryUnlockNightmareArea(2)&&game.TryUnlockNightmareArea(3)&&game.TryUnlockNightmareArea(-1),"Earned floor access could not be prepared");
                Need(game.TryClearNightmareObstruction("l5.room303_boards_removed")&&game.TryNightmareSwitch(false)&&game.TryClearNightmareObstruction("l5.gym_boards_removed")&&game.TryClearNightmareObstruction("l5.gym_chains_cut"),"Both gym tool conditions could not be prepared");
                foreach(var obstacle in game.GetComponentsInChildren<NightmareObstruction>(true))obstacle.ApplyState(true);
                var vault=game.GetComponentsInChildren<CodeLockInteractable>().Single(k=>k.name=="Finance vault keypad");Need(vault.TrySubmit("0927"),"Vault preparation failed");
                Need(game.TrySearchParkingContainer(),"Chest preparation failed");game.GetComponentInChildren<ParkingContainerInteractable>().ApplyState(true);
                foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))
                {door.RestoreState(true,true);var modifier=door.GetComponent<NavMeshModifier>();if(modifier!=null)modifier.ignoreFromBuild=false;}
                foreach(var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))obstacle.enabled=false;
                var surface=game.GetComponent<NavMeshSurface>();surface.ignoreNavMeshObstacle=false;surface.BuildNavMesh();Physics.SyncTransforms();
                LevelFourTraversalCheck.CheckPickupsAndHiding(game,"Level 5");
                prepared=true;deadline=EditorApplication.timeSinceStartup+360;NextLeg(player);
                Debug.Log("[Level 5 traversal] Starting actual CharacterController walk through twenty route legs; AI paused only in this traversal harness.");
            }
            Need(EditorApplication.timeSinceStartup<deadline,"Walking timed out at leg "+leg);
            var targetCorner=path.corners[Mathf.Min(corner,path.corners.Length-1)];var offset=targetCorner-player.transform.position;var flat=new Vector3(offset.x,0,offset.z);
            if(flat.magnitude<.22f&&Mathf.Abs(offset.y)<.5f)
            {
                corner++;
                if(corner>=path.corners.Length)
                {
                    Debug.Log("[Level 5 traversal] Reached leg "+leg+" at "+player.transform.position);
                    leg++;if(leg>=Goals.Length){Debug.Log("[Level 5 traversal] PASSED: twenty continuous CharacterController route legs, Room 303/305, Library, both gym approaches, power/terminal, parking stairs/chest and ramp in both directions, without teleporting.");Finish(0);return;}
                    NextLeg(player);return;
                }
            }
            var cc=player.GetComponent<CharacterController>();
            for(int i=0;i<12;i++)
            {
                var delta=targetCorner-player.transform.position;delta.y=0;
                var step=delta.normalized*Mathf.Min(.048f,Mathf.Max(0,delta.magnitude-.08f));
                cc.Move(step+Vector3.down*.03f);
            }
            if(Vector3.Distance(player.transform.position,progress)>.15f){progress=player.transform.position;progressAt=EditorApplication.timeSinceStartup;}
            Need(EditorApplication.timeSinceStartup-progressAt<6,"Physical collision blocked leg "+leg+" at "+player.transform.position+" toward "+targetCorner);
        }
        catch(Exception error){Debug.LogException(error);Finish(1);}
    }
    static void Finish(int code){finished=true;SessionState.SetInt(Active+".exit",code);EditorApplication.isPlaying=false;}
    static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Active,false))return;
        for(int i=0;i<Prefs.Length;i++){if(!SessionState.GetBool(Active+i+".has",false))PlayerPrefs.DeleteKey(Prefs[i]);else if(i==0)PlayerPrefs.SetString(Prefs[i],SessionState.GetString(Active+i,""));else PlayerPrefs.SetInt(Prefs[i],int.Parse(SessionState.GetString(Active+i,"0")));}
        PlayerPrefs.Save();SessionState.SetBool(Active,false);EditorApplication.Exit(SessionState.GetInt(Active+".exit",1));
    }
}
