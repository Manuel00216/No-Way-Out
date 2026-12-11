using System;
using System.Linq;
using System.Reflection;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class LevelThreePlayCheck
{
    const string Active="LevelThreePlayCheck.Active";
    static readonly string[] Prefs={LevelOneGame.SaveKey,LevelOneGame.SaveKeyForLevel(2),LevelOneGame.SaveKeyForLevel(3),"NoWayOut.UnlockedLevel","NoWayOut.ActiveRunLevel","HollowHalls.HasSave"};
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static int stage;static double deadline;static bool finished;
    static LevelThreePlayCheck(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=StateChanged;}
    public static void Run()
    {
        for(int i=0;i<Prefs.Length;i++){SessionState.SetBool(Active+i+".has",PlayerPrefs.HasKey(Prefs[i]));SessionState.SetString(Active+i+".value",i<3?PlayerPrefs.GetString(Prefs[i],""):PlayerPrefs.GetInt(Prefs[i]).ToString());}
        PlayerPrefs.SetString(Prefs[0],"qa-preserve-easy-save");PlayerPrefs.SetString(Prefs[1],"qa-preserve-medium-save");
        PlayerPrefs.SetString(Prefs[2],JsonUtility.ToJson(new LevelOneGame.RunSave{level=3,position=new Vector3(25,7.34f,20)}));
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",5);SessionState.SetBool(Active,true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelThreeInstaller.ScenePath);UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static void Need(bool value,string reason){if(!value)throw new Exception(reason); StepCheck.Verify();}
    static void Pick(string suffix,PlayerInventory inventory)
    {
        string id="l3."+suffix;var item=UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(p=>p.ItemId==id);
        Need(item.gameObject.activeInHierarchy,"Required item hidden: "+id);item.Interact(inventory);Need(inventory.Contains(id),"Pickup failed: "+id);
    }
    static void Place(FirstPersonMotor player,Vector3 p,float yaw=0)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));cc.enabled=true;Physics.SyncTransforms();cc.Move(Vector3.down*.15f);}
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||finished)return;
        try
        {
            if(stage==8){CheckMenu();return;}
            var game=LevelOneGame.Instance;if(game==null||!game.Ready)return;game.Player.SetPaused(false);
            var inventory=game.Player.GetComponent<PlayerInventory>();var locks=game.GetComponentsInChildren<CodeLockInteractable>(true);
            var exit=locks.Single(k=>k.FinishesRoute);var vault=locks.Single(k=>!k.FinishesRoute);
            var dean=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Single(d=>d.name=="Door_dean hinge");
            var room304=game.GetComponentsInChildren<SwingDoorInteractable>().Single(d=>d.name=="Door_L3_Room 304");
            if(stage==0)
            {
                Need(game.LevelNumber==3&&game.TaskIndex==0&&game.Player.Restrained,"Hard opening incorrect");
                Need(Vector3.Distance(game.Player.transform.position,LevelOneGame.Room101Start)<.2f,"Hard began outside Room 101");
                Need(!game.TryUnlockSecondFloor()&&!game.TrySecureClimbingAnchor()&&!exit.TrySubmit("5284"),"Profile unlock bypassed active-run requirements");
                game.RecordEvent("l3.third_floor_entered");Need(!game.HasEvent("l3.third_floor_entered"),"Locked third-floor arrival was credited");
                Need(!game.GetComponentsInChildren<PickupInteractable>(true).Single(p=>p.ItemId=="l3.rope").gameObject.activeInHierarchy,"Vault contents exposed while locked");
                UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);Need(!game.Player.Restrained,"E release failed");
                var roomDoors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_room101")).ToArray();
                Need(roomDoors.Length==2,"Room 101 doors missing");foreach(var d in roomDoors){d.Interact(inventory);Need(!d.IsOpen,"Room 101 opened without key");}
                Pick("room101_key",inventory);foreach(var d in roomDoors)d.Interact(inventory);game.RecordEvent("l3.room101_exited");Need(game.TaskIndex==1,"Opening objective failed");
                Pick("exit_directions",inventory);Need(game.TaskIndex==1,"Early Registrar evidence skipped tasks");
                dean.Interact(inventory);room304.Interact(inventory);Need(!dean.IsOpen&&!room304.IsOpen,"A destination door opened without its labelled key");
                Pick("guidance_note",inventory);Need(!game.TryUnlockSecondFloor(),"Guidance alone opened the stairs");var clueDoors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_L2_High Sage Lab_")).ToArray();foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.Length>0&&clueDoors.All(d=>!d.IsOpen)&&!game.ClueRoomOpened,"High Sage Lab opened without the second-floor key");Pick("second_floor_key",inventory);Need(game.TryUnlockSecondFloor(),"Admission key failed");foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.All(d=>d.IsOpen)&&game.ClueRoomOpened,"Second-floor key did not open High Sage Lab");
                Need(game.GetComponentsInChildren<FloorAccessInteractable>().Length==0,"The curved stair did not unlock");Need(!game.TrySecureClimbingAnchor(),"Anchor worked without tools");
                Place(game.Player,new Vector3(25,7.34f,20));typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);Need(game.Player.transform.position.y<4.65f&&!game.HasEvent("l3.third_floor_entered"),"Vertical bypass recovery failed before tools");
                Place(game.Player,new Vector3(9,-3.5f,35));typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);Need(game.Player.transform.position.y>=-.65f,"Underground bypass recovery failed");
                Place(game.Player,new Vector3(16.5f,3.84f,35.8f));stage=1;deadline=EditorApplication.timeSinceStartup+8;
                Debug.Log("[Level 3 play check] PASS: Room 101, reusable doors, Admission access, early discovery, both destination locks and active-run scope isolation with profile unlock 5.");
            }
            else if(stage==1)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Second-floor arrival not recorded");if(!game.HasEvent("l3.second_floor_entered")){game.Player.GetComponent<CharacterController>().Move(Vector3.down*.02f);return;}
                Need(game.TaskIndex==2,"Second-floor task did not advance");
                Need(!vault.TrySubmit("1111")&&vault.TrySubmit("3068"),"Vault code or early correct solution failed");
                Pick("rope",inventory);Need(!game.TrySecureClimbingAnchor(),"One tool bypassed third-floor lock");Pick("grappling_hook",inventory);
                Need(!exit.TrySubmit("5284"),"Early vault solve bypassed investigation/hiding");
                Place(game.Player,new Vector3(3.7f,3.84f,33.35f));GameObject.Find("Room 201 hiding closet").GetComponent<HidingSpotInteractable>().Interact(inventory);Need(game.Player.IsHiding,"Room 201 closet failed");
                stage=2;deadline=EditorApplication.timeSinceStartup+75;
            }
            else if(stage==2)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Four real patrols never allowed a safe hiding exit");if(!game.HidingSafe)return;
                typeof(HidingSpotInteractable).GetMethod("Exit",Private).Invoke(GameObject.Find("Room 201 hiding closet").GetComponent<HidingSpotInteractable>(),null);
                Need(!game.Player.IsHiding&&game.HasEvent("l3.upstairs_hide_complete"),"Real hiding encounter did not complete");
                Pick("vault_scroll",inventory);Need(game.TaskIndex==3,"High Sage scroll did not advance");Pick("lab_record",inventory);Need(game.TaskIndex==4,"Early collected vault tools did not count");
                Need(game.TrySecureClimbingAnchor()&&game.TrySecureClimbingAnchor(),"Anchor failed or repeated interaction was unsafe");
                Need(inventory.Contains("l3.rope")&&inventory.Contains("l3.grappling_hook"),"Installing tools consumed quest inventory");
                Need(game.GetComponentsInChildren<BoxCollider>().Count(c=>c.name.StartsWith("Gate "))==4,"Both third-floor approaches did not open or permanent scope gates changed");
                var expectedSafe=JsonUtility.FromJson<LevelOneGame.RunSave>(PlayerPrefs.GetString(Prefs[2])).position;
                Place(game.Player,new Vector3(30,7.34f,38));typeof(LevelOneGame).GetMethod("Update",Private).Invoke(game,null);Need(Vector3.Distance(game.Player.transform.position,expectedSafe)<.2f,"Gym bypass did not return to the last safe position after earning third-floor access");
                Need(GameObject.Find("Secured rope and hook")!=null,"Secured equipment is not visible");Need(game.TaskIndex==4,"Anchor installation credited third-floor arrival before travel");
                Place(game.Player,new Vector3(25,7.34f,20));stage=3;deadline=EditorApplication.timeSinceStartup+8;
                Debug.Log("[Level 3 play check] PASS: live four-patrol hiding, early vault solution, two-tool requirement, idempotent installation, visible equipment and shared third-floor unlock.");
            }
            else if(stage==3)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Third-floor arrival not recorded");if(!game.HasEvent("l3.third_floor_entered")){game.Player.GetComponent<CharacterController>().Move(Vector3.down*.02f);return;}
                Need(game.TaskIndex==5,"Third-floor arrival task failed");Pick("deans_office_key",inventory);Pick("avr_note",inventory);Need(game.TaskIndex==6,"Room 301/AVR evidence did not advance");
                Pick("room304_key",inventory);Need(game.TaskIndex==7,"Library spare key failed");room304.Interact(inventory);Need(game.HasEvent("l3.room304_unlocked"),"Room 304 door event failed");Pick("exit_scroll",inventory);Need(game.TaskIndex==8,"Room 304 scroll failed");
                dean.Interact(inventory);Need(game.HasEvent("l3.deans_office_unlocked"),"Dean's third-floor key failed downstairs");Pick("deans_records",inventory);Need(game.TaskIndex==9,"Colour evidence and earlier Registrar find did not complete investigation");
                game.Player.GetComponent<PlayerHealth>().RestoreHealth(73);game.Player.FlashlightCharge=42;game.Save();
                Need(PlayerPrefs.GetString(Prefs[0])=="qa-preserve-easy-save"&&PlayerPrefs.GetString(Prefs[1])=="qa-preserve-medium-save","Hard overwrote an earlier level's save");
                stage=4;SceneManager.LoadScene("Level3Hard");
            }
            else if(stage==4)
            {
                Need(game.TaskIndex==9&&game.SecondFloorUnlocked&&game.ThirdFloorUnlocked&&vault.IsUnlocked&&!game.Player.Restrained,"Hard objective/tool/gate state did not restore");
                Need(GameObject.Find("Secured rope and hook")!=null&&room304.IsUnlocked&&dean.IsUnlocked,"Installed tools or destination locks failed to restore");
                Need(inventory.Contains("l3.exit_scroll")&&inventory.Clues.Count>=6,"Clues/inventory did not restore");
                Need(game.Player.transform.position.y>7.1f&&game.Player.transform.position.y<7.8f,"Third-floor position did not restore");
                Need(game.Player.GetComponent<PlayerHealth>().CurrentHealth==73&&Mathf.Abs(game.Player.FlashlightCharge-42)<.01f,"Survival values did not restore");
                foreach(var id in new[]{"rope","grappling_hook"})Need(!game.GetComponentsInChildren<PickupInteractable>(true).Single(p=>p.ItemId=="l3."+id).gameObject.activeSelf,"Vault tool respawned: "+id);
                Need(RunSelection.SavedLevel==3,"Continue selected wrong level");Need(!exit.TrySubmit("0000")&&exit.TrySubmit("5284"),"Final colour code failed");Need(!game.Player.RunEnded,"Keypad finished before exit crossing");
                PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",3);Need(!game.ExitGate.activeSelf,"The final code did not open the gate");StairWalk.Begin(game);stage=5;deadline=EditorApplication.timeSinceStartup+40;
                Debug.Log("[Level 3 play check] PASS: ten-task dependency chain, Library backtrack, Room 304/Dean locks, third-floor Continue, secured tools, claimed vault contents, survival state and save isolation.");
            }
            else if(stage==5)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Walking down the stairs did not finish Hard; stopped at "+game.Player.transform.position);
                if(!game.Player.RunEnded){StairWalk.Walk(game);return;}
                Need(game.Player.transform.position.y<-2f,"Hard finished before reaching the basement");
                Need(game.TaskIndex==10&&PlayerPrefs.GetInt("NoWayOut.UnlockedLevel")==4,"Physical exit did not unlock Level 4");
                Need(!PlayerPrefs.HasKey(Prefs[2])&&PlayerPrefs.GetString(Prefs[0])=="qa-preserve-easy-save"&&PlayerPrefs.GetString(Prefs[1])=="qa-preserve-medium-save","Completion damaged another save slot");
                stage=6;SceneManager.LoadScene("Level3Hard");
            }
            else if(stage==6){Need(game.TaskIndex==0&&game.Player.Restrained&&!game.ThirdFloorUnlocked,"Replay retained quest progress");game.Player.GetComponent<PlayerHealth>().ApplyDamage(100);stage=7;}
            else if(stage==7){if(!game.Player.RunEnded)return;PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",2);stage=8;SceneManager.LoadScene("MainMenu");}
            else if(stage==9){Need(game.LevelNumber==3&&game.TaskIndex==0&&game.Player.Restrained,"Hard menu entry wrong");Debug.Log("[Level 3 play check] PASSED: ten-task route, real four-patrol hiding, two-tool gate, all lock dependencies, three-floor save/continue, actual exit crossing, Level 4 unlock, capture/replay and unlock-aware Hard menu. Quest collection/room travel scripted; continuous physical travel verified separately.");Finish(0);}
        }
        catch(Exception error){Debug.LogException(error); Debug.Log("[check failed] " + error.Message);Finish(1);}
    }
    static void CheckMenu()
    {
        var menu=UnityEngine.Object.FindFirstObjectByType<MainMenuController>();if(menu==null)return;
        var choices=new SerializedObject(menu).FindProperty("floorButtons");Need(choices.arraySize==5,"Missing level choices");var hard=(Button)choices.GetArrayElementAtIndex(2).objectReferenceValue;
        Need(!MenuCheck.Playable(menu, 3)&&!RunSelection.CanPlay(3),"Hard playable before Medium completion");PlayerPrefs.SetInt("NoWayOut.UnlockedLevel",3);typeof(MainMenuController).GetMethod("RefreshLevelChoices",Private).Invoke(menu,null);
        Need(MenuCheck.Playable(menu, 3)&&RunSelection.CanPlay(3),"Earned Hard remains locked");for(int i=3;i<5;i++)Need(!MenuCheck.Playable(menu, i + 1),"Unimplemented later level playable");menu.StartLevel(3);stage=9;
    }
    static void Finish(int code){finished=true;SessionState.SetInt(Active+".exit",code);EditorApplication.isPlaying=false;}
    static void StateChanged(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Active,false))return;
        for(int i=0;i<Prefs.Length;i++){if(!SessionState.GetBool(Active+i+".has",false))PlayerPrefs.DeleteKey(Prefs[i]);else if(i<3)PlayerPrefs.SetString(Prefs[i],SessionState.GetString(Active+i+".value",""));else PlayerPrefs.SetInt(Prefs[i],int.Parse(SessionState.GetString(Active+i+".value","0")));}
        PlayerPrefs.Save();SessionState.SetBool(Active,false);Debug.Log("[check result] " + Active + " exit=" + SessionState.GetInt(Active + ".exit", 1)); if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}
