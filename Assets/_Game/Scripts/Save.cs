using UnityEngine;

namespace MadBajaj
{
    /// <summary>All persistent player data. Thin wrapper over PlayerPrefs.</summary>
    public static class Save
    {
        public static event System.Action CoinsChanged;

        public static int Coins
        {
            get => PlayerPrefs.GetInt("coins", 0);
            set { PlayerPrefs.SetInt("coins", Mathf.Max(0, value)); CoinsChanged?.Invoke(); }
        }

        public static int Unlocked
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("unlocked", 1), 1, GameConfig.LevelCount);
            set => PlayerPrefs.SetInt("unlocked", Mathf.Clamp(value, 1, GameConfig.LevelCount));
        }

        public static int Stars(int level) => PlayerPrefs.GetInt("stars" + level, 0);
        public static void SetStars(int level, int stars)
        {
            if (stars > Stars(level)) PlayerPrefs.SetInt("stars" + level, stars);
        }

        public static int TotalStars
        {
            get { int s = 0; for (int i = 1; i <= GameConfig.LevelCount; i++) s += Stars(i); return s; }
        }

        public static float BestTime(int level) => PlayerPrefs.GetFloat("best" + level, 0);
        public static bool SetBestTime(int level, float t)
        {
            float old = BestTime(level);
            if (old > 0 && t >= old) return false;
            PlayerPrefs.SetFloat("best" + level, t);
            return true;
        }

        public static int Skin { get => PlayerPrefs.GetInt("skin", 0); set => PlayerPrefs.SetInt("skin", value); }
        public static bool OwnsSkin(int i) => i == 0 || PlayerPrefs.GetInt("skinOwned" + i, 0) == 1;
        public static void OwnSkin(int i) => PlayerPrefs.SetInt("skinOwned" + i, 1);

        public static int Upgrade(int i) => PlayerPrefs.GetInt("upgrade" + i, 0);
        public static void SetUpgrade(int i, int v) => PlayerPrefs.SetInt("upgrade" + i, v);

        public static bool Music { get => PlayerPrefs.GetInt("music", 1) == 1; set => PlayerPrefs.SetInt("music", value ? 1 : 0); }
        public static bool Sfx { get => PlayerPrefs.GetInt("sfx", 1) == 1; set => PlayerPrefs.SetInt("sfx", value ? 1 : 0); }
        public static bool Vibrate { get => PlayerPrefs.GetInt("vibrate", 1) == 1; set => PlayerPrefs.SetInt("vibrate", value ? 1 : 0); }

        public static bool Indonesian
        {
            get => PlayerPrefs.GetInt("lang", Application.systemLanguage == SystemLanguage.Indonesian ? 1 : 0) == 1;
            set => PlayerPrefs.SetInt("lang", value ? 1 : 0);
        }

        /// <summary>Picks the Indonesian or English text.</summary>
        public static string T(string id, string en) => Indonesian ? id : en;
    }
}
