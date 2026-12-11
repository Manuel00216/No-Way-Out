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
public static class LevelTwoPlayCheck
{
    const string Active = "LevelTwoPlayCheck.Active";
    static readonly string[] Prefs = { LevelOneGame.SaveKey, LevelOneGame.SaveKeyForLevel(2), "NoWayOut.UnlockedLevel", "NoWayOut.ActiveRunLevel", "HollowHalls.HasSave" };
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static int stage;
    static double deadline;
    static bool finished;
    static LevelTwoPlayCheck() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += StateChanged; }
    public static void Run()
    {
        HollowHalls.Editor.LevelTwoInstaller.Validate();
        for (int i = 0; i < Prefs.Length; i++)
        {
            SessionState.SetBool(Active + i + ".has", PlayerPrefs.HasKey(Prefs[i]));
            SessionState.SetString(Active + i + ".value", i < 2 ? PlayerPrefs.GetString(Prefs[i], "") : PlayerPrefs.GetInt(Prefs[i]).ToString());
        }
        PlayerPrefs.SetString(LevelOneGame.SaveKey, "qa-preserve-easy-save");
        PlayerPrefs.SetString(LevelOneGame.SaveKeyForLevel(2), JsonUtility.ToJson(new LevelOneGame.RunSave { level = 2, position = new Vector3(29.1f, 3.84f, .45f) }));
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel", 5);
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelTwoInstaller.ScenePath);
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static void Need(bool value, string reason) { if (!value) throw new Exception(reason);  StepCheck.Verify();}
    static void Pick(string id, PlayerInventory inventory)
    {
        var item = UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.ItemId == id);
        Need(item.gameObject.activeInHierarchy, "Required item is hidden: " + id);
        item.Interact(inventory);
        Need(inventory.Contains(id), "Pickup failed: " + id);
    }
    static void Place(FirstPersonMotor motor, Vector3 point, float yaw = 0)
    {
        var cc = motor.GetComponent<CharacterController>(); cc.enabled = false;
        motor.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0)); cc.enabled = true;
        Physics.SyncTransforms(); cc.Move(Vector3.down * .15f);
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || finished) return;
        try
        {
            if (stage == 7) { CheckMenu(); return; }
            var game = LevelOneGame.Instance;
            if (game == null || !game.Ready) return;
            game.Player.SetPaused(false);
            var inventory = game.Player.GetComponent<PlayerInventory>();
            var locks = game.GetComponentsInChildren<CodeLockInteractable>(true);
            var exit = locks.Single(k => k.FinishesRoute);
            var vault = locks.Single(k => !k.FinishesRoute);
            if (stage == 0)
            {
                Need(game.LevelNumber == 2 && game.TaskIndex == 0 && game.Player.Restrained, "Medium opening state incorrect");
                Need(Vector3.Distance(game.Player.transform.position, LevelOneGame.Room101Start) < .2f, "Medium began upstairs");
                Need(game.SecondFloorUnlocked && !game.CurvedStairUnlocked && game.GetComponentsInChildren<FloorAccessInteractable>().Single().name.Contains("curved"), "Medium must start with only the curved stair locked");
                Need(!game.TryUnlockSecondFloor() && !exit.TrySubmit("7269"), "Unfinished route was bypassed");
                UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);
                Need(!game.Player.Restrained, "Release failed in Medium");
                var roomDoors = UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d => d.name.StartsWith("Door_room101")).ToArray();
                Need(roomDoors.Length == 2, "Room 101 door pair missing");
                foreach (var d in roomDoors) { d.Interact(inventory); Need(!d.IsOpen, "Room 101 opened without key"); }
                Pick("l2.room101_key", inventory);
                foreach (var d in roomDoors) d.Interact(inventory);
                game.RecordEvent("l2.room101_exited");
                Need(game.TaskIndex == 1, "Room 101 task did not complete");
                Pick("l2.exit_records", inventory);
                Need(game.TaskIndex == 1, "Early records skipped the key chain");
                Pick("l2.guidance_note", inventory);
                var dean = UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Single(d => d.name == "Door_dean hinge");
                dean.Interact(inventory); Need(!dean.IsOpen, "Dean's Office opened without its key");
                Pick("l2.deans_office_key", inventory); dean.Interact(inventory);
                Need(game.HasEvent("l2.deans_office_unlocked"), "Dean's door event missing");
                Need(!game.TryUnlockSecondFloor(), "Dean's room key opened the stairs without the access key");
                var clueDoors=UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_L2_Room 205_")).ToArray();foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.Length>0&&clueDoors.All(d=>!d.IsOpen)&&!game.ClueRoomOpened,"Room 205 opened without the second-floor key");
                Pick("l2.second_floor_key", inventory);
                Need(game.TryUnlockSecondFloor(), "Second-floor key failed");
                foreach(var d in clueDoors)d.Interact(inventory);Need(clueDoors.All(d=>d.IsOpen)&&game.ClueRoomOpened,"Second-floor key did not open Room 205");
                Need(game.GetComponentsInChildren<FloorAccessInteractable>().Length == 0, "The curved stair did not unlock");
                Need(game.GetComponentsInChildren<BoxCollider>().Count(c => c.name.StartsWith("Gate ")) == 5, "A permanent scope gate was removed");
                Need(game.TaskIndex == 1, "Collecting the key completed upstairs entry before travelling there");
                Place(game.Player, new Vector3(16.5f, 3.84f, 35.8f));
                stage = 1; deadline = EditorApplication.timeSinceStartup + 5;
                Debug.Log("[Level 2 play check] PASS: Room 101 start, both locks, Dean's key, access-key requirement, open Admission stair, curved stair and Room 205 key, later-profile scope isolation and early discovery.");
            }
            else if (stage == 1)
            {
                Need(EditorApplication.timeSinceStartup < deadline, "Physical second-floor arrival was not recorded");
                if (!game.HasEvent("l2.second_floor_entered")) { game.Player.GetComponent<CharacterController>().Move(Vector3.down * .02f); return; }
                Need(game.TaskIndex == 2, "Entering second floor did not advance the route");
                Need(!vault.TrySubmit("1111") && vault.TrySubmit("4320"), "Vault code handling or early solution acceptance failed");
                Need(!exit.TrySubmit("7269"), "Early vault solution skipped the mandatory clues/hiding encounter");
                Place(game.Player, new Vector3(3.7f, 3.84f, 33.35f));
                GameObject.Find("Room 201 hiding closet").GetComponent<HidingSpotInteractable>().Interact(inventory);
                Need(game.Player.IsHiding, "Room 201 closet entry failed");
                stage = 2; deadline = EditorApplication.timeSinceStartup + 75;
            }
            else if (stage == 2)
            {
                Need(EditorApplication.timeSinceStartup < deadline, "Two patrols never left the Room 201 hiding encounter safely");
                if (!game.HidingSafe) return;
                typeof(HidingSpotInteractable).GetMethod("Exit", Private).Invoke(GameObject.Find("Room 201 hiding closet").GetComponent<HidingSpotInteractable>(), null);
                Need(!game.Player.IsHiding && game.HasEvent("l2.upstairs_hide_complete"), "Safe closet exit did not complete the encounter");
                Pick("l2.vault_scroll", inventory); Need(game.TaskIndex == 3, "Room 205 instructions did not advance task 3");
                Pick("l2.lab_factor", inventory); Need(game.TaskIndex == 4, "Laboratory evidence did not advance task 4");
                Pick("l2.library_factor", inventory); Need(game.TaskIndex == 5, "Library evidence did not advance task 5");
                Pick("l2.exit_scroll", inventory); Need(game.TaskIndex == 7, "Vault scroll or earlier Registrar discovery did not count");
                game.Player.GetComponent<PlayerHealth>().RestoreHealth(73); game.Player.FlashlightCharge = 42; game.Save();
                Need(PlayerPrefs.GetString(LevelOneGame.SaveKey) == "qa-preserve-easy-save", "Medium overwrote Easy's save slot");
                stage = 3; SceneManager.LoadScene("Level2Medium");
                Debug.Log("[Level 2 play check] PASS: actual patrol departure, Room 201 hiding exit, eight-task dependencies, two-floor records and independent Easy save; reloading Medium.");
            }
            else if (stage == 3)
            {
                Need(game.TaskIndex == 7 && game.SecondFloorUnlocked && vault.IsUnlocked && !game.Player.Restrained, "Medium quest/gate/vault state did not restore");
                Need(inventory.Clues.Count >= 6 && inventory.Contains("l2.exit_scroll"), "Medium clues/inventory did not restore");
                Need(game.Player.GetComponent<PlayerHealth>().CurrentHealth == 73 && Mathf.Abs(game.Player.FlashlightCharge - 42) < .01f, "Medium survival state did not restore");
                Need(game.Player.transform.position.y > 3.5f && game.Player.transform.position.y < 4.25f, "Medium's upstairs safe position did not restore");
                var scroll = game.GetComponentsInChildren<PickupInteractable>(true).Single(p => p.ItemId == "l2.exit_scroll");
                Need(!scroll.gameObject.activeSelf, "Collected vault contents respawned on Continue");
                Need(RunSelection.SavedLevel == 2, "Continue selected the wrong saved level");
                Need(!exit.TrySubmit("0000") && exit.TrySubmit("7269"), "Final code validation failed");
                Need(!game.Player.RunEnded, "Keypad completed the run before physical exit crossing");
                PlayerPrefs.SetInt("NoWayOut.UnlockedLevel", 2);
                Need(!game.ExitGate.activeSelf, "The final code did not open the gate"); StairWalk.Begin(game);
                stage = 4; deadline = EditorApplication.timeSinceStartup + 40;
                Debug.Log("[Level 2 play check] PASS: upstairs save/continue, gate persistence, vault state, collected-scroll persistence, clues/health/charge and final keypad prerequisites.");
            }
            else if (stage == 4)
            {
                Need(EditorApplication.timeSinceStartup < deadline, "Walking up the stairs did not finish Medium; stopped at " + game.Player.transform.position);
                if (!game.Player.RunEnded)
                {
                    StairWalk.Walk(game);
                    return;
                }
                Need(game.TaskIndex == 8 && PlayerPrefs.GetInt("NoWayOut.UnlockedLevel") == 3, "Physical exit failed to unlock Level 3");
                Need(game.Player.transform.position.y > 7.1f, "Medium finished before reaching the third floor");
                Need(!PlayerPrefs.HasKey(LevelOneGame.SaveKeyForLevel(2)) && PlayerPrefs.GetString(LevelOneGame.SaveKey) == "qa-preserve-easy-save", "Completion damaged run saves");
                stage = 5; SceneManager.LoadScene("Level2Medium");
                Debug.Log("[Level 2 play check] PASS: actual CharacterController exit crossing, Level 3 profile unlock and Medium-only save cleanup.");
            }
            else if (stage == 5)
            {
                Need(game.TaskIndex == 0 && game.Player.Restrained, "Replay retained Medium quest progress");
                game.Player.GetComponent<PlayerHealth>().ApplyDamage(100); stage = 6;
            }
            else if (stage == 6)
            {
                if (!game.Player.RunEnded) return;
                PlayerPrefs.SetInt("NoWayOut.UnlockedLevel", 1);
                stage = 7; SceneManager.LoadScene("MainMenu");
            }
            else if (stage == 8)
            {
                Need(game.LevelNumber == 2 && game.TaskIndex == 0 && game.Player.Restrained, "Medium menu selection loaded the wrong level or retained inventory");
                Debug.Log("[Level 2 play check] PASSED: full Medium route, real patrol hiding state, scope gates, physical exit, save/continue isolation, capture/replay reset and unlock-aware level menu. Quest pickups were scripted; manual end-to-end walking remains separate.");
                Finish(0);
            }
        }
        catch (Exception error) { Debug.LogException(error); Debug.Log("[check failed] " + error.Message); Finish(1); }
    }
    static void CheckMenu()
    {
        var menu = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
        if (menu == null) return;
        var data = new SerializedObject(menu); var choices = data.FindProperty("floorButtons");
        Need(choices.arraySize == 5, "Level menu does not list five levels");
        var medium = (Button)choices.GetArrayElementAtIndex(1).objectReferenceValue;
        Need(!MenuCheck.Playable(menu, 2) && !RunSelection.CanPlay(2), "Medium is playable before Easy is completed");
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel", 2);
        typeof(MainMenuController).GetMethod("RefreshLevelChoices", Private).Invoke(menu, null);
        Need(MenuCheck.Playable(menu, 2) && RunSelection.CanPlay(2), "Medium stayed locked after earning it");
        for (int i = 2; i < 5; i++) Need(!MenuCheck.Playable(menu, i + 1), "An unimplemented later level is playable");
        menu.StartLevel(2); stage = 8;
    }
    static void Finish(int code)
    {
        finished = true; SessionState.SetInt(Active + ".exit", code); EditorApplication.isPlaying = false;
    }
    static void StateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
        for (int i = 0; i < Prefs.Length; i++)
        {
            if (!SessionState.GetBool(Active + i + ".has", false)) PlayerPrefs.DeleteKey(Prefs[i]);
            else if (i < 2) PlayerPrefs.SetString(Prefs[i], SessionState.GetString(Active + i + ".value", ""));
            else PlayerPrefs.SetInt(Prefs[i], int.Parse(SessionState.GetString(Active + i + ".value", "0")));
        }
        PlayerPrefs.Save(); SessionState.SetBool(Active, false); Debug.Log("[check result] " + Active + " exit=" + SessionState.GetInt(Active + ".exit", 1)); if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}
