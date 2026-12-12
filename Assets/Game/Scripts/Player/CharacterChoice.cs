using UnityEngine;

namespace HollowHalls
{
    // The students a player can be. The game is first person: the choice sets the voice and the body seen when looking down.
    public static class CharacterChoice
    {
        public const string Preference = "NoWayOut.Character";

        public enum Hair { LongStraight, LongPlain, LongWavy, Short }

        public sealed class Student
        {
            public string Name;
            public bool Female, Glasses;
            public float Height;   // body scale
            public Hair Style;
            public Color32 Skin, HairColour, Lanyard;
        }

        public static readonly Student[] All =
        {
            new Student { Name = "STUDENT 1", Female = true, Height = .94f, Style = Hair.LongStraight,
                Skin = new Color32(234, 196, 185, 255), HairColour = new Color32(24, 18, 20, 255), Lanyard = new Color32(120, 96, 30, 255) },
            new Student { Name = "STUDENT 2", Female = true, Height = .93f, Style = Hair.LongPlain,
                Skin = new Color32(207, 151, 139, 255), HairColour = new Color32(122, 78, 52, 255), Lanyard = new Color32(232, 186, 20, 255) },
            new Student { Name = "STUDENT 3", Female = true, Height = .93f, Style = Hair.LongWavy, Glasses = true,
                Skin = new Color32(173, 113, 99, 255), HairColour = new Color32(78, 45, 32, 255), Lanyard = new Color32(232, 186, 20, 255) },
            new Student { Name = "STUDENT 4", Female = false, Height = .99f, Style = Hair.Short,
                Skin = new Color32(213, 153, 131, 255), HairColour = new Color32(26, 20, 20, 255), Lanyard = new Color32(30, 28, 26, 255) },
        };

        public static int Index => Mathf.Clamp(PlayerPrefs.GetInt(Preference, 3), 0, All.Length - 1);
        public static Student Current => All[Index];

        public static void Choose(int index)
        {
            index = Mathf.Clamp(index, 0, All.Length - 1);
            PlayerPrefs.SetInt(Preference, index);
            PlayerPrefs.SetInt(WakeUpOpening.VoicePreference, All[index].Female ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Face pictures stay on the team's computers, so a copy of the project may not have them.
        public static Texture2D Face(int index) => Resources.Load<Texture2D>("Portraits/face" + (index + 1));
    }
}
