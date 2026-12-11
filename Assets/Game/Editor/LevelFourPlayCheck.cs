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
public static class LevelFourPlayCheck
{
    const string Active = "LevelFourPlayCheck.Active";
    static readonly string[] Prefs = { LevelOneGame.SaveKey, LevelOneGame.SaveKeyForLevel(2), LevelOneGame.SaveKeyForLevel(3), LevelOneGame.SaveKeyForLevel(4), "NoWayOut.UnlockedLevel", "NoWayOut.ActiveRunLevel", "HollowHalls.HasSave" };
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static int stage;
    static double deadline;
    static double gateReadyAt;
    static bool finished;
    static LevelFourPlayCheck() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += StateChanged; }
    public static void Run()
    {
        for (int i=0;i<Prefs.Length;i++)
        {
            SessionState.SetBool(Active+i+".has",PlayerPrefs.HasKey(Prefs[i]));
            SessionState.SetString(Active+i+".value",i<4?PlayerPrefs.GetString(Prefs[i],""):PlayerPrefs.GetInt(Prefs[i]).ToString());
        }
        for (int i=0;i<3;i++) PlayerPrefs.SetString(Prefs[i],"qa-preserve-level-"+(i+1));
        PlayerPrefs.SetString(Prefs[3],JsonUtility.ToJson(new LevelOneGame.RunSave { level=4,position=new Vector3(7.9f,-2.8f,34) }));
        PlayerPrefs.SetInt(Prefs[4],5); SessionState.SetBool(Active,true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelFourInstaller.ScenePath); UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static void Need(bool value,string reason) { if (!value) throw new Exception(reason);  StepCheck.Verify();}
    static PickupInteractable Find(string suffix) => UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(p=>p.ItemId=="l4."+suffix);
    static void Pick(string suffix,PlayerInventory inventory)
    { var item=Find(suffix); Need(item.gameObject.activeInHierarchy,"Required pickup hidden: "+suffix); item.Interact(inventory); Need(inventory.Contains("l4."+suffix),"Pickup failed: "+suffix); }
    static SwingDoorInteractable Door(string name) => UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Single(d=>d.name==name);
    static void Place(FirstPersonMotor player,Vector3 position,float yaw=0)
    { var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));cc.enabled=true;Physics.SyncTransforms();cc.Move(Vector3.down*.15f); }
    static void Freeze(LevelOneGame game)
    { foreach (var p in game.GetComponentsInChildren<LevelOnePatrol>()) { p.enabled=false;var a=p.GetComponent<NavMeshAgent>();if(a.isOnNavMesh)a.isStopped=true; } }
    static void Move(FirstPersonMotor player,Vector2 direction)
    { for(int i=0;i<5;i++) typeof(FirstPersonMotor).GetMethod("MovePlayer",Private).Invoke(player,new object[]{direction,false,1f/60f}); }
    static void PreviousSavesIntact()
    { for(int i=0;i<3;i++) Need(PlayerPrefs.GetString(Prefs[i])=="qa-preserve-level-"+(i+1),"Extreme damaged level "+(i+1)+" save"); }
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||finished)return;
        try
        {
            if(stage==12){CheckMenu();return;}
            var game=LevelOneGame.Instance;if(game==null||!game.Ready)return;game.Player.SetPaused(false);
            var inventory=game.Player.GetComponent<PlayerInventory>();
            var locks=game.GetComponentsInChildren<CodeLockInteractable>(true);var vault=locks.Single(k=>!k.FinishesRoute);var exit=locks.Single(k=>k.FinishesRoute);
            var container=game.GetComponentInChildren<ParkingContainerInteractable>();
            if(stage==0)
            {
                Need(game.LevelNumber==4&&game.TaskIndex==0&&game.Player.Restrained,"Extreme opening incorrect");
                Need(Vector3.Distance(game.Player.transform.position,LevelOneGame.Room101Start)<.2f,"Stale underground save moved the restrained opening");
                Need(!game.TryUnlockSecondFloor()&&!game.TryUnlockExtremeArea(3)&&!game.TryUnlockExtremeArea(-1),"Later profile unlock bypassed run keys");
                Need(!game.TryRemoveBoards("l4.room303_boards_removed")&&!game.TryRemoveBoards("l4.underground_exit_boards_removed")&&!game.TrySearchParkingContainer(),"Fresh restrained run bypassed obstruction/search rules");
                Need(!exit.TrySubmit("9164")&&!Find("crowbar").gameObject.activeInHierarchy&&!Find("vault_scroll").gameObject.activeInHierarchy,"Exit or hidden quest contents exposed early");
                UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);Need(!game.Player.Restrained,"Contextual release failed");
                var roomDoors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_room101")).ToArray();
                Need(roomDoors.Length==2,"Room 101 door pair missing");foreach(var d in roomDoors){d.Interact(inventory);Need(!d.IsOpen,"Room 101 opened without key");}
                Pick("room101_key",inventory);foreach(var d in roomDoors)d.Interact(inventory);game.RecordEvent("l4.room101_exited");
                var parkingPatrol=game.GetComponentsInChildren<LevelOnePatrol>().Single(p=>p.name.Contains("underground stair patrol"));
                typeof(LevelOnePatrol).GetMethod("Update",Private).Invoke(parkingPatrol,null);Need(parkingPatrol.transform.position.y<-2f,"Basement patrol is not walking its own floor");
                Freeze(game);
                Pick("guidance_note",inventory);var dean=Door("Door_dean hinge");dean.Interact(inventory);Need(!dean.IsOpen,"Dean opened without its room key");
                Pick("deans_office_key",inventory);dean.Interact(inventory);Need(game.HasEvent("l4.deans_office_unlocked"),"Dean door event missing");
                Need(!game.TryUnlockSecondFloor(),"Dean's room key replaced the separate access key");var clueDoors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_L2_Library_")).ToArray();foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.Length>0&&clueDoors.All(d=>!d.IsOpen)&&!game.ClueRoomOpened,"Library opened without the second-floor key");Pick("second_floor_key",inventory);Need(game.TryUnlockSecondFloor(),"Second-floor access failed");foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.All(d=>d.IsOpen)&&game.ClueRoomOpened,"Second-floor key did not open Library");Need(game.TaskIndex==1,"Task 1 failed");
                Place(game.Player,new Vector3(25,7.34f,20));typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);Need(game.Player.transform.position.y<4.65f,"Premature third-floor bypass was not recovered");
                Place(game.Player,new Vector3(7.9f,-2.8f,34));typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);Need(game.Player.transform.position.y>=-.65f,"Premature underground bypass was not recovered");
                Place(game.Player,new Vector3(16.5f,3.84f,35.8f));stage=1;deadline=EditorApplication.timeSinceStartup+8;
                Debug.Log("[Level 4 flow] PASS: fresh Room 101, both door locks, distinct Dean/access keys, profile-5 gate isolation, underground/third-floor recovery and stair patrol kept above the locked basement.");
            }
            else if(stage==1)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Second-floor arrival not recorded");if(!game.HasEvent("l4.second_floor_entered")){game.Player.GetComponent<CharacterController>().Move(Vector3.down*.02f);return;}
                Pick("library_route_note",inventory);Pick("station_order",inventory);Need(game.TaskIndex==1,"Early station record skipped current task");
                Need(!game.TryUnlockExtremeArea(3),"Third floor opened without Room 208's key");Pick("third_floor_key",inventory);Need(game.TaskIndex==2,"Room 208 route failed");
                var stock=Door("Door_stock hinge");stock.Interact(inventory);Need(!stock.IsOpen,"Stock Room opened without key");Pick("stock_room_key",inventory);stock.Interact(inventory);Need(game.HasEvent("l4.stock_room_unlocked"),"Stock Room door event missing");
                Pick("underground_key",inventory);Need(game.TaskIndex==3,"Administration/Stock Room chain failed");
                Need(game.TryUnlockExtremeArea(3),"Third-floor key failed");Need(!game.HasEvent("l4.third_floor_entered"),"Key interaction credited travel before arrival");
                Place(game.Player,new Vector3(25.45f,7.34f,21));stage=2;deadline=EditorApplication.timeSinceStartup+8;
            }
            else if(stage==2)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Third-floor arrival not recorded");if(!game.HasEvent("l4.third_floor_entered")){game.Player.GetComponent<CharacterController>().Move(Vector3.down*.02f);return;}
                Pick("parking_search_note",inventory);Need(game.TaskIndex==4,"Room 301 parking clue failed");Need(game.TryUnlockExtremeArea(-1),"Underground key failed");
                Need(game.GetComponentsInChildren<BoxCollider>().Count(c=>c.name.StartsWith("Gate "))==2,"Not all key approaches cleared or a gym gate was removed");
                Need(!game.TrySecureClimbingAnchor(),"Hard's rope action remains enabled in Extreme");
                Place(game.Player,new Vector3(7.9f,-2.79f,34));stage=3;deadline=EditorApplication.timeSinceStartup+8;
            }
            else if(stage==3)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Physical underground arrival not recorded");if(!game.HasEvent("l4.underground_entered")){game.Player.GetComponent<CharacterController>().Move(Vector3.down*.02f);return;}
                Need(!inventory.Contains("l4.crowbar")&&!container.IsOpen,"Container fixture wrong");container.Interact(inventory);
                Need(container.IsOpen&&game.HasEvent("l4.parking_container_opened")&&Find("vault_scroll").gameObject.activeInHierarchy,"Container required an extra key/tool or failed to reveal its clue");
                Need(!game.TryRemoveBoards("l4.room303_boards_removed"),"Container opening awarded the crowbar");game.Save();stage=4;SceneManager.LoadScene("Level4Extreme");
                Debug.Log("[Level 4 flow] PASS: Room 208 key, Administration/Stock Room keys, physical floor events, both underground approaches, permanent gym scope and tool-free chest search; reloading opened/unclaimed chest.");
            }
            else if(stage==4)
            {
                Freeze(game);Need(game.TaskIndex==4&&game.UndergroundUnlocked&&container.IsOpen&&Find("vault_scroll").gameObject.activeInHierarchy,"Opened chest/unclaimed clue did not restore");
                Need(game.Player.transform.position.y<-2.35f&&game.Player.transform.position.y>-3.15f,"Parking save position did not restore");Pick("vault_scroll",inventory);Need(game.TaskIndex==4,"Scroll replaced mandatory exit discovery");
                Place(game.Player,new Vector3(2.18f,-2.79f,27.4f));stage=5;deadline=EditorApplication.timeSinceStartup+8;
            }
            else if(stage==5)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Physical boarded-exit discovery did not fire");if(!game.HasEvent("l4.underground_exit_discovered")){game.Player.GetComponent<CharacterController>().Move(Vector3.down*.02f);return;}
                Need(game.TaskIndex==5,"Parking objective did not complete");Need(!vault.TrySubmit("1111")&&vault.TrySubmit("6382"),"Finance station code failed");Pick("crowbar",inventory);Need(game.TaskIndex==6,"Earlier station-order discovery was not credited");
                Pick("maintenance_note",inventory);Need(game.TaskIndex==7,"Registrar directions failed");
                Need(game.TryRemoveBoards("l4.room303_boards_removed")&&game.TryRemoveBoards("l4.room303_boards_removed"),"Room 303 board action failed/idempotency broken");
                Need(game.GetComponentsInChildren<BoardObstructionInteractable>().Length==1&&game.GetComponentsInChildren<BoardObstructionInteractable>().Single().RemovalEvent=="l4.underground_exit_boards_removed","One crowbar action cleared the other obstruction");
                Door("Door_L4_Room 303").Interact(inventory);Pick("exit_scroll",inventory);Need(game.TaskIndex==8,"Room 303 exit scroll failed");
                Pick("library_priorities",inventory);Need(game.TaskIndex==9,"Library priorities failed");Pick("lab_priorities",inventory);Need(game.TaskIndex==10,"Laboratory priorities failed");
                Need(!exit.TrySubmit("9164"),"Exit accepted its code before boards were removed");Need(game.TryRemoveBoards("l4.underground_exit_boards_removed"),"Exit boards failed");Need(game.TaskIndex==11&&inventory.Contains("l4.crowbar"),"Second obstruction consumed the crowbar or failed to advance");
                Need(game.GetComponentsInChildren<BoardObstructionInteractable>().Length==0,"Cleared board collision roots remain active");
                var expectedSafe=JsonUtility.FromJson<LevelOneGame.RunSave>(PlayerPrefs.GetString(Prefs[3])).position;
                Place(game.Player,new Vector3(30,7.34f,38));typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);Need(Vector3.Distance(game.Player.transform.position,expectedSafe)<.2f,"Gym bypass did not recover to the last safe position");
                game.Player.GetComponent<PlayerHealth>().RestoreHealth(73);game.Player.FlashlightCharge=42;game.Save();PreviousSavesIntact();stage=6;SceneManager.LoadScene("Level4Extreme");
                Debug.Log("[Level 4 flow] PASS: underground discovery, 12-task dependencies, vault, independent/idempotent board removal, reusable crowbar, evacuation evidence and gym recovery; reloading fully cleared run.");
            }
            else if(stage==6)
            {
                Freeze(game);Need(game.TaskIndex==11&&game.SecondFloorUnlocked&&game.ThirdFloorUnlocked&&game.UndergroundUnlocked&&vault.IsUnlocked,"Extreme route/access/vault did not restore");
                Need(container.IsOpen&&!Find("vault_scroll").gameObject.activeSelf&&!Find("crowbar").gameObject.activeSelf,"Collected container/vault content respawned");
                Need(game.GetComponentsInChildren<BoardObstructionInteractable>().Length==0&&Door("Door_L4_Room 303").IsOpen,"Removed boards or Room 303 door failed to restore");
                Need(inventory.Clues.Count>=9&&inventory.Contains("l4.crowbar")&&RunSelection.SavedLevel==4,"Journal/tools/Continue selection did not restore");
                Need(game.Player.GetComponent<PlayerHealth>().CurrentHealth==73&&Mathf.Abs(game.Player.FlashlightCharge-42)<.01f,"Survival state did not restore");PreviousSavesIntact();
                Place(game.Player,new Vector3(7.9f,-2.79f,34));
                var patrol=game.GetComponentsInChildren<LevelOnePatrol>().Single(p=>p.name.Contains("underground stair patrol"));var agent=patrol.GetComponent<NavMeshAgent>();
                Need(agent.Warp(new Vector3(7.9f,-2.85f,35.1f)),"Parking patrol warp fixture not navigable");patrol.transform.rotation=Quaternion.LookRotation(game.Player.transform.position-patrol.transform.position);patrol.enabled=true;
                stage=7;deadline=EditorApplication.timeSinceStartup+8;
            }
            else if(stage==7)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Unlocked parking patrol did not perceive/attack nearby player");
                var patrol=game.GetComponentsInChildren<LevelOnePatrol>().Single(p=>p.name.Contains("underground stair patrol"));if(!patrol.Chasing||game.Player.GetComponent<PlayerHealth>().CurrentHealth>=73)return;
                Freeze(game);game.Player.GetComponent<PlayerHealth>().RestoreHealth(73);
                Need(!exit.TrySubmit("0000")&&exit.TrySubmit("9164"),"Final priority code failed");Need(!game.Player.RunEnded,"Keypad completed without physical crossing");PlayerPrefs.SetInt(Prefs[4],4);
                Place(game.Player,new Vector3(2.18f,-2.41f,24.5f));stage=8;deadline=EditorApplication.timeSinceStartup+25;gateReadyAt=EditorApplication.timeSinceStartup+.6;
                Debug.Log("[Level 4 flow] PASS: four-floor Continue, both cleared board states, lid/claimed-item persistence, keys/doors, independent saves and a real unlocked parking-patrol sight/damage encounter. Testing the directional exit from the outside first.");
            }
            else if(stage==8)
            {
                if(EditorApplication.timeSinceStartup<gateReadyAt)return; // Fixed-step test walking must wait for the real-time door hinge.
                Need(EditorApplication.timeSinceStartup<deadline,"Could not walk inward through unlocked underground gate");Need(!game.Player.RunEnded,"Approaching exit from outside completed the run");
                if(game.Player.transform.position.z<26.15f){Move(game.Player,Vector2.up);return;}
                stage=9;deadline=EditorApplication.timeSinceStartup+20;
            }
            else if(stage==9)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Parking-to-ramp crossing did not complete Extreme: position="+game.Player.transform.position+" task="+game.TaskIndex+" codeUnlocked="+exit.IsUnlocked+" door="+Door("Extreme underground exit hinge").IsOpen);if(!game.Player.RunEnded){Move(game.Player,Vector2.down);return;}
                Need(game.TaskIndex==12&&PlayerPrefs.GetInt(Prefs[4])==5,"Physical underground escape failed to unlock Level 5");Need(!PlayerPrefs.HasKey(Prefs[3]),"Extreme save not cleared on completion");PreviousSavesIntact();
                stage=10;SceneManager.LoadScene("Level4Extreme");
                Debug.Log("[Level 4 flow] PASS: correct code, inward crossing denial, actual CharacterController parking-to-ramp escape, Level 5 profile unlock and Extreme-only save cleanup.");
            }
            else if(stage==10)
            { Freeze(game);Need(game.TaskIndex==0&&game.Player.Restrained&&!game.UndergroundUnlocked,"Fresh replay retained progress");game.Player.GetComponent<PlayerHealth>().ApplyDamage(100);stage=11;deadline=EditorApplication.timeSinceStartup+8; }
            else if(stage==11)
            { Need(EditorApplication.timeSinceStartup<deadline,"Capture did not trigger");if(!game.Player.RunEnded)return;PlayerPrefs.SetInt(Prefs[4],3);stage=12;SceneManager.LoadScene("MainMenu"); }
            else if(stage==13)
            { Need(game.LevelNumber==4&&game.TaskIndex==0&&game.Player.Restrained,"Extreme menu loaded wrong run");Debug.Log("[Level 4 flow] PASSED: all twelve tasks, four-floor keys/saves, container search, independent crowbar obstructions, real parking AI, directional physical exit, Level 5 unlock, replay/capture and unlock-aware menu. Quest collection/travel scripted; full collision traversal verified separately.");Finish(0); }
        }
        catch(Exception error){Debug.LogException(error); Debug.Log("[check failed] " + error.Message);Finish(1);}
    }
    static void CheckMenu()
    {
        var menu=UnityEngine.Object.FindFirstObjectByType<MainMenuController>();if(menu==null)return;
        var choices=new SerializedObject(menu).FindProperty("floorButtons");Need(choices.arraySize==5,"Level menu incomplete");var extreme=(Button)choices.GetArrayElementAtIndex(3).objectReferenceValue;
        Need(!MenuCheck.Playable(menu, 4)&&!RunSelection.CanPlay(4),"Extreme playable before Hard completion");PlayerPrefs.SetInt(Prefs[4],4);typeof(MainMenuController).GetMethod("RefreshLevelChoices",Private).Invoke(menu,null);
        Need(MenuCheck.Playable(menu, 4)&&RunSelection.CanPlay(4),"Earned Extreme remains locked");Need(!MenuCheck.Playable(menu, 5)&&!RunSelection.CanPlay(5),"Unearned Nightmare is playable");
        PlayerPrefs.SetInt(Prefs[4],5);typeof(MainMenuController).GetMethod("RefreshLevelChoices",Private).Invoke(menu,null);
        Need(MenuCheck.Playable(menu, 5)&&RunSelection.CanPlay(5),"Earned Nightmare remains locked");menu.StartLevel(4);stage=13;
    }
    static void Finish(int code){finished=true;SessionState.SetInt(Active+".exit",code);EditorApplication.isPlaying=false;}
    static void StateChanged(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Active,false))return;
        for(int i=0;i<Prefs.Length;i++)
        { if(!SessionState.GetBool(Active+i+".has",false))PlayerPrefs.DeleteKey(Prefs[i]);else if(i<4)PlayerPrefs.SetString(Prefs[i],SessionState.GetString(Active+i+".value",""));else PlayerPrefs.SetInt(Prefs[i],int.Parse(SessionState.GetString(Active+i+".value","0"))); }
        PlayerPrefs.Save();SessionState.SetBool(Active,false);Debug.Log("[check result] " + Active + " exit=" + SessionState.GetInt(Active + ".exit", 1)); if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}
