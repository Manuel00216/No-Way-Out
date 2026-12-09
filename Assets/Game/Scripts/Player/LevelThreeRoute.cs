using UnityEngine;

namespace HollowHalls
{
    public sealed partial class LevelOneGame
    {
        [SerializeField] GameObject[] thirdFloorBarriers = System.Array.Empty<GameObject>();
        [SerializeField] GameObject installedClimbingTools;
        [SerializeField] Bounds[] lockedGymAreas = System.Array.Empty<Bounds>();
        bool InsideGym(Vector3 position) => System.Array.Exists(lockedGymAreas, area => area.Contains(position));
        bool InLockedGym(Vector3 position) => levelNumber >= 3 && !(IsNightmare && GymUnlocked) && InsideGym(position);
        public bool ThirdFloorUnlocked => levelNumber >= 4 ? HasEvent(Id("third_floor_unlocked")) : levelNumber == 3 && HasEvent(Id("anchor_secured"));
        int HardTaskIndex
        {
            get
            {
                if (!HasEvent(Id("restraints_released")) || !HasEvent(Id("room101_key")) || !HasEvent(Id("room101_exited"))) return 0;
                if (!HasEvent(Id("guidance_note")) || !HasEvent(Id("second_floor_key")) || !SecondFloorUnlocked || !HasEvent(Id("second_floor_entered"))) return 1;
                if (!HasEvent(Id("upstairs_hide_complete")) || !HasEvent(Id("vault_scroll"))) return 2;
                if (!HasEvent(Id("lab_record")) || !HasEvent(Id("administration_vault_opened")) || !HasEvent(Id("rope")) || !HasEvent(Id("grappling_hook"))) return 3;
                if (!ThirdFloorUnlocked || !HasEvent(Id("third_floor_entered"))) return 4;
                if (!HasEvent(Id("deans_office_key")) || !HasEvent(Id("avr_note"))) return 5;
                if (!HasEvent(Id("room304_key"))) return 6;
                if (!HasEvent(Id("room304_unlocked")) || !HasEvent(Id("exit_scroll"))) return 7;
                if (!HasEvent(Id("deans_office_unlocked")) || !HasEvent(Id("deans_records")) || !HasEvent(Id("exit_directions"))) return 8;
                return escaped ? 10 : 9;
            }
        }
        public void ConfigureHard(CodeLockInteractable administrationVault, GameObject[] secondGates, GameObject[] thirdGates, GameObject installedTools, Bounds[] gymAreas)
        {
            levelNumber = 3; vaultKeypad = administrationVault;
            secondFloorBarriers = secondGates; thirdFloorBarriers = thirdGates; installedClimbingTools = installedTools;
            lockedGymAreas = gymAreas;
        }
        bool TryUnlockHardSecondFloor()
        {
            if (!ready || ended || player.Restrained || player.Paused) return false;
            if (SecondFloorUnlocked) return true;
            if (!HasEvent(Id("room101_exited")) || !HasEvent(Id("guidance_note")) || !inventory.Contains(Id("second_floor_key")))
            { hud?.SetMessage("Read Guidance's directions and find the second-floor access key in Admission Office."); return false; }
            AnimateAccessPanels(secondFloorBarriers);
            RecordEvent(Id("second_floor_unlocked")); ApplySecondFloorAccess();
            hud?.SetMessage("Second-floor stair approaches unlocked. Go upstairs and find Room 201's closet."); return true;
        }
        public bool TrySecureClimbingAnchor()
        {
            if (!ready || ended || levelNumber != 3 || player.Restrained || player.Paused) return false;
            if (ThirdFloorUnlocked) return true;
            if (!SecondFloorUnlocked || !inventory.Contains(Id("rope")) || !inventory.Contains(Id("grappling_hook")))
            { hud?.SetMessage("Find both the rope and grappling hook inside Administration's code vault on the ground floor."); return false; }
            AnimateAccessPanels(thirdFloorBarriers);
            RecordEvent(Id("anchor_secured")); ApplyThirdFloorAccess();
            GetComponent<NightmareToolMotion>()?.UseClimbing();
            if (installedClimbingTools != null) installedClimbingTools.GetComponent<ToolPlacementMotion>()?.Play();
            hud?.SetMessage("Rope and hook secured. Both third-floor stair approaches are open. Use the existing stairs to go up."); return true;
        }
        void ApplyThirdFloorAccess()
        {
            if (levelNumber < 3) return;
            foreach (var gate in thirdFloorBarriers) if (gate != null) gate.SetActive(!ThirdFloorUnlocked);
            if (installedClimbingTools != null) installedClimbingTools.SetActive(ThirdFloorUnlocked);
        }
        void RefreshHardObjective()
        {
            string[] descriptions = {
                "Free your hands, take Room 101's key, unlock a classroom door and leave.",
                "Read Guidance's directions. Find Admission's second-floor access key, unlock a stair barrier and go upstairs.",
                "Hide in Room 201 until the patrols move away, then leave safely. Find the vault scroll in High Sage Lab.",
                "Return to ground-floor Computer Lab 1 for its record. Open Administration's vault and take the rope AND grappling hook.",
                "Return upstairs. Secure both climbing tools at the marked third-floor stair anchor, then walk up the existing stairs.",
                "Find Dean's Office key in Room 301 and read AVR 1's note about Room 304's spare key.",
                "Return to the second-floor Library for Room 304's spare key.",
                "Return to the third floor, unlock Room 304 and find the exit puzzle scroll.",
                "Return to ground-floor Dean's Office for its colour record. Read Registrar's side-exit directions.",
                "Combine Room 304's colour order with Dean's record. Enter your answer at the ground-floor side exit and walk outside."
            };
            if (TaskIndex < descriptions.Length) hud.SetObjective("HARD  " + (TaskIndex + 1) + "/10\n" + descriptions[TaskIndex]);
        }
    }
}
