using System;
using System.Linq;
using System.Reflection;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class LevelFivePlayCheck
{
    const string Active="LevelFivePlayCheck.Active";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string[] StringPrefs={LevelOneGame.SaveKey,LevelOneGame.SaveKeyForLevel(2),LevelOneGame.SaveKeyForLevel(3),LevelOneGame.SaveKeyForLevel(4),LevelOneGame.SaveKeyForLevel(5)};
    static readonly string[] IntPrefs={"NoWayOut.UnlockedLevel","NoWayOut.ActiveRunLevel","HollowHalls.HasSave","NoWayOut.CampaignComplete","NoWayOut.Coins","NoWayOut.CoinClaim.l5.coin.gym.entry"};
    static int stage;
    static bool finished;
    static double deadline;
    static double overallDeadline;
    static Quaternion lidBefore,leverBefore,pausedKeyRotation;
    static Vector3 pausedKeyPosition,checkpointPosition;
    static float savedSeconds,pauseSeconds;
    static int coinBank;
    static LevelFivePlayCheck(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        foreach(var key in StringPrefs.Concat(IntPrefs))
        {SessionState.SetBool(Active+key+".has",PlayerPrefs.HasKey(key));SessionState.SetString(Active+key,StringPrefs.Contains(key)?PlayerPrefs.GetString(key):PlayerPrefs.GetInt(key).ToString());}
        for(int i=0;i<4;i++)PlayerPrefs.SetString(StringPrefs[i],"qa-preserve-level-"+(i+1));
        PlayerPrefs.SetString(StringPrefs[4],JsonUtility.ToJson(new LevelOneGame.RunSave{level=5,position=new Vector3(29.1f,7.33f,12.4f)}));
        PlayerPrefs.SetInt(IntPrefs[0],5);PlayerPrefs.DeleteKey(IntPrefs[3]);PlayerPrefs.DeleteKey(IntPrefs[5]);
        SessionState.SetBool(Active,true);EditorSceneManager.OpenScene(HollowHalls.Editor.LevelFiveInstaller.ScenePath);UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static void Need(bool condition,string reason){if(!condition)throw new Exception(reason); StepCheck.Verify();}
    static PickupInteractable Find(string suffix)=>UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(p=>p.ItemId=="l5."+suffix||p.ItemId==suffix);
    static void Pick(string suffix,PlayerInventory inventory)
    {var pickup=Find(suffix);Need(pickup.gameObject.activeInHierarchy,"Required object hidden: "+suffix);pickup.Interact(inventory);Need(inventory.Contains(pickup.ItemId),"Pickup failed: "+suffix);}
    static SwingDoorInteractable Door(string name)=>UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Single(d=>d.name==name);
    static void Place(FirstPersonMotor player,Vector3 position,float yaw=0)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));cc.enabled=true;Physics.SyncTransforms();cc.Move(Vector3.down*.15f);}
    static void Freeze(LevelOneGame game)
    {foreach(var p in game.GetComponentsInChildren<LevelOnePatrol>()){p.enabled=false;var agent=p.GetComponent<NavMeshAgent>();if(agent.isOnNavMesh)agent.isStopped=true;}}
    static void UpdateGame(LevelOneGame game)=>typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);
    static void Reload()=>SceneManager.LoadScene(LevelOneGame.SceneForLevel(5));
    static void Move(FirstPersonMotor player,Vector2 direction)
    {for(int i=0;i<5;i++)typeof(FirstPersonMotor).GetMethod("MovePlayer",Private).Invoke(player,new object[]{direction,false,1f/60f});}
    static void Intact(){for(int i=0;i<4;i++)Need(PlayerPrefs.GetString(StringPrefs[i])=="qa-preserve-level-"+(i+1),"Nightmare damaged level "+(i+1)+" save");}
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||finished)return;
        try
        {
            if(overallDeadline>0)Need(EditorApplication.timeSinceStartup<overallDeadline,"Nightmare flow harness timed out at stage "+stage);
            if(stage==13){CheckMenu();return;}
            var game=LevelOneGame.Instance;if(game==null||!game.Ready)return;
            var inventory=game.Player.GetComponent<PlayerInventory>();var health=game.Player.GetComponent<PlayerHealth>();
            var locks=game.GetComponentsInChildren<CodeLockInteractable>(true);
            var vault=locks.Single(k=>k.name=="Finance vault keypad");var terminal=locks.Single(k=>k.name=="Gym timed circuit terminal");var exit=locks.Single(k=>k.FinishesRoute);
            var chest=game.GetComponentInChildren<ParkingContainerInteractable>(true);
            if(stage!=2&&stage!=6)game.Player.SetPaused(false);
            if(stage==0)
            {
                overallDeadline=EditorApplication.timeSinceStartup+180;
                Freeze(game);Need(Vector3.Distance(game.Player.transform.position,LevelOneGame.Room101Start)<.12f&&!game.Player.Restrained,"Fresh/stale save did not recover to Room 101");
                Need(!game.GymUnlocked&&!game.UndergroundUnlocked&&!game.ThirdFloorUnlocked&&!game.CurvedStairUnlocked&&game.SecondFloorUnlocked,"Profile 5 bypassed run access");var clueDoors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_L2_Library_")).ToArray();foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.Length>0&&clueDoors.All(d=>!d.IsOpen)&&!game.ClueRoomOpened,"Library opened without the second-floor key");
                Need(!game.TryNightmareSwitch(true)&&!terminal.TrySubmit("3862")&&!exit.TrySubmit("3862"),"Early power or code bypassed prerequisites");
                Pick("room101_key",inventory);Need(NightmareMotion.ActiveVisuals>0,"Collection has no volumetric motion");
                UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).First(d=>d.name.StartsWith("Door_room101")).Interact(inventory);game.RecordEvent("l5.room101_exited");
                Pick("guidance_note",inventory);Pick("deans_office_key",inventory);Door("Door_dean hinge").Interact(inventory);Pick("second_floor_key",inventory);
                Pick("stock_room_key",inventory);Door("Door_stock hinge").Interact(inventory);Pick("underground_key",inventory);Need(game.TaskIndex==2,"Ground key chain failed");
                Need(game.TryUnlockSecondFloor(),"Second floor key failed");foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.All(d=>d.IsOpen)&&game.ClueRoomOpened,"Second-floor key did not open Library");game.RecordEvent("l5.second_floor_entered");
                Pick("library_route_note",inventory);Pick("third_floor_key",inventory);Pick("adjustment_note",inventory);
                Need(game.TaskIndex==3&&!game.ThirdFloorUnlocked,"Third-floor preparation bypassed its gate");
                Need(game.TryUnlockNightmareArea(-1),"Underground key failed");Place(game.Player,new Vector3(7.9f,-2.8f,41.0f));UpdateGame(game);game.RecordEvent("l5.underground_entered");
                Need(!game.GymUnlocked&&game.GetComponentsInChildren<BoxCollider>().Count(c=>c.name.StartsWith("Gate gym"))==2,"Gym approach bypass");
                lidBefore=GameObject.Find("Container top-lid hinge").transform.localRotation;chest.Interact(inventory);Need(chest.IsOpen,"Tool-free chest opening failed");
                Need(!inventory.Contains("l5.crowbar")&&!inventory.Contains("l5.bolt_cutters"),"Tool dependency cycle");
                deadline=EditorApplication.timeSinceStartup+.16;stage=1;
                Debug.Log("[Level 5 flow] PASS: fresh Room 101, real pickup/release motion, distinct ground keys, current-run floor gates, locked gym and hand-opened parking chest.");
            }
            else if(stage==1&&EditorApplication.timeSinceStartup>=deadline)
            {
                var lid=GameObject.Find("Container top-lid hinge").transform;
                Need(Quaternion.Angle(lid.localRotation,lidBefore)>5,"Chest lid did not animate");lidBefore=lid.localRotation;
                game.Player.SetPaused(true);deadline=EditorApplication.timeSinceStartup+.18;stage=2;
            }
            else if(stage==2&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(Quaternion.Angle(GameObject.Find("Container top-lid hinge").transform.localRotation,lidBefore)<.01f,"Paused lid moved");
                game.Player.SetPaused(false);UpdateGame(game);game.Save();stage=3;Reload();
            }
            else if(stage==3)
            {
                Freeze(game);Need(chest.IsOpen&&Find("vault_scroll").gameObject.activeInHierarchy,"Opened/unclaimed chest failed Continue");
                Pick("vault_scroll",inventory);Need(game.TaskIndex==4,"Parking formula task failed");Need(!vault.TrySubmit("0927"),"Vault ignored missing factors");
                Pick("lab_factors",inventory);Need(!vault.TrySubmit("927")&&!vault.TrySubmit("0000")&&vault.TrySubmit("0927"),"Leading-zero vault code failed");
                Pick("crowbar",inventory);Pick("bolt_cutters",inventory);Pick("car_key",inventory);Pick("bell_note",inventory);
                Need(!game.TryClearNightmareObstruction("l5.room303_boards_removed"),"Unopened third floor accepted tool use");
                Need(game.TryUnlockNightmareArea(3),"Room 208 key failed");Place(game.Player,new Vector3(25.45f,7.33f,13));UpdateGame(game);game.RecordEvent("l5.third_floor_entered");
                Need(game.TryClearNightmareObstruction("l5.room303_boards_removed"),"Room 303 boards failed");
                Need(game.GetComponentsInChildren<NightmareObstruction>().Single(o=>o.RemovalEvent=="l5.room303_boards_removed").IsAnimating&&game.GetComponent<NightmareToolMotion>().IsAnimating,"Pry/falling-board motion missing");
                Door("Door_L5_Room 303").Interact(inventory);
                var bell=game.GetComponentsInChildren<NightmareSwitch>().Single(s=>!s.IsPowerSwitch);leverBefore=bell.Lever.localRotation;bell.Interact(inventory);Pick("gym_note",inventory);
                Pick("circuit_order",inventory);Pick("final_scroll",inventory);Pick("exit_instructions",inventory);
                Need(game.TaskIndex==10&&!game.GymUnlocked,"Gym opened before tool work");
                Need(game.TryClearNightmareObstruction("l5.gym_boards_removed")&&!game.GymUnlocked,"Boards alone opened gym");
                Need(game.GetComponentsInChildren<NightmareObstruction>().Count(o=>o.RemovalEvent=="l5.gym_boards_removed"&&o.IsAnimating)==2,"Both board approaches not animated");
                Need(game.TryClearNightmareObstruction("l5.gym_chains_cut")&&game.GymUnlocked,"Cutters did not clear both approaches");
                Need(game.TryClearNightmareObstruction("l5.gym_chains_cut")&&inventory.Contains("l5.crowbar")&&inventory.Contains("l5.bolt_cutters"),"Tools consumed or repeated removal failed");
                Need(game.GetComponentsInChildren<NightmareObstruction>().Count(o=>o.IsChain&&o.IsAnimating)==2,"Cut-chain motion missing");
                Place(game.Player,new Vector3(30,7.33f,30.2f));UpdateGame(game);Need(game.HasEvent("l5.gym_entered")&&game.TaskIndex==11,"Physical gym entry failed");
                Pick("medicine",inventory);Pick("coin.gym.entry",inventory);coinBank=PlayerPrefs.GetInt("NoWayOut.Coins");
                health.RestoreHealth(73);game.Player.FlashlightCharge=61;UpdateGame(game);game.Save();
                checkpointPosition=game.Player.transform.position;
                Need(game.TryNightmareSwitch(true)&&game.HasNightmareCheckpoint&&game.GymPowered&&game.TaskIndex==12,"Power/checkpoint task failed");
                Need(!exit.TrySubmit("3862"),"Powered exit bypassed unsolved gym puzzle");
                var button=terminal.GetComponentsInChildren<Transform>().First(t=>t.name=="Raised keypad button 3");terminal.GetComponent<NightmareKeypadMotion>().Press(3,"3");
                deadline=EditorApplication.timeSinceStartup+.12;stage=4;
                Debug.Log("[Level 5 flow] PASS: reopened chest, leading-zero vault, both reusable tools, animated Room 303 and paired gym obstructions, bell, physical gym entry and pre-power checkpoint.");
            }
            else if(stage==4&&EditorApplication.timeSinceStartup>=deadline)
            {
                var bell=game.GetComponentsInChildren<NightmareSwitch>().Single(s=>!s.IsPowerSwitch);
                Need(Quaternion.Angle(bell.Lever.localRotation,leverBefore)>3,"Bell lever did not animate");
                Need(game.NightmareSeconds<60&&game.NightmareSeconds>55,"Countdown not advancing normally");
                var button=terminal.GetComponentsInChildren<Transform>().First(t=>t.name=="Raised keypad button 3");
                terminal.GetComponent<NightmareKeypadMotion>().Press(3,"3");pauseSeconds=game.NightmareSeconds;pausedKeyPosition=button.localPosition;pausedKeyRotation=bell.Lever.localRotation;
                game.Player.SetPaused(true);deadline=EditorApplication.timeSinceStartup+.2;stage=6;
            }
            else if(stage==6&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(Mathf.Abs(game.NightmareSeconds-pauseSeconds)<.001f,"Paused countdown advanced");
                Need(Vector3.Distance(terminal.GetComponentsInChildren<Transform>().First(t=>t.name=="Raised keypad button 3").localPosition,pausedKeyPosition)<.0001f,"Paused keypad animated");
                game.Player.SetPaused(false);Need(!terminal.TrySubmit("0000"),"Wrong circuit accepted");terminal.CancelInput();
                savedSeconds=game.NightmareSeconds;game.Save();stage=7;Reload();
            }
            else if(stage==7)
            {
                Freeze(game);Need(game.GymPowered&&game.HasNightmareCheckpoint&&game.NightmareSeconds<=savedSeconds+.05f&&game.NightmareSeconds>savedSeconds-2,"Timed Continue lost remaining clock/checkpoint");
                Need(!Find("vault_scroll").gameObject.activeInHierarchy&&!Find("crowbar").gameObject.activeInHierarchy&&!Find("bolt_cutters").gameObject.activeInHierarchy&&!Find("car_key").gameObject.activeInHierarchy,"Claimed contents respawned");
                Need(game.GetComponentsInChildren<NightmareObstruction>().All(o=>!o.GetComponent<BoxCollider>().enabled),"Cleared obstruction collision restored");
                Need(health.CurrentHealth==73&&Mathf.Abs(game.Player.FlashlightCharge-61)<.1f,"Continue survival state failed");
                inventory.Remove("medicine");health.RestoreHealth(15);game.Player.FlashlightCharge=2;
                Place(game.Player,new Vector3(33,7.33f,33));
                typeof(LevelOneGame).GetField("nightmareSeconds",Private).SetValue(game,.01f);stage=8;
            }
            else if(stage==8&&!game.GymPowered)
            {
                Freeze(game);Need(game.TaskIndex==11&&game.GymUnlocked&&!game.HasEvent("l5.gym_power_on")&&!game.FinalPuzzleSolved,"Timeout did not reset only power/puzzle state");
                Need(health.CurrentHealth==73&&Mathf.Abs(game.Player.FlashlightCharge-61)<.1f&&inventory.Contains("medicine"),"Checkpoint did not restore survival/inventory");
                Need(Vector3.Distance(game.Player.transform.position,checkpointPosition)<.2f,"Checkpoint position not restored");
                Need(game.HasEvent("l5.bell_disabled")&&game.HasEvent("l5.gym_chains_cut")&&chest.IsOpen&&inventory.Contains("l5.bolt_cutters"),"Checkpoint lost quest/cleared world state");
                Need(PlayerPrefs.GetInt("NoWayOut.Coins")==coinBank,"Checkpoint duplicated persistent coins");
                Intact();Need(game.TryNightmareSwitch(true),"Checkpoint retry failed");
                terminal.Interact(inventory);Need(CodeLockInteractable.InputActive,"Powered terminal input did not open");
                // Exercise the same numeric-entry handler called by keyboard Update; hidden Editor hardware events use a separate input buffer.
                foreach(int digit in new[]{3,8,6,2})typeof(CodeLockInteractable).GetMethod("EnterDigit",Private).Invoke(terminal,new object[]{digit});
                Need(terminal.IsUnlocked&&game.FinalPuzzleSolved&&game.CanUnlockExit&&!CodeLockInteractable.InputActive,"Numeric-entry handler did not solve final circuit");
                Need(game.GetComponentsInChildren<LevelOnePatrol>().All(p=>p.Chasing),"Final pursuit did not alert real patrols");
                savedSeconds=game.NightmareSeconds;deadline=EditorApplication.timeSinceStartup+.2;stage=9;
                Debug.Log("[Level 5 flow] PASS: pause freezes countdown/animation, timed Continue retains checkpoint, timeout restores quest/world/survival state without duplicate coins, and numeric entry 3862 solves the gym circuit and alerts pursuit.");
            }
            else if(stage==9&&EditorApplication.timeSinceStartup>=deadline)
            {
                Need(Mathf.Abs(savedSeconds-game.NightmareSeconds)<.001f,"Puzzle clock continued during final return");
                var patrol=game.GetComponentsInChildren<LevelOnePatrol>().Single(p=>p.name.Contains("underground"));patrol.enabled=true;
                var agent=patrol.GetComponent<NavMeshAgent>();agent.isStopped=true;agent.Warp(new Vector3(7.9f,-2.80f,34));patrol.transform.rotation=Quaternion.identity;
                Place(game.Player,new Vector3(7.9f,-2.80f,36));health.RestoreHealth(100);deadline=EditorApplication.timeSinceStartup+5;stage=10;
            }
            else if(stage==10)
            {
                if(health.CurrentHealth==100){Need(EditorApplication.timeSinceStartup<deadline,"Parking pursuit failed to see/chase/damage");return;}
                Freeze(game);Need(health.CurrentHealth<100&&!game.Player.RunEnded,"Real parking encounter failed");
                Need(!exit.TrySubmit("3862"),"Exit opened without Ferdie");
                var rescue=game.GetComponentInChildren<FriendRescue>();rescue.Interact(inventory);Need(game.HasEvent(FriendRescue.Joined),"Ferdie did not join");
                Need(exit.TrySubmit("3862")&&!game.Player.RunEnded,"Exit code completed before crossing");
                Place(game.Player,new Vector3(2.18f,-2.80f,24.92f));deadline=EditorApplication.timeSinceStartup+.65;stage=11;
            }
            else if(stage==11&&EditorApplication.timeSinceStartup>=deadline)
            {
                if(game.Player.transform.position.z<26.3f){Move(game.Player,Vector2.up);Need(!game.Player.RunEnded,"Inward crossing awarded escape");return;}
                Need(!game.Player.RunEnded,"Outside approach awarded completion");stage=12;deadline=EditorApplication.timeSinceStartup+8;
            }
            else if(stage==12)
            {
                if(!game.Player.RunEnded){Need(EditorApplication.timeSinceStartup<deadline,"Physical underground crossing did not finish");Move(game.Player,Vector2.down);return;}
                Need(PlayerPrefs.GetInt("NoWayOut.CampaignComplete")==1&&PlayerPrefs.GetInt("NoWayOut.UnlockedLevel")==5,"Campaign completion or unlock cap failed");
                Need(!PlayerPrefs.HasKey(StringPrefs[4]),"Completed Nightmare run was not cleared");Intact();
                Need(CarEnding.Current!=null,"The car ending did not start");CarEnding.Current.Finish();
                Need(SafetyQuizScreen.Current!=null,"No safety quiz after the car ending");SafetyQuizScreen.Current.Skip();
                Need(UnityEngine.Object.FindFirstObjectByType<LevelCompleteScreen>()!=null,"No finish screen after the safety quiz");
                SceneManager.LoadScene("MainMenu");stage=13;
                Debug.Log("[Level 5 flow] PASS: stopped final timer, real parking-patrol pursuit/damage, directional CharacterController exit, campaign completion, five-level cap and earlier save isolation.");
            }
            else if(stage==14)
            {
                Freeze(game);Need(!game.Player.Restrained&&game.TaskIndex==0&&!inventory.Contains("l5.crowbar"),"Normal menu entry did not create a fresh Nightmare run");
                Need(PlayerPrefs.GetInt("NoWayOut.CampaignComplete")==1,"Replay erased campaign achievement");
                game.Capture();Need(game.Player.RunEnded,"Capture did not stop the run");
                typeof(LevelOneGame).GetMethod("Restart",Private).Invoke(game,null);stage=15;
            }
            else if(stage==15)
            {
                Need(!game.Player.Restrained&&game.TaskIndex==0&&inventory.ItemIds.Count==0,"Capture replay did not reset Nightmare only");Intact();
                Freeze(game);
                var closet=game.GetComponentsInChildren<HidingSpotInteractable>().First(s=>s.name.Contains("HRM")&&s.GetComponent<NightmareHidingMotion>()!=null);
                var point=(Transform)new SerializedObject(closet).FindProperty("exitPoint").objectReferenceValue;Place(game.Player,point.position);
                var view=(Transform)new SerializedObject(game.Player).FindProperty("viewTarget").objectReferenceValue;
                pauseSeconds=view.localPosition.y;closet.Interact(inventory);Need(game.Player.IsHiding,"Optional closet entry failed");
                deadline=EditorApplication.timeSinceStartup+.2;stage=16;
            }
            else if(stage==16&&EditorApplication.timeSinceStartup>=deadline)
            {
                var view=(Transform)new SerializedObject(game.Player).FindProperty("viewTarget").objectReferenceValue;
                Need(view.localPosition.y<pauseSeconds-.1f,"Hiding crouch did not animate");
                var closet=game.GetComponentsInChildren<HidingSpotInteractable>().First(s=>s.name.Contains("HRM")&&s.GetComponent<NightmareHidingMotion>()!=null);
                Need(closet.GetComponentsInChildren<Transform>().Any(t=>t.name=="Animated closet leaf hinge"&&Quaternion.Angle(t.localRotation,Quaternion.identity)>2),"Closet leaves did not animate");
                typeof(HidingSpotInteractable).GetMethod("Exit",Private).Invoke(closet,null);Need(!game.Player.IsHiding&&game.Player.GetComponent<CharacterController>().enabled,"Animated closet trapped player");
                NightmareMotion.UseSupply("medicine");Need(NightmareMotion.ActiveVisuals>0,"Supply-use geometry motion missing");
                Debug.Log("[Level 5 flow] PASSED: fourteen tasks, animated volumetric pickups/tools/boards/chains/switches/chest/closet/crouch/supplies, separate saves, 60-second pause/continue/timeout checkpoint, numeric-entry puzzle, six-patrol pursuit, physical escape, campaign menu and normal-menu/capture/replay entry. Numeric handler exercised directly; manual keyboard walkthrough remains separate.");Finish(0);
            }
        }
        catch(Exception error){Debug.LogException(error); Debug.Log("[check failed] " + error.Message);Finish(1);}
    }
    static void CheckMenu()
    {
        var menu=UnityEngine.Object.FindFirstObjectByType<MainMenuController>();if(menu==null)return;
        typeof(MainMenuController).GetMethod("RefreshLevelChoices",Private).Invoke(menu,null);
        var choices=new SerializedObject(menu).FindProperty("floorButtons");Need(choices.arraySize==5,"Five-level menu missing");
        var button=(Button)choices.GetArrayElementAtIndex(4).objectReferenceValue;Need(MenuCheck.Playable(menu,5)&&RunSelection.CanPlay(5),"Earned Nightmare unavailable");
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",4);typeof(MainMenuController).GetMethod("RefreshLevelChoices",Private).Invoke(menu,null);Need(!MenuCheck.Playable(menu,5)&&!RunSelection.CanPlay(5),"Unearned Nightmare playable");
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",5);Intact();
        menu.StartLevel(5);stage=14;
    }
    static void Finish(int code){finished=true;SessionState.SetInt(Active+".exit",code);EditorApplication.isPlaying=false;}
    static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Active,false))return;
        foreach(var key in StringPrefs.Concat(IntPrefs))
        {if(!SessionState.GetBool(Active+key+".has",false))PlayerPrefs.DeleteKey(key);else if(StringPrefs.Contains(key))PlayerPrefs.SetString(key,SessionState.GetString(Active+key,""));else PlayerPrefs.SetInt(key,int.Parse(SessionState.GetString(Active+key,"0")));}
        PlayerPrefs.Save();SessionState.SetBool(Active,false);Debug.Log("[check result] " + Active + " exit=" + SessionState.GetInt(Active + ".exit", 1)); if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}
