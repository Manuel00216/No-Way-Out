using System;
using System.Linq;
using System.Reflection;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LevelOnePlayCheck
{
    const string Active = "LevelOnePlayCheck.Active";
    static int stage;
    static double deadline;
    static bool finished;
    static readonly string[] Prefs = { LevelOneGame.SaveKey, "HollowHalls.HasSave", "NoWayOut.UnlockedLevel", "NoWayOut.ActiveRunLevel" };
    static LevelOnePlayCheck() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += StateChanged; }
    public static void Run()
    {
        HollowHalls.Editor.LevelOneInstaller.Validate();
        for (int i=0;i<Prefs.Length;i++)
        {
            SessionState.SetBool(Active+i+".has", PlayerPrefs.HasKey(Prefs[i]));
            SessionState.SetString(Active+i+".value", i==0?PlayerPrefs.GetString(Prefs[i]):PlayerPrefs.GetInt(Prefs[i]).ToString());
        }
        // Reproduce the reported upstairs start, including a stale save and an edited Player transform.
        PlayerPrefs.SetString(LevelOneGame.SaveKey, JsonUtility.ToJson(new LevelOneGame.RunSave {
            position = new Vector3(29.1f, 3.84f, .45f), yaw = 120f
        }));
        SessionState.SetBool(Active,true);
        EditorSceneManager.OpenScene("Assets/Game/Scenes/Foundation.unity");
        GameObject.Find("Player").transform.position = new Vector3(29.1f, 3.84f, .45f);
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static double walkDeadline;
    static void Need(bool value,string message) { if(!value) throw new Exception(message);  StepCheck.Verify();}
    static void Pick(string id,PlayerInventory inventory)
    {
        var pickup=UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(p=>p.ItemId==id);
        pickup.Interact(inventory);
        Need(inventory.Contains(id),"Pickup failed: "+id);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||finished) return;
        var game=LevelOneGame.Instance;
        if(game==null||!game.Ready) return;
        try
        {
            game.Player.SetPaused(false);
            var inventory=game.Player.GetComponent<PlayerInventory>();
            var keypad=UnityEngine.Object.FindFirstObjectByType<CodeLockInteractable>();
            if(stage==0)
            {
                Need(game.Player.Restrained&&game.TaskIndex==0,"Fresh run opening state incorrect");
                Need(Vector3.Distance(game.Player.transform.position, LevelOneGame.Room101Start) < .1f,
                    "Stale Room 203 save/edited Player transform overrode the Room 101 spawn");
                Debug.Log("[Level 1 startup] PASSED: stale upstairs save and edited Room 203 Player position recover to Room 101.");
                var key=UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsSortMode.None).Single(p=>p.ItemId=="l1.room101_key");
                key.Interact(inventory);
                Need(!inventory.Contains(key.ItemId),"Restrained player collected key");
                Need(!keypad.TrySubmit("4816"),"Exit bypassed unfinished objectives");
                var doors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None);
                var roomDoors=doors.Where(d=>d.name.StartsWith("Door_room101")).ToArray();
                Need(roomDoors.Length==2,"Both Room101 doors must exist");
                foreach(var d in roomDoors) { d.Interact(inventory); Need(!d.IsOpen,"Room101 door opened without key"); }
                var adminDoors=doors.Where(d=>d.name.StartsWith("Door_admin")).ToArray();
                Need(adminDoors.Length==2,"Administration service door missing");
                foreach(var d in adminDoors) { d.Interact(inventory); Need(!d.IsOpen,"Administration door opened without key"); }
                UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);
                Need(!game.Player.Restrained,"Restraints not released");
                Pick("l1.room101_key",inventory);
                foreach(var d in roomDoors) { d.Interact(inventory); Need(d.IsOpen,"Room101 key didn't open both doors"); }
                game.RecordEvent("l1.room101_exited");
                Need(game.TaskIndex==1,"Opening task did not complete");
                Pick("l1.symbol_chart",inventory);
                Pick("l1.admission_note",inventory);
                Need(game.TaskIndex==1,"Early items skipped earlier objectives");
                Pick("l1.guidance_note",inventory);
                Pick("l1.administration_key",inventory);
                Need(game.TaskIndex==2,"Administration key task did not complete");
                var controller=game.Player.GetComponent<CharacterController>();
                controller.enabled=false;
                game.Player.transform.position=new Vector3(26.85f,.06f,45.1f);
                controller.enabled=true;
                UnityEngine.Object.FindFirstObjectByType<HidingSpotInteractable>().Interact(inventory);
                Need(game.Player.IsHiding,"Closet entry failed");
                stage=1; deadline=EditorApplication.timeSinceStartup+60;
                Debug.Log("[Level 1 play check] Opening, early-item order, both Room101 locks and both Administration locks passed.");
            }
            else if(stage==1)
            {
                Need(EditorApplication.timeSinceStartup<deadline,"Patrols never left closet area safely");
                if(!game.HidingSafe) return;
                var closet=UnityEngine.Object.FindFirstObjectByType<HidingSpotInteractable>();
                typeof(HidingSpotInteractable).GetMethod("Exit",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(closet,null);
                Need(!game.Player.IsHiding&&game.TaskIndex==3,"Safe closet exit didn't complete objective");
                var doors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None);
                foreach(var d in doors.Where(d=>d.name.StartsWith("Door_admin"))) d.Interact(inventory);
                Pick("l1.registrar_key",inventory);
                Need(game.TaskIndex==4,"Administration sequence failed");
                foreach(var d in doors.Where(d=>d.name.StartsWith("Door_registrar"))) d.Interact(inventory);
                Pick("l1.exit_scroll",inventory);
                Need(game.TaskIndex==5&&game.CanUnlockExit,"Six-task puzzle prerequisites incorrect");
                Need(!keypad.TrySubmit("0000")&&!keypad.IsUnlocked,"Incorrect code opened exit");
                Need(keypad.TrySubmit("4816")&&keypad.IsUnlocked,"Correct solution did not open exit");
                Need(!game.Player.RunEnded,"Keypad completed run without crossing exit");
                game.Player.GetComponent<PlayerHealth>().RestoreHealth(73);
                game.Player.FlashlightCharge=42;
                game.Save();
                Need(PlayerPrefs.HasKey(LevelOneGame.SaveKey),"Run save not written");
                stage=2;
                SceneManager.LoadScene("Foundation");
                Debug.Log("[Level 1 play check] Real patrol departure, safe hiding exit, key chain, early clues, wrong/correct code passed; reloading save.");
            }
            else if(stage==2)
            {
                Need(game.TaskIndex==5&&keypad.IsUnlocked&&!game.Player.Restrained,"Quest/keypad state didn't restore");
                Need(inventory.Contains("l1.registrar_key")&&inventory.Clues.Count>=4,"Inventory/clue journal didn't restore");
                Need(game.Player.GetComponent<PlayerHealth>().CurrentHealth==73,"Health didn't restore");
                Need(Mathf.Abs(game.Player.FlashlightCharge-42)<.01f,"Flashlight charge didn't restore");
                var restoredPickups=UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None);
                Need(!restoredPickups.Single(p=>p.ItemId=="l1.registrar_key").gameObject.activeSelf,"Collected key respawned on Continue");
                Need(!game.ExitGate.activeSelf,"The unlocked gate did not stay open on Continue");
                Need(!game.Player.RunEnded,"Level finished before the stairs were climbed");
                StairWalk.Begin(game); stage=5; walkDeadline=EditorApplication.timeSinceStartup+40;
            }
            else if(stage==5)
            {
                Need(EditorApplication.timeSinceStartup<walkDeadline,"Walking up the stairs did not finish Level 1; stopped at "+game.Player.transform.position);
                if(!game.Player.RunEnded){StairWalk.Walk(game);return;}
                Need(game.Player.transform.position.y>3.5f,"Level 1 finished before reaching the second floor");
                Need(game.TaskIndex==6&&game.Player.RunEnded,"Reaching the second floor failed to complete the run");
                Need(PlayerPrefs.GetInt("NoWayOut.UnlockedLevel")>=2&&!PlayerPrefs.HasKey(LevelOneGame.SaveKey),"Completion unlock/save cleanup failed");
                stage=3;
                PlayerPrefs.SetString(LevelOneGame.SaveKey, JsonUtility.ToJson(new LevelOneGame.RunSave {
                    position = new Vector3(14.5f, .06f, 12.9f), yaw = 90f
                }));
                SceneManager.LoadScene("Foundation");
                Debug.Log("[Level 1 play check] Save/continue, inventory, clues, health, charge, pickup persistence and Level2 profile unlock passed.");
            }
            else if(stage==3)
            {
                Need(game.TaskIndex==0&&game.Player.Restrained,"Fresh replay didn't reset quest");
                Need(Vector3.Distance(game.Player.transform.position, LevelOneGame.Room101Start) < .1f,
                    "Unreleased restraints resumed away from Room 101's chair");
                Debug.Log("[Level 1 startup] PASSED: restrained saves cannot move the opening to another room.");
                game.Player.GetComponent<PlayerHealth>().ApplyDamage(100);
                stage=4;
            }
            else if(stage==4)
            {
                Need(game.Player.RunEnded,"Zero health didn't trigger capture");
                Debug.Log("[Level 1 play check] PASSED: fresh run, six-task sequence, physical patrol hiding state, save/reload, exit conditions and capture/replay reset. Interactions were scripted; manual walking/input walkthrough remains separate.");
                finished=true; SessionState.SetInt(Active+".exit",0); EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e)
        {
            Debug.LogException(e); Debug.Log("[check failed] " + e.Message); finished=true; SessionState.SetInt(Active+".exit",1); EditorApplication.isPlaying=false;
        }
    }
    static void StateChanged(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Active,false)) return;
        for(int i=0;i<Prefs.Length;i++)
        {
            if(!SessionState.GetBool(Active+i+".has",false)) PlayerPrefs.DeleteKey(Prefs[i]);
            else if(i==0) PlayerPrefs.SetString(Prefs[i],SessionState.GetString(Active+i+".value",""));
            else PlayerPrefs.SetInt(Prefs[i],int.Parse(SessionState.GetString(Active+i+".value","0")));
        }
        PlayerPrefs.Save(); SessionState.SetBool(Active,false);
        Debug.Log("[check result] " + Active + " exit=" + SessionState.GetInt(Active + ".exit", 1)); if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}

