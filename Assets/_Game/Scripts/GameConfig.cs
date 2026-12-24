using UnityEngine;

namespace MadBajaj
{
    /// <summary>Tuning table: levels, garage prices, rewards. Change balance here.</summary>
    public static class GameConfig
    {
        public const int LevelCount = 20;
        public const int LevelsPerWorld = 5;
        public const int MaxUpgrade = 5;
        public const int Lives = 3;
        public const int FreeCoinsReward = 250;
        public const int ReviveLives = 2;

        public static readonly string[] SkinNames = { "Blue", "Orange", "Red", "Green", "Pink", "Purple", "Black", "Gold" };
        public static readonly string[] SkinLabelsId = { "BIRU KLASIK", "ORANYE JADUL", "MERAH NGEBUT", "HIJAU DAUN", "PINK MANIS", "UNGU SULTAN", "HITAM GAHAR", "EMAS LEGENDA" };
        public static readonly string[] SkinLabelsEn = { "CLASSIC BLUE", "RETRO ORANGE", "RACING RED", "LEAF GREEN", "SWEET PINK", "ROYAL PURPLE", "STEALTH BLACK", "LEGEND GOLD" };
        public static readonly int[] SkinPrices = { 0, 300, 500, 700, 900, 1200, 1800, 3000 };

        public static readonly string[] UpgradeId = { "MESIN", "KENDALI", "NITRO" };
        public static readonly string[] UpgradeEn = { "ENGINE", "HANDLING", "NITRO" };
        public static int UpgradeCost(int level) => 150 + 150 * level + 50 * level * level;

        public static readonly string[] WorldId = { "KOTA SENJA", "PANTAI TROPIS", "KOTA NEON", "GUNUNG API" };
        public static readonly string[] WorldEn = { "SUNSET CITY", "TROPIC BEACH", "NEON CITY", "VOLCANO" };
        public static readonly string[] WorldMusic = { "Music_City", "Music_Beach", "Music_Night", "Music_Volcano" };

        public static int WorldOf(int level) => Mathf.Clamp((level - 1) / LevelsPerWorld, 0, 3);
        public static string SceneOf(int level) => "Level" + level.ToString("00");
        public static string WorldName(int w) => Save.T(WorldId[w], WorldEn[w]);
        public static string SkinName(int i) => Save.T(SkinLabelsId[i], SkinLabelsEn[i]);
        public static string UpgradeName(int i) => Save.T(UpgradeId[i], UpgradeEn[i]);
    }
}
