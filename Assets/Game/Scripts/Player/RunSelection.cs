using UnityEngine;

namespace HollowHalls
{
    public static class RunSelection
    {
        public static bool CanPlay(int level) => level == 1 || level >= 2 && level <= 5 && PlayerPrefs.GetInt("NoWayOut.UnlockedLevel", 1) >= level;
        public static int SavedLevel
        {
            get
            {
                int active = PlayerPrefs.GetInt("NoWayOut.ActiveRunLevel", 1);
                if (active >= 1 && active <= 5 && CanPlay(active) && PlayerPrefs.HasKey(LevelOneGame.SaveKeyForLevel(active))) return active;
                for (int level = 5; level >= 2; level--)
                    if (CanPlay(level) && PlayerPrefs.HasKey(LevelOneGame.SaveKeyForLevel(level))) return level;
                return PlayerPrefs.HasKey(LevelOneGame.SaveKey) ? 1 : 0;
            }
        }
    }
}
