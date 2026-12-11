using UnityEngine;

namespace HollowHalls
{
    // The serialized LevelOneGame script remains the common run controller for scene/save compatibility.
    public sealed partial class LevelOneGame
    {
        // The Admission stair is open from Level 2, so the second floor itself is never locked there.
        public bool SecondFloorUnlocked => levelNumber >= 2;
        // The second-floor key opens the curved stair beside Registrar.
        public bool CurvedStairUnlocked => levelNumber >= 2 && HasEvent(Id("second_floor_unlocked"));
        bool IntroHidingAvailable => levelNumber >= 2 ? HasEvent(Id("second_floor_entered")) : HasEvent("l1.administration_key");
        string IntroHideEvent => levelNumber >= 2 ? Id("upstairs_hide_complete") : "l1.intro_hide_complete";
        int MediumTaskIndex
        {
            get
            {
                if (!HasEvent(Id("restraints_released")) || !HasEvent(Id("room101_key")) || !HasEvent(Id("room101_exited"))) return 0;
                if (!HasEvent(Id("guidance_note")) || !HasEvent(Id("deans_office_key")) || !HasEvent(Id("deans_office_unlocked")) ||
                    !HasEvent(Id("second_floor_key")) || !HasEvent(Id("second_floor_entered"))) return 1;
                if (!HasEvent(Id("upstairs_hide_complete")) || !HasEvent(Id("vault_scroll"))) return 2;
                // The camera monitor in Computer Lab 2 is part of this task; a run already past it is not sent back.
                if (!HasEvent(Id("lab_factor")) || (!HasEvent(Id("cctv_seen")) && !HasEvent(Id("library_factor")))) return 3;
                if (!HasEvent(Id("library_factor"))) return 4;
                if (!HasEvent(Id("finance_vault_opened")) || !HasEvent(Id("exit_scroll"))) return 5;
                if (!HasEvent(Id("exit_records"))) return 6;
                return escaped ? 8 : 7;
            }
        }
        public void ConfigureMedium(CodeLockInteractable financeVault, GameObject[] stairBarriers)
        {
            levelNumber = 2;
            vaultKeypad = financeVault;
            secondFloorBarriers = stairBarriers;
        }
        public bool TryUnlockSecondFloor()
        {
            if (IsNightmare) return TryUnlockNightmareArea(2);
            if (levelNumber == 4) return TryUnlockExtremeArea(2);
            if (levelNumber == 3) return TryUnlockHardSecondFloor();
            if (!ready || ended || levelNumber != 2 || player.Restrained) return false;
            if (CurvedStairUnlocked) return true;
            if (!HasEvent(Id("room101_exited")) || !HasEvent(Id("guidance_note")) ||
                !HasEvent(Id("deans_office_unlocked")) || !inventory.Contains(Id("second_floor_key")))
            {
                hud?.SetMessage("Read Guidance's directions, unlock Dean's Office, and find the second-floor access key.");
                return false;
            }
            AnimateAccessPanels(secondFloorBarriers);
            RecordEvent("l2.second_floor_unlocked");
            ApplySecondFloorAccess();
            hud?.SetMessage("The curved stair is unlocked.");
            return true;
        }
        void ApplySecondFloorAccess()
        {
            if (levelNumber < 2 || secondFloorBarriers == null) return;
            foreach (var barrier in secondFloorBarriers)
                if (barrier != null) barrier.SetActive(!CurvedStairUnlocked && !barrier.name.EndsWith("admission stair"));
        }
        void AnimateAccessPanels(GameObject[] panels)
        {
            foreach (var panel in panels) if (panel != null && panel.activeSelf) NightmareMotion.OpenBarrier(panel);
            NightmareMotion.GateUnlocked(player.transform.position);
        }
        void RefreshMediumObjective()
        {
            string[] descriptions = {
                "Take Room 101's key and leave the classroom.",
                "Follow Guidance to rear Room 102 for Dean's key. Dean's Office holds the second-floor key. Go up the open stair across from Admission.",
                "Hide in Room 201 until the patrols move away, then leave safely. Unlock Room 205 with your key and find the vault scroll.",
                "Return to ground-floor Computer Lab 1 for the laboratory record named by the vault scroll. In Computer Lab 2, use the camera monitor and watch for a cannibal.",
                "Go back upstairs. Find the Library's supporting record and combine both values using the scroll.",
                "Open Finance Office's code vault and collect its exit scroll. Press J to reread your evidence.",
                "Return to ground-floor Registrar. Find the exit record sheet and follow the scroll's ordering rule.",
                "Solve the records, enter the answer at the third-floor gate on the janitorial stair, and go up."
            };
            if (TaskIndex < descriptions.Length) hud.SetObjective("MEDIUM  " + (TaskIndex + 1) + "/8\n" + descriptions[TaskIndex]);
        }
    }
}
