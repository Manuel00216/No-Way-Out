using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    public sealed partial class LevelOneGame
    {
        [SerializeField] CodeLockInteractable nightmareTerminal;
        [SerializeField] GameObject[] nightmareGymBarriers = Array.Empty<GameObject>();
        [SerializeField] SwingDoorInteractable[] nightmareGymDoors = Array.Empty<SwingDoorInteractable>();
        [SerializeField] Unity.AI.Navigation.NavMeshLink nightmareGymStairLink;
        float nightmareSeconds = 60f;
        string nightmareCheckpoint;
        int displayedNightmareSecond = -1;
        public bool IsNightmare => levelNumber == 5;
        public bool GymUnlocked => IsNightmare && HasEvent(Id("gym_boards_removed")) && HasEvent(Id("gym_chains_cut")) && ThirdFloorUnlocked;
        public bool GymPowered => IsNightmare && HasEvent(Id("gym_power_on"));
        public bool FinalPuzzleSolved => IsNightmare && HasEvent(Id("final_puzzle_solved"));
        public float NightmareSeconds => nightmareSeconds;
        public bool HasNightmareCheckpoint => !string.IsNullOrWhiteSpace(nightmareCheckpoint);
        public bool IsGymArea(Vector3 position) => InsideGym(position);
        bool Found(params string[] ids) => ids.All(id => HasEvent(Id(id)));

        int NightmareTaskIndex
        {
            get
            {
                if (!Found("restraints_released", "room101_key", "room101_exited")) return 0;
                if (!Found("guidance_note", "deans_office_key", "deans_office_unlocked", "second_floor_key", "stock_room_key", "stock_room_unlocked", "underground_key")) return 1;
                if (!Found("second_floor_entered", "library_route_note", "third_floor_key", "adjustment_note")) return 2;
                if (!UndergroundUnlocked || !Found("underground_entered", "parking_container_opened", "vault_scroll")) return 3;
                if (!Found("lab_factors", "finance_vault_opened", "crowbar", "bolt_cutters")) return 4;
                if (!Found("bell_note")) return 5;
                if (!ThirdFloorUnlocked || !Found("third_floor_entered", "room303_boards_removed", "bell_disabled", "gym_note")) return 6;
                if (!Found("circuit_order")) return 7;
                if (!Found("final_scroll")) return 8;
                if (!Found("exit_instructions")) return 9;
                if (!GymUnlocked || !Found("gym_entered")) return 10;
                if (!GymPowered) return 11;
                if (!FinalPuzzleSolved) return 12;
                return escaped ? 14 : 13;
            }
        }
        public void ConfigureNightmare(CodeLockInteractable finance, CodeLockInteractable terminal, GameObject[] second,
            GameObject[] third, GameObject[] underground, GameObject[] gym, Bounds[] gymAreas, SwingDoorInteractable[] gymDoors, Unity.AI.Navigation.NavMeshLink stairLink)
        {
            levelNumber = 5; vaultKeypad = finance; nightmareTerminal = terminal;
            secondFloorBarriers = second; thirdFloorBarriers = third; undergroundBarriers = underground;
            nightmareGymBarriers = gym; lockedGymAreas = gymAreas; installedClimbingTools = null;
            nightmareGymDoors = gymDoors;
            nightmareGymStairLink = stairLink;
        }
        bool CanActNightmare => IsNightmare && ready && !ended && !player.Restrained && !player.Paused && !player.IsHiding;
        public bool TryUnlockNightmareArea(int floor)
        {
            if (!CanActNightmare) return false;
            string suffix = floor == 2 ? "second_floor" : floor == 3 ? "third_floor" : floor == -1 ? "underground" : null;
            if (suffix == null) return false;
            if (HasEvent(Id(suffix + "_unlocked"))) return true;
            bool permitted = inventory.Contains(Id(suffix + "_key")) && (floor != 2 || Found("room101_exited", "guidance_note", "deans_office_unlocked")) && (floor != 3 || SecondFloorUnlocked);
            if (!permitted)
            {
                hud?.SetMessage(floor == 2 ? "Guidance leads to rear Room 102's Dean key, then Dean's second-floor access key." : floor == 3 ? "Find Room 208's third-floor access key upstairs." : "Administration holds Stock Room's key. Stock Room holds underground access.");
                return false;
            }
            var gates = floor == 2 ? secondFloorBarriers : floor == 3 ? thirdFloorBarriers : undergroundBarriers;
            foreach (var gate in gates) if (gate != null && gate.activeSelf) NightmareMotion.OpenBarrier(gate);
            RecordEvent(Id(suffix + "_unlocked"));
            NightmareMotion.GateUnlocked(player.transform.position);
            hud?.SetMessage(floor == -1 ? "Both underground approaches are open. Search the rear parking chest via the interior stair near Admission." : floor == 2 ? "The curved stair is unlocked." : "Both third-floor stair approaches are open.");
            return true;
        }
        public bool TryClearNightmareObstruction(string eventId)
        {
            if (!CanActNightmare) return false;
            bool chain = eventId == Id("gym_chains_cut");
            if (!chain && eventId != Id("room303_boards_removed") && eventId != Id("gym_boards_removed")) return false;
            if (HasEvent(eventId)) return true;
            if (!ThirdFloorUnlocked || !inventory.Contains(Id(chain ? "bolt_cutters" : "crowbar")))
            { hud?.SetMessage(chain ? "Gym chains need the bolt cutters from Finance's vault." : "These boards need the reusable crowbar from Finance's vault."); return false; }
            if (eventId != Id("room303_boards_removed") && !Found("bell_disabled", "gym_note"))
            { hud?.SetMessage("Disable the bell and read Room 303's gym directions first."); return false; }
            GetComponent<NightmareToolMotion>()?.Use(chain);
            RecordEvent(eventId);
            hud?.SetMessage(chain ? "Chains cut. Clear the gym boards too; both tools remain in your inventory." : "Boards removed. The crowbar stays in your inventory.");
            return true;
        }
        public bool TryNightmareSwitch(bool power)
        {
            if (!CanActNightmare) return false;
            if (!power)
            {
                if (HasEvent(Id("bell_disabled"))) return true;
                if (!Found("bell_note", "room303_boards_removed") || !ThirdFloorUnlocked)
                { hud?.SetMessage("Read College Faculty's maintenance note and clear Room 303's boards first."); return false; }
                RecordEvent(Id("bell_disabled")); hud?.SetMessage("Bell disabled. Collect the gym directions beside its switch."); return true;
            }
            if (GymPowered) return true;
            if (NightmareTaskIndex != 11)
            { hud?.SetMessage("Finish the first eleven objectives before powering the gym. Gather all circuit and exit instructions."); return false; }
            safePosition = player.transform.position; safeYaw = player.transform.eulerAngles.y;
            nightmareSeconds = 60f;
            nightmareCheckpoint = JsonUtility.ToJson(CreateRunSave(false));
            RecordEvent(Id("gym_power_on"));
            foreach (var patrol in patrols) patrol.HearAlarm(player.transform.position);
            hud?.SetMessage("Checkpoint saved. POWER ON: solve the gym terminal in 60 seconds. J compares clues; ESC pauses the timer.", 8);
            return true;
        }
        public bool CanUseNightmareLock(CodeLockInteractable codeLock, bool feedback)
        {
            if (!IsNightmare) return true;
            bool allowed;
            string message;
            if (codeLock == nightmareTerminal)
            { allowed = GymPowered && !FinalPuzzleSolved && nightmareSeconds > 0; message = "Restore gym power after completing the required search objectives."; }
            else if (codeLock == vaultKeypad)
            { allowed = Found("vault_scroll", "lab_factors", "adjustment_note"); message = "Collect the parking formula, Computer Lab 1 factors and Room 205 adjustment before using this vault."; }
            else if (codeLock == exitKeypad && FinalPuzzleSolved && !HasEvent(Id("friend_joined")))
            { allowed = false; message = "You cannot leave without Ferdie. He is in the closet at the back of the gym."; }
            else if (codeLock == exitKeypad && FinalPuzzleSolved && !inventory.Contains(Id("car_key")))
            { allowed = false; message = "You need your car key. It is in Finance's vault."; }
            else
            { allowed = codeLock == exitKeypad && CanUnlockExit && GymPowered && FinalPuzzleSolved; message = "The underground exit needs gym power, the solved gym puzzle and all route objectives."; }
            allowed &= ready && !ended && !player.Paused && !player.Restrained;
            if (!allowed && feedback) hud?.SetMessage(message);
            return allowed;
        }
        void NightmarePuzzleUnlocked(CodeLockInteractable codeLock)
        {
            if (!IsNightmare || !GymPowered || nightmareSeconds <= 0) return;
            RecordEvent(Id("final_puzzle_solved"));
            foreach (var patrol in patrols) patrol.AlertFinalReturn(player.transform.position);
            hud?.SetMessage("Circuit accepted. Ferdie is in the closet at the back of the gym. Get him, then run for the underground exit.", 9);
            Save();
        }
        bool UpdateNightmareTimer()
        {
            if (!GymPowered || FinalPuzzleSolved) return false;
            nightmareSeconds = Mathf.Max(0, nightmareSeconds - Time.deltaTime);
            int second = Mathf.CeilToInt(nightmareSeconds);
            if (second != displayedNightmareSecond) { displayedNightmareSecond = second; RefreshObjective(); }
            if (nightmareSeconds > 0) return false;
            RestorePrePowerCheckpoint(); return true;
        }
        void RestorePrePowerCheckpoint()
        {
            if (string.IsNullOrWhiteSpace(nightmareCheckpoint)) throw new InvalidOperationException("Nightmare checkpoint is missing.");
            nightmareTerminal.CancelInput(); exitKeypad.CancelInput();
            // The restored run keeps its checkpoint, so being caught again does not restart the level.
            var restored = JsonUtility.FromJson<RunSave>(nightmareCheckpoint);
            restored.checkpoint = nightmareCheckpoint;
            PlayerPrefs.SetString(CurrentSaveKey, JsonUtility.ToJson(restored));
            PlayerPrefs.SetInt("NoWayOut.ActiveRunLevel", 5); PlayerPrefs.SetInt("HollowHalls.HasSave", 1); PlayerPrefs.Save();
            ready = false; player.SetPaused(false);
            SceneManager.LoadScene(SceneForLevel(5));
        }
        void RestoreNightmareRun(RunSave save)
        {
            if (!IsNightmare) return;
            nightmareSeconds = float.IsFinite(save.countdown) ? Mathf.Clamp(save.countdown, 0, 60) : 60;
            nightmareCheckpoint = save.checkpoint;
            if (GymPowered && !FinalPuzzleSolved)
            {
                var checkpoint = string.IsNullOrWhiteSpace(nightmareCheckpoint) ? null : JsonUtility.FromJson<RunSave>(nightmareCheckpoint);
                if (checkpoint == null || checkpoint.level != 5 || checkpoint.events == null || checkpoint.events.Contains(Id("gym_power_on")))
                    throw new InvalidOperationException("Invalid pre-power checkpoint.");
            }
            foreach (var state in save.enemies ?? Array.Empty<LevelOnePatrol.PatrolState>()) patrols.FirstOrDefault(p => p.name == state.id)?.RestoreState(state);
        }
        void ApplyNightmareWorldState(bool instant)
        {
            if (!IsNightmare) return;
            ApplySecondFloorAccess(); ApplyThirdFloorAccess();
            foreach (var gate in undergroundBarriers) if (gate != null) gate.SetActive(!UndergroundUnlocked);
            foreach (var gate in nightmareGymBarriers) if (gate != null) gate.SetActive(!GymUnlocked);
            foreach (var door in nightmareGymDoors) if (door != null && GymUnlocked && !door.IsUnlocked) door.UnlockAndOpen();
            if (nightmareGymStairLink != null) nightmareGymStairLink.enabled = GymUnlocked;
            foreach (var obstruction in GetComponentsInChildren<NightmareObstruction>(true)) obstruction.ApplyState(instant);
            foreach (var container in GetComponentsInChildren<ParkingContainerInteractable>(true)) container.ApplyState(instant);
            foreach (var lever in GetComponentsInChildren<NightmareSwitch>(true)) lever.ApplyState(instant);
            GetComponent<NightmarePresentation>()?.ApplyState(instant);
            foreach (var rescue in GetComponentsInChildren<FriendRescue>(true)) rescue.ApplyState(instant);
        }
        void RefreshNightmareObjective()
        {
            string[] text = {
                "Take Room 101's key and leave through either classroom door.",
                "Guidance -> rear Room 102 Dean key -> Dean's upstairs key. Administration -> Stock Room key -> underground key.",
                "Go upstairs and unlock the Library. Read its route note, collect Room 208's third-floor key and Room 205's adjustment note.",
                "Unlock underground access. Use the interior stair near Admission and search the rear parking chest for the vault formula.",
                "Read ground Computer Lab 1's factors. Combine them with the parking formula and Room 205 adjustment; open Finance's vault for BOTH tools.",
                "Return to ground College Faculty. Read the maintenance note naming the bell-control room.",
                "Unlock third-floor access. Pry Room 303's boards, open its door, switch the bell OFF and collect the gym directions.",
                "Return to the second-floor Library for the circuit-order record.",
                "Return to third-floor Room 305 for the final puzzle scroll.",
                "Return to ground Registrar. Read how gym power activates the underground evacuation exit.",
                "Return to the gym. Clear its boards with the crowbar and cut its chains with the cutters, then walk inside.",
                "Find the gym's GYM POWER lever. Check your clues before activating it: the switch saves a checkpoint and starts a 60-second puzzle.",
                "GYM PUZZLE  " + Mathf.CeilToInt(nightmareSeconds) + "s\nRead the powered circuit display. Combine Library's order and Room 305's directions; enter the result at the gym terminal.",
                "Puzzle clock stopped. Get Ferdie from the gym closet, then run underground with your car key. Enter the same circuit answer at the powered exit and walk onto the ramp."
            };
            int task = NightmareTaskIndex;
            if (task < text.Length) hud?.SetObjective("NIGHTMARE  " + (task + 1) + "/14\n" + text[task]);
        }
    }
}
