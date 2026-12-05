using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace FishingPlus
{
    internal static class FishPlusRegistry
    {
        private static readonly HashSet<string> _raw = new()
        {
            "GEAR_RawChinook", "GEAR_RawCusk", "GEAR_RawDollyVarden", "GEAR_RawGrayling",
            "GEAR_RawHalibut", "GEAR_RawHerring", "GEAR_RawLakeChub", "GEAR_RawLakeTrout",
            "GEAR_RawPike", "GEAR_RawSardine",
        };

        private static readonly HashSet<string> _cooked = new()
        {
            "GEAR_CookedChinook", "GEAR_CookedCusk", "GEAR_CookedDollyVarden", "GEAR_CookedGrayling",
            "GEAR_CookedHalibut", "GEAR_CookedHerring", "GEAR_CookedLakeTrout", "GEAR_CookedPike",
        };

        private static readonly HashSet<string> _reported = new();

        public static bool IsRaw(string name) => _raw.Contains(name);

        public static bool IsCooked(string name) => _cooked.Contains(name);

        public static bool IsOurFish(string name) => IsRaw(name) || IsCooked(name);

        public static string Normalize(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            int cut = name.IndexOf('(');
            if (cut > 0) name = name.Substring(0, cut);
            return name.Trim();
        }

        public static void ApplyTo(FoodItem foodItem, string rawName)
        {
            if (foodItem == null) return;

            string name = Normalize(rawName);
            if (!IsOurFish(name)) return;

            if (foodItem.m_IsFish)
            {
                if (_reported.Add("already:" + name))
                    FishingPlusLogger.Msg("[FishingPlus] FISH уже стоял: " + name);
                return;
            }

            foodItem.m_IsFish = true;

            if (_reported.Add(name))
                FishingPlusLogger.Msg("[FishingPlus] FISH: " + name);
        }

        public static void Apply(GearItem gearItem)
        {
            if (gearItem == null) return;
            ApplyTo(gearItem.m_FoodItem, gearItem.name);
        }

        public static void Sweep()
        {
            try
            {
                GearItem[] all = Resources.FindObjectsOfTypeAll<GearItem>();
                if (all == null) return;

                int ours = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    GearItem gearItem = all[i];
                    if (gearItem == null) continue;
                    string name = Normalize(gearItem.name);
                    if (!IsOurFish(name)) continue;
                    ours++;
                    Apply(gearItem);
                }

                FishingPlusLogger.Msg("[FishingPlus] Сметание: предметов " + all.Length + ", наших " + ours);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] FishSweep: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    [HarmonyPatch(typeof(FoodItem), nameof(FoodItem.Awake))]
    internal static class FishFlagOnFoodAwake
    {
        private static void Postfix(FoodItem __instance)
        {
            try
            {
                if (__instance == null) return;
                FishPlusRegistry.ApplyTo(__instance, __instance.gameObject.name);

                GearItem gearItem = __instance.GetComponent<GearItem>();
                if (gearItem != null) OpenedFishModel.Apply(gearItem);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] FishFlagOnFoodAwake: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    [HarmonyPatch(typeof(Panel_IceFishing), "RefreshRows")]
    internal static class FishFlagSweepOnPanel
    {
        private static void Prefix()
        {
            FishPlusRegistry.Sweep();
            FishMass.Sweep();
        }
    }
}
