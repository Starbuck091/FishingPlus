using System;
using System.Collections.Generic;
using Il2Cpp;

namespace FishingPlus
{
    /// <summary>
    /// Правила «наживка/приманка → рыба». Множители перемножаются,
    /// но конкретная пара «наживка + приманка» может задать точное значение через Combos.
    /// </summary>
    internal static class FishBaitRules
    {
        public const float Best = 3.0f;
        public const float Big = 2.5f;
        public const float Medium = 1.8f;
        public const float Normal = 1.0f;
        public const float Small = 0.3f;
        public const float None = 0.0f;

        private const string LakeChub = "GEAR_RawLakeChub";
        private const string Sardine = "GEAR_RawSardine";
        private const string Goldeye = "GEAR_RawGoldeye";
        private const string Herring = "GEAR_RawHerring";
        private const string Halibut = "GEAR_RawHalibut";
        private const string Chinook = "GEAR_RawChinook";
        private const string CannedSardines = "GEAR_CannedSardines";
        private const string AnimalFat = "GEAR_AnimalFat";
        private const string CuredMeat = "GEAR_CuredMeat";
        private const string CuredFish = "GEAR_CuredFish";
        private const string FishingBaitA = "GEAR_FishingBaitA";

        // ============================================================
        //  РЕГИОНАЛЬНЫЕ БОНУСЫ
        // ============================================================
        private static readonly Dictionary<string, float> RegionBonuses = new()
        {
            ["mountainpassregion"] = 1.5f,
            ["miningregion"] = 0.3f,

            ["timberwolfmountain"] = 1.5f,
            ["crashmountain"] = 1.5f,
            ["crashmountainregion"] = 1.5f,
            ["hushedrivervalley"] = 1.5f,
            ["rivervalley"] = 1.5f,
            ["rivervalleyregion"] = 1.5f,
            ["ashcanyon"] = 1.5f,
            ["ashcanyonregion"] = 1.5f,
        };

        private static readonly HashSet<string> _loggedRegions = new();

        private static string NormRegion(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace(" ", "").Replace("_", "").ToLowerInvariant();
        }

        public static string GetCurrentRegionName()
        {
            try
            {
                string raw = GameManager.TryGetCurrentRegionName();
                if (string.IsNullOrEmpty(raw)) return null;

                if (_loggedRegions.Add(raw))
                {
                    FishingPlusLogger.Msg("[FishingPlus] REGION: '" + raw
                        + "' → norm='" + NormRegion(raw) + "'");
                }
                return raw;
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] GetCurrentRegionName: " + e.Message);
                return null;
            }
        }

        public static float GetRegionBonus(string rawRegionName)
        {
            if (string.IsNullOrEmpty(rawRegionName)) return 1.0f;
            string norm = NormRegion(rawRegionName);
            if (RegionBonuses.TryGetValue(norm, out float b)) return b;
            return 1.0f;
        }

        // ============================================================
        //  ПРАВИЛА СНАСТЕЙ
        // ============================================================
        private static Dictionary<string, float> Meat() => new()
        {
            ["GEAR_RawBurbot"] = Medium,
            ["GEAR_RawCohoSalmon"] = Normal,
            ["GEAR_RawGoldeye"] = None,
            ["GEAR_RawLakeWhiteFish"] = Normal,
            ["GEAR_RawRainbowTrout"] = Normal,
            ["GEAR_RawRedIrishLord"] = Normal,
            ["GEAR_RawRockfish"] = Best,
            ["GEAR_RawSmallMouthBass"] = Best,

            ["GEAR_RawLakeTrout"] = Medium,
            ["GEAR_RawDollyVarden"] = Medium,
            ["GEAR_RawGrayling"] = Small,
            ["GEAR_RawPike"] = Big,
            ["GEAR_RawLakeChub"] = Small,

            ["GEAR_RawCusk"] = Big,
            ["GEAR_RawChinook"] = Small,
            ["GEAR_RawHalibut"] = Small,
            ["GEAR_RawHerring"] = Small,
            ["GEAR_RawSardine"] = None,
        };

        public static readonly Dictionary<string, Dictionary<string, float>> Rules = new()
        {
            ["GEAR_RawMeatDeer"] = Meat(),
            ["GEAR_RawMeatRabbit"] = Meat(),
            ["GEAR_RawMeatWolf"] = Meat(),
            ["GEAR_RawMeatBear"] = Meat(),
            ["GEAR_RawMeatCougar"] = Meat(),
            ["GEAR_RawMeatPtarmigan"] = Meat(),
            ["GEAR_RawMeatMoose"] = Meat(),

            ["GEAR_CannedSardines"] = new()
            {
                ["GEAR_RawBurbot"] = Medium,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = Medium,
                ["GEAR_RawRockfish"] = Best,
                ["GEAR_RawSmallMouthBass"] = None,

                ["GEAR_RawLakeTrout"] = Small,
                ["GEAR_RawDollyVarden"] = Small,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawPike"] = None,
                ["GEAR_RawLakeChub"] = None,

                ["GEAR_RawCusk"] = Big,
                ["GEAR_RawChinook"] = Medium,
                ["GEAR_RawHalibut"] = Small,
                ["GEAR_RawHerring"] = Medium,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_DogFood"] = new()
            {
                ["GEAR_RawBurbot"] = Big,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = Best,
                ["GEAR_RawRockfish"] = None,
                ["GEAR_RawSmallMouthBass"] = None,

                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawPike"] = None,
                ["GEAR_RawLakeChub"] = None,

                ["GEAR_RawCusk"] = Best,
                ["GEAR_RawChinook"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_CannedHam"] = new()
            {
                ["GEAR_RawBurbot"] = Best,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawRockfish"] = None,
                ["GEAR_RawSmallMouthBass"] = None,

                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawPike"] = None,
                ["GEAR_RawLakeChub"] = None,

                ["GEAR_RawCusk"] = Big,
                ["GEAR_RawChinook"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_CannedCorn"] = new()
            {
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = Best,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawRockfish"] = None,
                ["GEAR_RawSmallMouthBass"] = None,

                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawPike"] = None,
                ["GEAR_RawLakeChub"] = Medium,

                ["GEAR_RawCusk"] = None,
                ["GEAR_RawChinook"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawSardine"] = Medium,
            },

            ["GEAR_AnimalFat"] = new()
            {
                ["GEAR_RawBurbot"] = Medium,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = Big,
                ["GEAR_RawLakeWhiteFish"] = Big,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = Medium,
                ["GEAR_RawRockfish"] = Medium,
                ["GEAR_RawSmallMouthBass"] = None,

                ["GEAR_RawLakeTrout"] = Small,
                ["GEAR_RawDollyVarden"] = Small,
                ["GEAR_RawGrayling"] = Big,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = Medium,

                ["GEAR_RawCusk"] = Medium,
                ["GEAR_RawChinook"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = Big,
                ["GEAR_RawSardine"] = Medium,
            },

            ["GEAR_CuredMeat"] = Meat(),

            ["GEAR_CuredFish"] = new()
            {
                ["GEAR_RawBurbot"] = Normal,
                ["GEAR_RawCohoSalmon"] = Best,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = Medium,
                ["GEAR_RawRedIrishLord"] = Normal,
                ["GEAR_RawRockfish"] = Normal,
                ["GEAR_RawSmallMouthBass"] = Small,

                ["GEAR_RawLakeTrout"] = Normal,
                ["GEAR_RawDollyVarden"] = Normal,
                ["GEAR_RawGrayling"] = Small,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = Small,

                ["GEAR_RawCusk"] = Normal,
                ["GEAR_RawChinook"] = Small,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = Normal,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_FishingBaitA"] = new()
            {
                ["GEAR_RawBurbot"] = Normal,
                ["GEAR_RawCohoSalmon"] = Medium,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = Medium,
                ["GEAR_RawRedIrishLord"] = Normal,
                ["GEAR_RawRockfish"] = Normal,
                ["GEAR_RawSmallMouthBass"] = Normal,

                ["GEAR_RawLakeTrout"] = Medium,
                ["GEAR_RawDollyVarden"] = Medium,
                ["GEAR_RawGrayling"] = Medium,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = Small,

                ["GEAR_RawCusk"] = Normal,
                ["GEAR_RawChinook"] = Medium,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = Small,
                ["GEAR_RawSardine"] = Small,
            },

            ["GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawBurbot"] = Medium,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = Big,
                ["GEAR_RawLakeWhiteFish"] = Big,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = Small,
                ["GEAR_RawRockfish"] = Small,
                ["GEAR_RawSmallMouthBass"] = Small,

                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawPike"] = Big,
                ["GEAR_RawLakeChub"] = Big,

                ["GEAR_RawCusk"] = Big,
                ["GEAR_RawChinook"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = Big,
                ["GEAR_RawSardine"] = Big,
            },

            ["GEAR_FishingLureB"] = new()
            {
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = Small,
                ["GEAR_RawRainbowTrout"] = Big,
                ["GEAR_RawRedIrishLord"] = Small,
                ["GEAR_RawRockfish"] = Small,
                ["GEAR_RawSmallMouthBass"] = Big,

                ["GEAR_RawLakeTrout"] = Small,
                ["GEAR_RawDollyVarden"] = Small,
                ["GEAR_RawGrayling"] = Big,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = Small,

                ["GEAR_RawCusk"] = Small,
                ["GEAR_RawChinook"] = Small,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = Small,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_FishingLureC"] = new()
            {
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawCohoSalmon"] = Small,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = Big,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawRockfish"] = Big,
                ["GEAR_RawSmallMouthBass"] = Big,

                ["GEAR_RawLakeTrout"] = Small,
                ["GEAR_RawDollyVarden"] = Small,
                ["GEAR_RawGrayling"] = Big,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = Small,

                ["GEAR_RawCusk"] = Small,
                ["GEAR_RawChinook"] = Small,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = Small,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_FishingLureD"] = new()
            {
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawCohoSalmon"] = Best,
                ["GEAR_RawGoldeye"] = Small,
                ["GEAR_RawLakeWhiteFish"] = Small,
                ["GEAR_RawRainbowTrout"] = Best,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawRockfish"] = None,
                ["GEAR_RawSmallMouthBass"] = Small,

                ["GEAR_RawLakeTrout"] = Best,
                ["GEAR_RawDollyVarden"] = Best,
                ["GEAR_RawGrayling"] = Big,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = None,

                ["GEAR_RawCusk"] = None,
                ["GEAR_RawChinook"] = Best,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawSardine"] = None,
            },

            // ---------- наши рыбы в роли наживки ----------
            // Златоглазка: как раньше, только пресноводные хищники
            [Goldeye] = new()
            {
                ["GEAR_RawBurbot"] = 4.5f,
                ["GEAR_RawCohoSalmon"] = 4.5f,
                ["GEAR_RawSmallMouthBass"] = 4.5f,
                ["GEAR_RawGoldeye"] = None,
                // Сельдевидный сиг на гольяна — практически не клюёт
                ["GEAR_RawLakeWhiteFish"] = 0.03f,
                ["GEAR_RawRainbowTrout"] = Normal,
                ["GEAR_RawRedIrishLord"] = Small,
                ["GEAR_RawRockfish"] = Small,

                ["GEAR_RawLakeTrout"] = Normal,
                ["GEAR_RawDollyVarden"] = Normal,
                ["GEAR_RawGrayling"] = Small,
                ["GEAR_RawPike"] = Medium,
                ["GEAR_RawLakeChub"] = Small,

                ["GEAR_RawCusk"] = Medium,
                ["GEAR_RawChinook"] = Medium,
                ["GEAR_RawHalibut"] = Small,
                ["GEAR_RawHerring"] = Medium,
                ["GEAR_RawSardine"] = Small,
            },

            // Сардина: морская наживка, тот же бонус 4.5
            [Sardine] = new()
            {
                ["GEAR_RawBurbot"] = 4.5f,
                ["GEAR_RawCohoSalmon"] = 4.5f,
                ["GEAR_RawSmallMouthBass"] = 4.5f,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = Small,
                ["GEAR_RawRainbowTrout"] = Small,
                ["GEAR_RawRedIrishLord"] = Medium,
                ["GEAR_RawRockfish"] = Medium,

                ["GEAR_RawLakeTrout"] = Small,
                ["GEAR_RawDollyVarden"] = Small,
                ["GEAR_RawGrayling"] = Small,
                ["GEAR_RawPike"] = Small,
                ["GEAR_RawLakeChub"] = Small,

                ["GEAR_RawCusk"] = Big,
                ["GEAR_RawChinook"] = Medium,
                ["GEAR_RawHalibut"] = Small,
                ["GEAR_RawHerring"] = Big,
                ["GEAR_RawSardine"] = Small,
            },

            // Сельдь: работает только на чавычу (удочкой) и палтуса (жерлицей)
            [Herring] = new()
            {
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawCohoSalmon"] = None,
                ["GEAR_RawSmallMouthBass"] = None,
                ["GEAR_RawGoldeye"] = None,
                ["GEAR_RawLakeWhiteFish"] = None,
                ["GEAR_RawRainbowTrout"] = None,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawRockfish"] = None,

                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawPike"] = None,
                ["GEAR_RawLakeChub"] = None,

                ["GEAR_RawCusk"] = None,
                ["GEAR_RawChinook"] = Big,
                ["GEAR_RawHalibut"] = Normal,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawSardine"] = None,
            },
        };

        // ============================================================
        //  КОМБО «наживка|приманка» → точные множители
        // ============================================================
        public static readonly Dictionary<string, Dictionary<string, float>> Combos = new()
        {
            // --- пресная вода ---
            ["GEAR_RawLakeChub|GEAR_FishingLureD"] = new()
            {
                ["GEAR_RawLakeTrout"] = 3.5f,
                ["GEAR_RawDollyVarden"] = 3.5f,
                ["GEAR_RawPike"] = 0.6f,
                ["GEAR_RawGrayling"] = 0.4f,
                ["GEAR_RawLakeChub"] = None,
                ["GEAR_RawRainbowTrout"] = 1.2f,
                ["GEAR_RawCohoSalmon"] = 0.8f,
            },

            ["GEAR_FishingBaitA|GEAR_FishingLureD"] = new()
            {
                ["GEAR_RawLakeTrout"] = 2.4f,
                ["GEAR_RawDollyVarden"] = 2.4f,
                ["GEAR_RawGrayling"] = 2.0f,
                ["GEAR_RawPike"] = 0.4f,
                ["GEAR_RawLakeChub"] = 0.4f,
            },

            ["GEAR_AnimalFat|GEAR_FishingLureD"] = new()
            {
                ["GEAR_RawGrayling"] = 3.5f,
                ["GEAR_RawLakeTrout"] = 1.4f,
                ["GEAR_RawDollyVarden"] = 1.2f,
                ["GEAR_RawPike"] = 0.5f,
                ["GEAR_RawLakeChub"] = 0.8f,
            },

            ["GEAR_RawLakeChub|GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawPike"] = 4.0f,
                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawGrayling"] = 0.5f,
                ["GEAR_RawLakeChub"] = 0.3f,
                ["GEAR_RawBurbot"] = 1.6f,
            },

            ["GEAR_FishingBaitA|GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawPike"] = 1.2f,
                ["GEAR_RawLakeChub"] = 0.6f,
                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
            },

            ["GEAR_AnimalFat|GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawLakeChub"] = 3.5f,
                ["GEAR_RawSardine"] = 3.5f,
                ["GEAR_RawGoldeye"] = 0.6f,
                ["GEAR_RawRainbowTrout"] = 0.3f,
                ["GEAR_RawCohoSalmon"] = 0.3f,
                ["GEAR_RawSmallMouthBass"] = 0.3f,
                ["GEAR_RawBurbot"] = 0.5f,
                ["GEAR_RawLakeWhiteFish"] = 0.4f,
                ["GEAR_RawRockfish"] = 0.4f,
                ["GEAR_RawRedIrishLord"] = 0.4f,
                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawPike"] = 0.3f,
                ["GEAR_RawGrayling"] = None,
                ["GEAR_RawCusk"] = 0.4f,
                ["GEAR_RawHerring"] = 0.4f,
                ["GEAR_RawChinook"] = None,
            },

            ["GEAR_CannedCorn|GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawLakeChub"] = 1.4f,
                ["GEAR_RawSardine"] = 1.4f,
                ["GEAR_RawGoldeye"] = 1.8f,
                ["GEAR_RawRainbowTrout"] = 0.2f,
                ["GEAR_RawCohoSalmon"] = 0.2f,
                ["GEAR_RawSmallMouthBass"] = 0.2f,
                ["GEAR_RawBurbot"] = 0.2f,
                ["GEAR_RawLakeTrout"] = None,
                ["GEAR_RawDollyVarden"] = None,
                ["GEAR_RawPike"] = 0.2f,
                ["GEAR_RawGrayling"] = None,
            },

            // --- морская вода ---
            ["GEAR_RawSardine|GEAR_FishingLureD"] = new()
            {
                ["GEAR_RawChinook"] = 3.0f,
                ["GEAR_RawCusk"] = None,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawSardine"] = None,
                ["GEAR_RawRockfish"] = None,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawCohoSalmon"] = 0.6f,
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawLakeChub"] = None,
            },

            ["GEAR_FishingBaitA|GEAR_FishingLureD"] = new()
            {
                ["GEAR_RawChinook"] = 1.5f,
                ["GEAR_RawCusk"] = None,
                ["GEAR_RawHerring"] = None,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawRockfish"] = None,
                ["GEAR_RawRedIrishLord"] = None,
                ["GEAR_RawCohoSalmon"] = 1.2f,
                ["GEAR_RawLakeTrout"] = 0.6f,
                ["GEAR_RawDollyVarden"] = 0.6f,
                ["GEAR_RawGrayling"] = 0.5f,
                ["GEAR_RawBurbot"] = None,
                ["GEAR_RawLakeChub"] = None,
                ["GEAR_RawSardine"] = None,
            },

            ["GEAR_RawSardine|GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawCusk"] = 3.0f,
                ["GEAR_RawHalibut"] = 1.2f,
                ["GEAR_RawHerring"] = 1.4f,
                ["GEAR_RawChinook"] = 0.5f,
                ["GEAR_RawSardine"] = 0.6f,
                ["GEAR_RawRockfish"] = 0.6f,
                ["GEAR_RawRedIrishLord"] = 0.6f,
            },

            ["GEAR_AnimalFat|GEAR_FishingLureA"] = new()
            {
                ["GEAR_RawHerring"] = 3.0f,
                ["GEAR_RawSardine"] = 2.0f,
                ["GEAR_RawCusk"] = 0.6f,
                ["GEAR_RawChinook"] = 0.2f,
                ["GEAR_RawHalibut"] = None,
                ["GEAR_RawRockfish"] = 0.5f,
                ["GEAR_RawRedIrishLord"] = 0.5f,
                ["GEAR_RawLakeWhiteFish"] = 0.4f,
                ["GEAR_RawCohoSalmon"] = 0.4f,
            },
        };

        // ============================================================
        //  НАШИ ПРИМАНКИ
        // ============================================================
        public const string LureBottom = "GEAR_FishingLureBottom";
        public const string LureFlyRig = "GEAR_FishingLureFlyRig";
        public const string LureJigHook = "GEAR_FishingLureJigHook";
        public const string LureSquid = "GEAR_FishingLureSquid";

        public static readonly HashSet<string> CustomLures = new()
        {
            LureBottom, LureFlyRig, LureJigHook, LureSquid
        };

        /// <summary>Приманки, которые можно ставить на жерлицу.</summary>
        public static readonly HashSet<string> TipupLures = new()
        {
            LureBottom, LureSquid
        };

        public static readonly HashSet<string> VanillaLures = new()
        {
            "GEAR_FishingLureA", "GEAR_FishingLureB", "GEAR_FishingLureC", "GEAR_FishingLureD"
        };

        /// <summary>Насколько урезаем модовых рыб на ванильных приманках.</summary>
        public const float VanillaLureModFishMultiplier = 0.5f;

        public static bool IsCustomLure(string name) => !string.IsNullOrEmpty(name) && CustomLures.Contains(name);
        public static bool IsTipupLure(string name) => !string.IsNullOrEmpty(name) && TipupLures.Contains(name);

        /// <summary>
        /// Пресеты наших приманок: рыба → относительный вес.
        /// Рыбы, которых нет в таблице, на снасть не клюют вообще (даже с наживкой).
        /// </summary>
        private static readonly Dictionary<string, Dictionary<string, float>> HolePresets = new()
        {
            // Донная оснастка: щука и менёк чаще, налим и лорд реже,
            // форель редко, палтус — только с сельдью и очень редко.
            [LureBottom] = new()
            {
                ["GEAR_RawPike"] = 6.0f,
                ["GEAR_RawCusk"] = 6.0f,
                ["GEAR_RawBurbot"] = 2.0f,
                ["GEAR_RawRedIrishLord"] = 2.0f,
                ["GEAR_RawLakeTrout"] = 1.0f,
                [Halibut] = 0.2f,
            },

            // Гирлянда с мушками: пресные лососи и хариус,
            // в море — радужка, реже кижуч, совсем редко чавыча.
            [LureFlyRig] = new()
            {
                ["GEAR_RawGrayling"] = 10.0f,
                ["GEAR_RawDollyVarden"] = 8.0f,
                ["GEAR_RawLakeWhiteFish"] = 0.3f,
                ["GEAR_RawLakeTrout"] = 1.2f,
                ["GEAR_RawRainbowTrout"] = 8.0f,
                ["GEAR_RawCohoSalmon"] = 3.0f,
                [Chinook] = 0.4f,
            },

            // Гирлянда с мормышками: мелочь — гольян и сардина,
            // златоглазка, сельдь, сиг; хариус и окунь совсем редко.
            [LureJigHook] = new()
            {
                ["GEAR_RawLakeChub"] = 10.0f,
                ["GEAR_RawGoldeye"] = 4.0f,
                ["GEAR_RawLakeWhiteFish"] = 3.0f,
                ["GEAR_RawGrayling"] = 0.3f,
                ["GEAR_RawSmallMouthBass"] = 0.2f,
                [Sardine] = 10.0f,
                [Herring] = 4.0f,
            },

            // Цепь кальмаров: у лунки — морской окунь и менёк,
            // палтус и чавыча только на жерлице.
            [LureSquid] = new()
            {
                ["GEAR_RawRockfish"] = 8.0f,
                ["GEAR_RawCusk"] = 4.0f,
            },
        };

        /// <summary>
        /// В какой воде живёт ванильная рыба из наших пресетов.
        /// Радужка, кижуч и чавыча у нас считаются морскими.
        /// </summary>
        private static readonly Dictionary<string, FishWater> PresetWater = new()
        {
            ["GEAR_RawBurbot"] = FishWater.Fresh,
            ["GEAR_RawGoldeye"] = FishWater.Fresh,
            ["GEAR_RawLakeWhiteFish"] = FishWater.Fresh,
            ["GEAR_RawSmallMouthBass"] = FishWater.Fresh,

            ["GEAR_RawRainbowTrout"] = FishWater.Salt,
            ["GEAR_RawCohoSalmon"] = FishWater.Salt,
            [Chinook] = FishWater.Salt,
            ["GEAR_RawRockfish"] = FishWater.Salt,
            ["GEAR_RawRedIrishLord"] = FishWater.Salt,
        };

        private static readonly Dictionary<string, Dictionary<string, float>> TipupPresets = new()
        {
            // Жерлица: налим, менёк и щука чаще; форель заметно реже, но крупнее.
            [LureBottom] = new()
            {
                ["GEAR_RawBurbot"] = 5.0f,
                ["GEAR_RawCusk"] = 5.0f,
                ["GEAR_RawPike"] = 5.0f,
                ["GEAR_RawRedIrishLord"] = 2.0f,
                ["GEAR_RawLakeTrout"] = 0.8f,
                [Halibut] = 0.2f,
            },

            // Жерлица с кальмаром: окунь и менёк — прилов, палтус и чавыча — редко.
            [LureSquid] = new()
            {
                ["GEAR_RawRockfish"] = 0.2f,
                ["GEAR_RawCusk"] = 0.1f,
                [Halibut] = 3.0f,
                [Chinook] = 1.2f,
            },
        };

        /// <summary>
        /// Тонкая настройка весов для конкретной пары «приманка + наживка».
        /// Множитель применяется к весу из пресета.
        /// </summary>
        private static readonly Dictionary<string, Dictionary<string, float>> LureBaitTweaks = new()
        {
            // FlyRig на FishingBaitA: мальма должна обгонять хариуса
            [LureFlyRig + "|" + FishingBaitA] = new()
            {
                ["GEAR_RawDollyVarden"] = 3.0f,
                ["GEAR_RawGrayling"] = 0.35f,
            },

            // FlyRig на мясо / вяленое мясо: хариус 23%, сиг и форель по 7%, остальное мальме
            [LureFlyRig + "|" + CuredMeat] = new()
            {
                ["GEAR_RawGrayling"] = 0.1168f,
                ["GEAR_RawLakeWhiteFish"] = 0.3386f,
                ["GEAR_RawLakeTrout"] = 0.3292f,
            },

            // FlyRig на вяленую рыбу: сиг не берёт, хариус 23%, форель 7%
            [LureFlyRig + "|" + CuredFish] = new()
            {
                ["GEAR_RawGrayling"] = 0.1052f,
                ["GEAR_RawLakeTrout"] = 0.2963f,
            },
        };

        private static readonly HashSet<string> MeatBaits = new()
        {
            "GEAR_RawMeatDeer", "GEAR_RawMeatRabbit", "GEAR_RawMeatWolf", "GEAR_RawMeatBear",
            "GEAR_RawMeatCougar", "GEAR_RawMeatPtarmigan", "GEAR_RawMeatMoose"
        };

        /// <summary>Привлекательность наживки для рыбы: 0 — не привлекает.</summary>
        private static float BaitRule(string baitName, string fishName)
        {
            if (string.IsNullOrEmpty(baitName)) return Normal;
            if (!Rules.TryGetValue(baitName, out var rule)) return None;
            return rule.TryGetValue(fishName, out float value) ? value : None;
        }

        private static float CustomLureMultiplier(string baitName, string lureName, string fishName, FishWater water, bool isTipup)
        {
            var presets = isTipup ? TipupPresets : HolePresets;
            if (!presets.TryGetValue(lureName, out var table)) return None;
            if (!table.TryGetValue(fishName, out float value) || value <= 0f) return None;

            // Ванильная рыба тоже держится своей воды
            if (PresetWater.TryGetValue(fishName, out FishWater fishWater)
                && water != FishWater.Unknown
                && fishWater != water)
                return None;

            // Донная оснастка: палтус берёт только с сельдью
            if (fishName == Halibut && lureName == LureBottom && baitName != Herring) return None;

            // Кальмар: палтус и чавыча — только на жерлице
            if ((fishName == Halibut || fishName == Chinook) && lureName == LureSquid && !isTipup) return None;

            // Кальмар — морская снасть, златоглазка на ней не работает
            if (lureName == LureSquid && baitName == Goldeye) return None;

            // FlyRig: сельдь, консервированные сардины, златоглазка и сардина гасят снасть
            if (lureName == LureFlyRig
                && (baitName == Herring || baitName == CannedSardines
                    || baitName == Goldeye || baitName == Sardine))
                return None;

            // JigHook: златоглазка, сардина и консервы гасят снасть
            if (lureName == LureJigHook
                && (baitName == Goldeye || baitName == Sardine || baitName == CannedSardines))
                return None;

            // Bottom: озёрный гольян возвращает щуку
            // (в Rules для гольяна-наживки записи нет, поэтому проверяем отдельно)
            if (lureName == LureBottom && fishName == "GEAR_RawPike" && baitName == LakeChub)
                return value;

            // Наживка должна привлекать рыбу: не клюёт на наживку — не клюнет и с приманкой
            if (BaitRule(baitName, fishName) <= 0f) return None;

            // Bottom: на жир, вяленое мясо, вяленую рыбу и FishingBaitA щука не берёт
            // (возвращается только на озёрного гольяна или златоглазку)
            if (lureName == LureBottom && fishName == "GEAR_RawPike"
                && (baitName == AnimalFat || baitName == CuredMeat
                    || baitName == CuredFish || baitName == FishingBaitA))
                return None;

            // FlyRig: на жир мальма и озёрная форель не берут, приоритет у хариуса
            if (lureName == LureFlyRig && baitName == AnimalFat
                && (fishName == "GEAR_RawDollyVarden" || fishName == "GEAR_RawLakeTrout"))
                return None;

            // JigHook: на мясо, вяленое мясо, вяленую рыбу и FishingBaitA гольян не берёт
            if (lureName == LureJigHook && fishName == "GEAR_RawLakeChub"
                && (baitName == FishingBaitA || baitName == CuredMeat
                    || baitName == CuredFish || MeatBaits.Contains(baitName)))
                return None;

            // Точечные правки под конкретную пару «приманка + наживка».
            // Сырое мясо идёт по тем же правилам, что и вяленое.
            string tweakKey = lureName + "|" + baitName;
            if (MeatBaits.Contains(baitName)) tweakKey = lureName + "|" + CuredMeat;

            if (LureBaitTweaks.TryGetValue(tweakKey, out var tweak)
                && tweak.TryGetValue(fishName, out float tweakValue))
                value *= tweakValue;

            return value;
        }

        /// <summary>
        /// Итоговый множитель для рыбы при выбранной наживке и приманке.
        /// 0 — рыба не клюнет.
        /// </summary>
        public static float GetMultiplier(string baitName, string lureName, string fishName, FishWater water)
        {
            if (string.IsNullOrEmpty(fishName)) return None;

            // Имена вида «GEAR_...(Clone)» приводим к чистому виду
            if (!string.IsNullOrEmpty(baitName)) baitName = FishPlusRegistry.Normalize(baitName);
            if (!string.IsNullOrEmpty(lureName)) lureName = FishPlusRegistry.Normalize(lureName);
            fishName = FishPlusRegistry.Normalize(fishName);

            // Наши рыбы водятся только в своей воде
            if (FishData.IsOurs(fishName)
                && water != FishWater.Unknown
                && FishData.WaterOf(fishName) != water)
                return None;

            // Наживки тоже привязаны к воде
            if (!string.IsNullOrEmpty(baitName)
                && water != FishWater.Unknown
                && ((baitName == LakeChub && water == FishWater.Salt)
                    || (baitName == Sardine && water == FishWater.Fresh)
                    || (baitName == Goldeye && water == FishWater.Salt)
                    || (baitName == Herring && water == FishWater.Fresh)))
                return None;

            // Наши приманки работают по пресетам: чужие рыбы не клюют
            if (IsCustomLure(lureName))
                return CustomLureMultiplier(baitName, lureName, fishName, water, FishingContext.CurrentIsTipup);

            bool vanilla = VanillaLures.Contains(lureName);

            // Палтус: жерлица на сельдь без приманки.
            // С ванильными приманками не берёт вовсе.
            if (fishName == Halibut)
            {
                if (vanilla) return None;
                return (FishingContext.CurrentIsTipup && baitName == Herring) ? Normal : None;
            }

            float m = Normal;
            bool hasBait = !string.IsNullOrEmpty(baitName);
            bool hasLure = !string.IsNullOrEmpty(lureName);

            if (hasBait && Rules.TryGetValue(baitName, out var baitRule))
                m = baitRule.TryGetValue(fishName, out float bm) ? bm : None;

            if (hasLure && Rules.TryGetValue(lureName, out var lureRule))
                m *= lureRule.TryGetValue(fishName, out float lm) ? lm : None;

            if (hasBait && hasLure
                && Combos.TryGetValue(baitName + "|" + lureName, out var combo)
                && combo.TryGetValue(fishName, out float cm))
                m = cm;

            // Ванильные приманки: чавычу и палтуса убрали совсем,
            // с FishingLureA не ловятся гольян и сардина,
            // шанс модовых рыб урезан вдвое.
            if (vanilla)
            {
                if (fishName == Chinook || fishName == Halibut) return None;
                if (lureName == "GEAR_FishingLureA" && (fishName == LakeChub || fishName == Sardine)) return None;
                if (FishData.IsOurs(fishName)) m *= VanillaLureModFishMultiplier;
            }

            return m < 0f ? 0f : m;
        }
    }
}
