using System;
using System.Linq;
using System.Reflection;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SharedInteractionMotionCheck
{
    const string Active="SharedInteractionMotionCheck.Active";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string[] StringPrefs=Enumerable.Range(1,5).Select(LevelOneGame.SaveKeyForLevel).ToArray();
    static readonly string[] IntPrefs={"NoWayOut.UnlockedLevel","NoWayOut.ActiveRunLevel","HollowHalls.HasSave"};
    static int level=1,stage;
    static bool finished;
    static bool warmed;
    static double warmupUntil;
    static double deadline,overall;
    static Transform button,visual,view;
    static Vector3 buttonBase,pausedButton,pausedVisual,pausedToolScale;
    static float originalViewHeight;
    static NightmareMotion debris;
    static Vector3 debrisStart,pausedDebris;
    static SharedInteractionMotionCheck(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        foreach(var key in StringPrefs.Concat(IntPrefs)){SessionState.SetBool(Active+key+".has",PlayerPrefs.HasKey(key));SessionState.SetString(Active+key,StringPrefs.Contains(key)?PlayerPrefs.GetString(key):PlayerPrefs.GetInt(key).ToString());}
        foreach(var key in StringPrefs)PlayerPrefs.DeleteKey(key);
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",5);SessionState.SetBool(Active,true);
        EditorSceneManager.OpenScene("Assets/Game/Scenes/Foundation.unity");EditorApplication.isPlaying=true;
    }
    static void Need(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Freeze(LevelOneGame game){foreach(var patrol in game.GetComponentsInChildren<LevelOnePatrol>()){patrol.enabled=false;var agent=patrol.GetComponent<NavMeshAgent>();if(agent.isOnNavMesh)agent.isStopped=true;}}
    static void Place(FirstPersonMotor player,Vector3 position)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.SetPositionAndRotation(position,Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();cc.Move(Vector3.down*.12f);}
    static PickupInteractable Item(LevelOneGame game,string id)=>game.GetComponentsInChildren<PickupInteractable>(true).Single(p=>p.ItemId==id);
    static void UpdateGame(LevelOneGame game)=>typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);
    static NightmareMotion[] Effects()=>UnityEngine.Object.FindObjectsByType<NightmareMotion>(FindObjectsSortMode.None);
    static HidingSpotInteractable Closet(LevelOneGame game)=>game.GetComponentsInChildren<HidingSpotInteractable>().First(s=>s.name.Contains("HRM")&&s.GetComponent<NightmareHidingMotion>()!=null);
    static void Move(FirstPersonMotor player){for(int i=0;i<20;i++)typeof(FirstPersonMotor).GetMethod("MovePlayer",Private).Invoke(player,new object[]{Vector2.down,false,1f/60f});}
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||finished)return;
        var game=LevelOneGame.Instance;if(game==null||!game.Ready||game.LevelNumber!=level)return;
        try
        {
            if(overall==0)overall=EditorApplication.timeSinceStartup+180;
            Need(EditorApplication.timeSinceStartup<overall,"Animation matrix timed out: level "+level+" stage "+stage);
            var player=game.Player;var inventory=player.GetComponent<PlayerInventory>();
            if(stage!=2&&stage!=6)player.SetPaused(false);
            if(stage==0&&!warmed){warmed=true;warmupUntil=EditorApplication.timeSinceStartup+.2;return;}
            if(stage==0&&EditorApplication.timeSinceStartup<warmupUntil)return;
            if(stage==0)
            {
                Freeze(game);Need(player.Restrained&&game.TaskIndex==0,"Not a fresh route: "+level);
                Need(game.GetComponents<NightmareToolMotion>().Length==1&&player.GetComponents<NightmareViewMotion>().Length==1,"Duplicate/missing shared motion controllers");
                Need(game.GetComponentsInChildren<LevelOnePatrol>().All(p=>p.GetComponents<NightmareGait>().Length==1),"A patrol has no gait or duplicate gait");
                UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);
                Need(!player.Restrained&&Effects().Length>0,"Release has no cloth motion");
                var flashlight=Item(game,"flashlight");flashlight.Interact(inventory);
                Need(inventory.Contains("flashlight")&&!flashlight.gameObject.activeInHierarchy,"Pickup ownership/visibility changed");
                Need(Effects().All(e=>e.GetComponentsInChildren<Collider>(true).Length==0),"Presentation copies block player collision");
                var torch=(Light)new SerializedObject(player).FindProperty("flashlight").objectReferenceValue;torch.enabled=true;
                var keypad=game.GetComponentsInChildren<CodeLockInteractable>(true).First();
                Need(game.GetComponentsInChildren<CodeLockInteractable>(true).All(k=>k.GetComponents<NightmareKeypadMotion>().Length==1),"A keypad has no motion or duplicate motion");
                button=keypad.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Raised keypad button 3");buttonBase=button.localPosition;
                keypad.GetComponent<NightmareKeypadMotion>().Press(3,"3");
                visual=Effects().First().transform;deadline=EditorApplication.timeSinceStartup+.055;stage=1;
            }
            else if(stage==1&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(Vector3.Distance(button.localPosition,buttonBase)>.0001f,"Numeric button did not depress in level "+level+"; frame delta="+Time.deltaTime);
                var held=(Transform)new SerializedObject(game.GetComponent<NightmareToolMotion>()).FindProperty("flashlightModel").objectReferenceValue;
                Need(held!=null&&held.gameObject.activeInHierarchy&&held.GetComponentsInChildren<MeshFilter>().Length>0,"Held flashlight not visible");
                Need(visual!=null,"Collection visual disappeared before motion could be sampled");
                pausedButton=button.localPosition;pausedVisual=visual.position;player.SetPaused(true);deadline=EditorApplication.timeSinceStartup+.15;stage=2;
            }
            else if(stage==2&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(Vector3.Distance(button.localPosition,pausedButton)<.00001f&&Vector3.Distance(visual.position,pausedVisual)<.00001f,"Paused pickup/keypad moved");player.SetPaused(false);
                var closet=Closet(game);var point=(Transform)new SerializedObject(closet).FindProperty("exitPoint").objectReferenceValue;Place(player,point.position);
                view=(Transform)new SerializedObject(player).FindProperty("viewTarget").objectReferenceValue;originalViewHeight=view.localPosition.y;
                closet.Interact(inventory);Need(player.IsHiding,"Closet entry failed");deadline=EditorApplication.timeSinceStartup+.18;stage=3;
            }
            else if(stage==3&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(view.localPosition.y<originalViewHeight-.1f,"Crouch did not animate");
                Need(Closet(game).GetComponentsInChildren<Transform>().Any(t=>t.name=="Animated closet leaf hinge"&&Quaternion.Angle(t.localRotation,Quaternion.identity)>2),"Closet leaves did not animate");
                typeof(HidingSpotInteractable).GetMethod("Exit",Private).Invoke(Closet(game),null);Need(!player.IsHiding&&player.GetComponent<CharacterController>().enabled,"Animation trapped player in closet");
                int before=Effects().Length;NightmareMotion.UseSupply("medicine");Need(Effects().Length==before+1,"Supply-use motion missing");
                deadline=EditorApplication.timeSinceStartup+.26;stage=4;
            }
            else if(stage==4&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(Mathf.Abs(view.localPosition.y-originalViewHeight)<.03f,"Standing view did not recover");
                var start=player.transform.position;Move(player);Need(Vector3.Distance(start,player.transform.position)>.4f,"Cannot walk after animated hiding");
                Debug.Log("[Shared motion] PASS: Level "+level+" release/collection, collision-free visual copies, physical button depression, visible held flashlight, pause, closet leaf/crouch/stand, supply use and continued walking.");
                if(level>=3)
                {
                    foreach(var suffix in new[]{"room101_key","guidance_note","second_floor_key","deans_office_key","third_floor_key","underground_key"})inventory.Add(game.Id(suffix));
                    foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))door.RestoreState(true,true);
                    game.RecordEvent(game.Id("room101_exited"));game.RecordEvent(game.Id("deans_office_unlocked"));Need(game.TryUnlockSecondFloor(),"Could not prepare earned upstairs access");
                    if(level==3)
                    {
                        inventory.Add("l3.rope");Need(!game.TrySecureClimbingAnchor(),"Rope alone unlocked the anchor");inventory.Add("l3.grappling_hook");Need(game.TrySecureClimbingAnchor(),"Two-tool installation failed");
                        var installed=(GameObject)new SerializedObject(game).FindProperty("installedClimbingTools").objectReferenceValue;
                        Need(installed.activeInHierarchy&&installed.GetComponent<ToolPlacementMotion>().IsAnimating&&game.GetComponent<NightmareToolMotion>().IsAnimating,"Installed or held climbing equipment has no motion");
                    }
                    else
                    {
                        Need(game.TryUnlockExtremeArea(3),"Could not prepare third-floor access");Place(player,new Vector3(25.45f,7.33f,13));UpdateGame(game);inventory.Add("l4.crowbar");
                        Need(game.TryRemoveBoards("l4.room303_boards_removed"),"Crowbar removal failed");
                        Need(game.GetComponent<NightmareToolMotion>().IsAnimating,"Held crowbar did not animate");
                        var boards=game.GetComponentsInChildren<BoardObstructionInteractable>(true);
                        Need(!boards.Single(b=>b.RemovalEvent=="l4.room303_boards_removed").gameObject.activeSelf&&boards.Single(b=>b.RemovalEvent=="l4.underground_exit_boards_removed").gameObject.activeSelf,"Independent obstruction state/collision changed");
                        debris=Effects().Single(e=>(int)typeof(NightmareMotion).GetField("mode",Private).GetValue(e)==5);debrisStart=debris.transform.GetChild(0).position;
                        int count=Effects().Length;Need(game.TryRemoveBoards("l4.room303_boards_removed")&&Effects().Length==count,"Repeated crowbar use duplicated removal");
                    }
                    deadline=EditorApplication.timeSinceStartup+.16;stage=5;
                }
                else SaveAndReload(game);
            }
            else if(stage==5&&EditorApplication.timeSinceStartup>=deadline)
            {
                if(level==3)
                {
                    var installed=(GameObject)new SerializedObject(game).FindProperty("installedClimbingTools").objectReferenceValue;
                    Need(installed.transform.localScale.x<.95f&&installed.transform.localScale.x>.25f,"Rope/hook deployment did not interpolate");pausedToolScale=installed.transform.localScale;
                }
                else {Need(debris!=null&&debris.transform.GetChild(0).position.y<debrisStart.y-.01f,"Removed planks did not fall");pausedDebris=debris.transform.GetChild(0).position;Need(debris.GetComponentsInChildren<Collider>().Length==0,"Falling planks reblocked route");}
                player.SetPaused(true);deadline=EditorApplication.timeSinceStartup+.15;stage=6;
            }
            else if(stage==6&&EditorApplication.timeSinceStartup>=deadline)
            {
                if(level==3)
                {var installed=(GameObject)new SerializedObject(game).FindProperty("installedClimbingTools").objectReferenceValue;Need(Vector3.Distance(installed.transform.localScale,pausedToolScale)<.00001f,"Paused rope deployment moved");}
                else Need(debris!=null&&Vector3.Distance(debris.transform.GetChild(0).position,pausedDebris)<.00001f,"Paused board debris moved");
                player.SetPaused(false);SaveAndReload(game);
            }
            else if(stage==7)
            {
                Freeze(game);Need(!player.Restrained&&inventory.Contains("flashlight"),"Continue lost released/collected state");
                Need(Effects().Length==0,"Continue replayed transient collection/removal motion");
                if(level==3)
                {
                    var installed=(GameObject)new SerializedObject(game).FindProperty("installedClimbingTools").objectReferenceValue;
                    Need(game.ThirdFloorUnlocked&&inventory.Contains("l3.rope")&&inventory.Contains("l3.grappling_hook")&&installed.activeInHierarchy&&Vector3.Distance(installed.transform.localScale,Vector3.one)<.0001f&&!installed.GetComponent<ToolPlacementMotion>().IsAnimating,"Continue did not settle installed tools");
                }
                if(level==4)Need(game.HasEvent("l4.room303_boards_removed")&&inventory.Contains("l4.crowbar")&&game.GetComponentsInChildren<BoardObstructionInteractable>().Length==1,"Continue replayed/lost independent board state");
                Debug.Log("[Shared motion] PASS: Level "+level+" settled Continue preserves item/tool/obstruction state without replaying effects.");
                if(level==4){Debug.Log("[Shared motion] PASSED: Levels 1-4 animate usable 3D objects; actual pose changes, pause, hiding exits/walking, shared keypads/flashlights/supplies, Hard's two-tool deployment, Extreme's independent falling boards and mid-animation save/Continue verified. Full route regressions run separately.");Finish(0);return;}
                level++;stage=0;warmed=false;SceneManager.LoadScene(LevelOneGame.SceneForLevel(level));
            }
        }
        catch(Exception error){Debug.LogException(error);Finish(1);}
    }
    static void SaveAndReload(LevelOneGame game)
    {
        var light=(Light)new SerializedObject(game.Player).FindProperty("flashlight").objectReferenceValue;light.enabled=false;
        game.Player.GetComponent<PlayerHealth>().RestoreHealth(73);game.Player.FlashlightCharge=53;UpdateGame(game);game.Save();stage=7;SceneManager.LoadScene(LevelOneGame.SceneForLevel(level));
    }
    static void Finish(int code){finished=true;SessionState.SetInt(Active+".exit",code);EditorApplication.isPlaying=false;}
    static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Active,false))return;
        foreach(var key in StringPrefs.Concat(IntPrefs)){if(!SessionState.GetBool(Active+key+".has",false))PlayerPrefs.DeleteKey(key);else if(StringPrefs.Contains(key))PlayerPrefs.SetString(key,SessionState.GetString(Active+key,""));else PlayerPrefs.SetInt(key,int.Parse(SessionState.GetString(Active+key,"0")));}
        PlayerPrefs.Save();SessionState.SetBool(Active,false);EditorApplication.Exit(SessionState.GetInt(Active+".exit",1));
    }
}
