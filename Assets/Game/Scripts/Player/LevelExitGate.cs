using UnityEngine;

namespace HollowHalls
{
    // Levels 1-3 end at a barred stair gate: the final code opens it and the level finishes when the
    // stairs bring you to the next level's new area. Extreme and Nightmare use the underground exit.
    public sealed partial class LevelOneGame
    {
        [SerializeField] GameObject exitGate;
        public GameObject ExitGate => exitGate;
        bool ExitGateOpen => exitGate != null && exitKeypad.IsUnlocked;

        // Second floor for Level 1, third floor for Level 2, basement for Level 3.
        bool ReachedNewArea(float height) =>
            ExitGateOpen && (levelNumber == 1 ? height > 3.55f : levelNumber == 2 ? height > 7.15f : height < -2.4f);

        void ApplyExitGate()
        {
            if (exitGate != null && exitKeypad.IsUnlocked) exitGate.SetActive(false);
        }
    }
}
