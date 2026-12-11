using System;
using System.Linq;

namespace HollowHalls
{
    // From Level 2 the Admission stair is open, so the second-floor key also locks away
    // the room holding the first upstairs clue.
    public sealed partial class LevelOneGame
    {
        public string ClueRoomName => levelNumber == 2 ? "Room 205" : levelNumber == 3 ? "High Sage Lab" :
            levelNumber >= 4 ? "Library" : null;

        bool IsClueRoomDoor(SwingDoorInteractable door) => door != null && ClueRoomName != null &&
            door.name.StartsWith("Door_L2_" + ClueRoomName + "_", StringComparison.Ordinal);

        public bool ClueRoomOpened => doors.Any(door => IsClueRoomDoor(door) && door.IsUnlocked);

        // Must run before saved door states are restored.
        void LockClueRoom()
        {
            foreach (var door in doors.Where(IsClueRoomDoor))
                door.RequireKey(Id("second_floor_key"), "Locked. The second-floor access key opens this door.");
        }
    }
}
