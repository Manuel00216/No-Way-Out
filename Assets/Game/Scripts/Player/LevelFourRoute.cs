using System;
using UnityEngine;

namespace HollowHalls
{
    public sealed partial class LevelOneGame
    {
        [SerializeField] GameObject[] undergroundBarriers = Array.Empty<GameObject>();
        public bool UndergroundUnlocked => levelNumber >= 4 && HasEvent(Id("underground_unlocked"));
        public bool IsExtreme => levelNumber == 4;
        bool IsParkingFloor(float y) => y > -3.15f && y < -2.35f;

        int ExtremeTaskIndex
        {
            get
            {
                if (!HasEvent(Id("restraints_released")) || !HasEvent(Id("room101_key")) || !HasEvent(Id("room101_exited")) ||
                    !HasEvent(Id("guidance_note")) || !HasEvent(Id("deans_office_key")) || !HasEvent(Id("deans_office_unlocked")) ||
                    !HasEvent(Id("second_floor_key")) || !SecondFloorUnlocked) return 0;
                if (!HasEvent(Id("library_route_note")) || !HasEvent(Id("third_floor_key"))) return 1;
                if (!HasEvent(Id("stock_room_key")) || !HasEvent(Id("stock_room_unlocked")) || !HasEvent(Id("underground_key"))) return 2;
                if (!ThirdFloorUnlocked || !HasEvent(Id("third_floor_entered")) || !HasEvent(Id("parking_search_note"))) return 3;
                if (!UndergroundUnlocked || !HasEvent(Id("underground_entered")) || !HasEvent(Id("vault_scroll")) || !HasEvent(Id("underground_exit_discovered"))) return 4;
                if (!HasEvent(Id("station_order")) || !HasEvent(Id("finance_vault_opened")) || !HasEvent(Id("crowbar"))) return 5;
                if (!HasEvent(Id("maintenance_note"))) return 6;
                if (!HasEvent(Id("room303_boards_removed")) || !HasEvent(Id("exit_scroll"))) return 7;
                if (!HasEvent(Id("library_priorities"))) return 8;
                if (!HasEvent(Id("lab_priorities"))) return 9;
                if (!HasEvent(Id("underground_exit_boards_removed"))) return 10;
                return escaped ? 12 : 11;
            }
        }

        public void ConfigureExtreme(CodeLockInteractable financeVault, GameObject[] secondGates,
            GameObject[] thirdGates, GameObject[] undergroundGates, Bounds[] gymAreas)
        {
            levelNumber = 4;
            vaultKeypad = financeVault;
            secondFloorBarriers = secondGates;
            thirdFloorBarriers = thirdGates;
            undergroundBarriers = undergroundGates;
            lockedGymAreas = gymAreas;
            installedClimbingTools = null;
        }

        public bool TryUnlockExtremeArea(int floor)
        {
            if (IsNightmare) return TryUnlockNightmareArea(floor);
            if (!ready || ended || levelNumber != 4 || player.Restrained || player.Paused) return false;
            string eventSuffix, keySuffix, message;
            if (floor == 2)
            {
                eventSuffix = "second_floor_unlocked"; keySuffix = "second_floor_key";
                message = "Read Guidance's directions, unlock Dean's Office with rear Room 102's key, and find the second-floor access key.";
                if (!HasEvent(Id("room101_exited")) || !HasEvent(Id("guidance_note")) || !HasEvent(Id("deans_office_unlocked")))
                { hud?.SetMessage(message); return false; }
            }
            else if (floor == 3)
            {
                eventSuffix = "third_floor_unlocked"; keySuffix = "third_floor_key";
                message = "Find the third-floor access key in Room 208 on the second floor.";
                if (!SecondFloorUnlocked) { hud?.SetMessage("Earn second-floor access first."); return false; }
            }
            else if (floor == -1)
            {
                eventSuffix = "underground_unlocked"; keySuffix = "underground_key";
                message = "Administration holds Stock Room's key. Stock Room holds the underground access key.";
            }
            else return false;
            if (HasEvent(Id(eventSuffix))) return true;
            if (!inventory.Contains(Id(keySuffix))) { hud?.SetMessage(message); return false; }
            AnimateAccessPanels(floor == 2 ? secondFloorBarriers : floor == 3 ? thirdFloorBarriers : undergroundBarriers);
            RecordEvent(Id(eventSuffix));
            hud?.SetMessage(floor == -1
                ? "Underground access unlocked. Use the interior stair near Admission; the vehicle-ramp exit is boarded."
                : "Both " + (floor == 2 ? "second" : "third") + "-floor stair approaches are now open.");
            return true;
        }

        public bool TryRemoveBoards(string eventId)
        {
            if (!ready || ended || !IsExtreme || player.Restrained || player.Paused) return false;
            if (eventId != Id("room303_boards_removed") && eventId != Id("underground_exit_boards_removed")) return false;
            if (HasEvent(eventId)) return true;
            if (!inventory.Contains(Id("crowbar")))
            { hud?.SetMessage("These boards need a crowbar. Finance's code vault on the second floor contains one."); return false; }
            GetComponent<NightmareToolMotion>()?.Use(false);
            RecordEvent(eventId);
            hud?.SetMessage(eventId == Id("room303_boards_removed")
                ? "Room 303's boards are removed. Open the door and search for the exit scroll."
                : "Underground exit boards removed. Complete the evacuation records, then use the keypad.");
            return true;
        }

        public bool TrySearchParkingContainer()
        {
            if (!ready || ended || !(IsExtreme || IsNightmare) || player.Restrained || player.Paused || !UndergroundUnlocked) return false;
            RecordEvent(Id("parking_container_opened"));
            hud?.SetMessage("The container is open. Collect its vault instruction scroll.");
            return true;
        }

        void ApplyExtremeWorldState(bool instant)
        {
            if (!IsExtreme) return;
            ApplySecondFloorAccess();
            ApplyThirdFloorAccess();
            foreach (var gate in undergroundBarriers) if (gate != null) gate.SetActive(!UndergroundUnlocked);
            foreach (var boards in GetComponentsInChildren<BoardObstructionInteractable>(true)) boards.ApplyState(instant);
            foreach (var container in GetComponentsInChildren<ParkingContainerInteractable>(true)) container.ApplyState(instant);
        }

        void RefreshExtremeObjective()
        {
            string opening = !HasEvent(Id("room101_exited")) ? "Free your hands, take Room 101's key, unlock either classroom door and leave."
                : !HasEvent(Id("guidance_note")) ? "Read Guidance's upstairs directions on the ground floor."
                : !HasEvent(Id("deans_office_key")) ? "Find Dean's Office key on rear Room 102's teacher desk."
                : !HasEvent(Id("deans_office_unlocked")) ? "Use the labelled key to unlock Dean's Office at the rear of the ground floor."
                : !HasEvent(Id("second_floor_key")) ? "Collect the second-floor access key inside Dean's Office."
                : "Use the second-floor access key at either glass stair barrier, then go upstairs.";
            string[] descriptions = {
                opening,
                "Read the second-floor Library's route directions. Find the third-floor access key in Room 208.",
                "Return downstairs. Administration holds Stock Room's key; unlock Stock Room and take the underground access key.",
                "Use Room 208's key at a third-floor stair barrier. Search Room 301 for the parking search directions.",
                "Unlock underground access. Use the interior stair near Admission, search the rear covered-parking container and find the boarded ramp exit.",
                "Return to the second-floor Library for the station-order record. Open Finance's vault and collect the crowbar.",
                "Return to ground-floor Registrar for the maintenance note naming the boarded classroom.",
                "Go to third-floor Room 303. Remove its boards with the crowbar, open the door and collect the exit scroll.",
                "Return to the second-floor Library for its evacuation-priority record.",
                "Return to ground-floor Computer Lab 1 for the remaining evacuation-priority record. Press J to compare your clues.",
                "Return underground. Use the crowbar to clear the boards across the vehicle-ramp evacuation exit.",
                "Combine priorities 1 through 4, enter the result at the underground exit keypad and walk through the gate onto the outward ramp."
            };
            if (TaskIndex < descriptions.Length) hud.SetObjective("EXTREME  " + (TaskIndex + 1) + "/12\n" + descriptions[TaskIndex]);
        }
    }
}
