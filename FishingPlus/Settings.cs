using System;
using ModSettings;
using UnityEngine;

namespace FishingPlus
{
    /// <summary>
    /// РќР°СЃС‚СЂРѕР№РєРё РјРѕРґР°. Р—РЅР°С‡РµРЅРёСЏ РїРѕ СѓРјРѕР»С‡Р°РЅРёСЋ РїРѕРІС‚РѕСЂСЏСЋС‚ С‚РµРєСѓС‰РµРµ РїРѕРІРµРґРµРЅРёРµ.
    /// РџРѕРґРїРёСЃРё РЅР° Р°РЅРіР»РёР№СЃРєРѕРј Р·РґРµСЃСЊ, СЂСѓСЃСЃРєРёРµ РїРѕРґСЃС‚Р°РІР»СЏРµС‚ ModSettingsPatch.
    /// </summary>
    public class FishPlusSettings : JsonModSettings
    {
        internal static FishPlusSettings Instance { get; private set; }

        public static void Create()
        {
            if (Instance == null)
            {
                Instance = new FishPlusSettings();
                Instance.AddToModSettings("FishingPlus");
            }
        }

        public FishPlusSettings() : base("FishingPlus")
        {
        }

        public enum Level { VeryLow, Low, Medium, High, VeryHigh }

        [Section("Fishing")]
        [Name("Fish amount")]
        [Description("How many fish a fresh ice hole can give before it needs rest.")]
        [Choice("Very low", "Low", "Medium", "High", "Very high")]
        public Level FishAmount = Level.Medium;

        [Name("Bite rate multiplier")]
        [Description("Global bite speed. Higher values mean fish bite more often.")]
        [Choice("Very low", "Low", "Medium", "High", "Very high")]
        public Level BiteRate = Level.Medium;

        [Name("Fish weight multiplier")]
        [Description("Global weight bonus for caught fish. Record-sized fish stay rare and are not raised above their maximum.")]
        [Choice("Very low", "Low", "Medium", "High", "Very high")]
        public Level FishWeight = Level.Medium;

        [Name("Rainbow trout and coho in freshwater")]
        [Description("Allow rainbow trout and coho salmon to be caught in freshwater lakes and rivers.")]
        public bool TroutCohoFreshwater = true;

        [Name("Aurora bonus")]
        [Description("Fish bite noticeably more actively during the northern lights.")]
        public bool AuroraBonus = true;

        [Name("Big fish chance")]
        [Description("Chance, in percent, that a caught fish is larger than its usual weight range.")]
        [Slider(0, 100, 101)]
        public float BigFishChance = 18f;

        [Section("Ice hole")]
        [Name("Ice hole depletion")]
        [Description("An ice hole runs out of fish after a number of catches and then needs rest time.")]
        public bool Depletion = true;

        [Name("Rest: minimum days")]
        [Description("Minimum rest time for a depleted ice hole, in days.")]
        [Slider(1, 14)]
        public int RestMinDays = 1;

        [Name("Rest: maximum days")]
        [Description("Maximum rest time for a depleted ice hole, in days.")]
        [Slider(1, 30)]
        public int RestMaxDays = 7;

        [Name("Tip-up wait time")]
        [Description("How long a tip-up waits for a bite. Lower values mean faster bites.")]
        [Choice("Very low", "Low", "Medium", "High", "Very high")]
        public Level TipUpWait = Level.Medium;

        [Section("Diagnostics")]
        [Name("Verbose logging")]
        [Description("Write detailed fishing logs to UserData/FishingPlus/FishingPlus.log.")]
        public bool VerboseLog = false;

        protected override void OnChange(System.Reflection.FieldInfo field, object oldValue, object newValue)
        {
            base.OnChange(field, oldValue, newValue);

            try
            {
                if (field.Name == nameof(RestMinDays) && RestMinDays > RestMaxDays)
                {
                    RestMaxDays = RestMinDays;
                }
                else if (field.Name == nameof(RestMaxDays) && RestMaxDays < RestMinDays)
                {
                    RestMinDays = RestMaxDays;
                }
            }
            catch { }
        }

        // ---------------- Р—РЅР°С‡РµРЅРёСЏ РґР»СЏ РєРѕРґР° ----------------

        private static readonly float[] AmountMultipliers = { 0.5f, 0.75f, 1.0f, 1.5f, 2.0f };
        private static readonly float[] BiteTimeMultipliers = { 1.5f, 1.25f, 1.0f, 0.8f, 0.65f };
        private static readonly float[] WeightMultipliers = { 0.6f, 0.8f, 1.0f, 1.25f, 1.5f };
        private static readonly float[] TipUpWaitMultipliers = { 0.25f, 0.5f, 1.0f, 1.5f, 2.0f };

        private static int Index(int value) => Mathf.Clamp(value, 0, 4);

        private static float Pick(float[] table, int index)
        {
            return table[Index(index)];
        }

        public static float FishAmountMultiplier => Pick(AmountMultipliers, Instance != null ? (int)Instance.FishAmount : 2);

        public static float BiteTimeMultiplier => Pick(BiteTimeMultipliers, Instance != null ? (int)Instance.BiteRate : 2);

        public static float WeightMultiplier => Pick(WeightMultipliers, Instance != null ? (int)Instance.FishWeight : 2);

        public static float TipUpWaitMultiplier => Pick(TipUpWaitMultipliers, Instance != null ? (int)Instance.TipUpWait : 2);

        public static bool TroutCohoAllowed => Instance == null || Instance.TroutCohoFreshwater;

        public static bool AuroraEnabled => Instance == null || Instance.AuroraBonus;

        /// <summary>Р”РѕР»СЏ РєСЂСѓРїРЅС‹С… СЌРєР·РµРјРїР»СЏСЂРѕРІ, 0..1.</summary>
        public static float BigFishChance01
        {
            get
            {
                float percent = Instance != null ? Instance.BigFishChance : 18f;
                return Mathf.Clamp(percent, 0f, 100f) / 100f;
            }
        }

        public static bool DepletionEnabled => Instance == null || Instance.Depletion;

        public static float RestMinDaysValue => Instance != null ? Mathf.Max(1, Instance.RestMinDays) : 1f;

        public static float RestMaxDaysValue => Instance != null ? Mathf.Max(1, Instance.RestMaxDays) : 7f;

        public static bool Verbose => Instance != null && Instance.VerboseLog;
    }
}




