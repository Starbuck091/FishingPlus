using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.IntBackedUnit;
using UnityEngine;

namespace FishingPlus
{
    /// <summary>
    /// Вес рыбы в сейве не хранится: при загрузке GearItem берёт его из префаба.
    /// Восстанавливаем вес из калорий — плотность (ккал/кг) у префаба постоянная,
    /// а калории сохраняются.
    /// </summary>
    internal static class FishMass
    {
        private static readonly ItemWeight OneKg = ItemWeight.FromKilograms(1f);

        private static readonly Dictionary<string, float> CaloriesPerKg = new()
        {
            ["GEAR_RawLakeChub"] = 1000f,
            ["GEAR_CookedLakeChub"] = 1000f,
            ["GEAR_RawSardine"] = 1000f,
            ["GEAR_CookedSardine"] = 1000f,
            ["GEAR_RawLakeTrout"] = 720f,
            ["GEAR_CookedLakeTrout"] = 1350f,
            ["GEAR_RawGrayling"] = 690f,
            ["GEAR_CookedGrayling"] = 1293.75f,
            ["GEAR_RawPike"] = 328f,
            ["GEAR_CookedPike"] = 615f,
            ["GEAR_RawDollyVarden"] = 570.67f,
            ["GEAR_CookedDollyVarden"] = 1070f,
            ["GEAR_RawCusk"] = 356f,
            ["GEAR_CookedCusk"] = 667.5f,
            ["GEAR_RawHerring"] = 1450f,
            ["GEAR_CookedHerring"] = 2718.75f,
            ["GEAR_RawChinook"] = 711f,
            ["GEAR_CookedChinook"] = 1333.13f,
            ["GEAR_RawHalibut"] = 438.22f,
            ["GEAR_CookedHalibut"] = 821.66f,
        };

        public static float WeightKg(GearItem gi)
        {
            if (gi == null) return 0f;
            return gi.WeightKG / OneKg;
        }

        public static void SetWeightKg(GearItem gi, float kg)
        {
            if (gi == null) return;
            gi.WeightKG = ItemWeight.FromKilograms(kg);
        }

        public static void SetCalories(GearItem gi, float calories)
        {
            if (gi == null || calories <= 0f) return;

            FoodItem fi = gi.m_FoodItem;
            if (fi == null) return;

            fi.m_CaloriesRemaining = calories;
            fi.m_CaloriesTotal = calories;
        }

        public static void SetCaloriesFromWeight(GearItem gi)
        {            if (gi == null) return;

            string name = FishPlusRegistry.Normalize(gi.name);
            if (!CaloriesPerKg.TryGetValue(name, out float perKg) || perKg <= 0f) return;

            SetCalories(gi, WeightKg(gi) * perKg);
        }

        /// <summary>Плотность калорий вида из таблицы (0 — если вид не наш).</summary>
        public static float Density(string gearName)
        {
            string name = FishPlusRegistry.Normalize(gearName);
            return CaloriesPerKg.TryGetValue(name, out float perKg) ? perKg : 0f;
        }

        /// <summary>Страховка: проходит по всем нашим рыбам и восстанавливает вес.</summary>
        public static void Sweep()
        {
            try
            {
                GearItem[] all = Resources.FindObjectsOfTypeAll<GearItem>();
                if (all == null) return;

                int fixedCount = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    GearItem gi = all[i];
                    if (gi == null) continue;
                    if (!FishPlusRegistry.IsOurFish(FishPlusRegistry.Normalize(gi.name))) continue;
                    if (TryRestore(gi))
                    {
                        FishCooking.Apply(gi);
            CookedWeightFix.NoteRaw(gi);
                        fixedCount++;
                    }
                }

                if (fixedCount > 0)
                    FishingPlusLogger.Msg("[FishingPlus] Восстановлен вес рыб: " + fixedCount);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] FishMass.Sweep: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>Восстанавливает вес по калориям. true — если вес изменён.</summary>
        public static bool TryRestore(GearItem gi)
        {
            if (gi == null) return false;

            string name = FishPlusRegistry.Normalize(gi.name);
            if (!FishPlusRegistry.IsOurFish(name)) return false;
            if (!CaloriesPerKg.TryGetValue(name, out float perKg) || perKg <= 0f) return false;

            FoodItem fi = gi.m_FoodItem;
            if (fi == null) return false;

            float calories = fi.m_CaloriesRemaining;
            if (calories <= 0.01f) return false;

            float kg = calories / perKg;
            if (kg < 0.005f) return false;

            float current = WeightKg(gi);
            if (Math.Abs(current - kg) < 0.002f) return false;

            SetWeightKg(gi, kg);
            FishingPlusLogger.Msg("[FishingPlus] Вес восстановлен из калорий: " + name
                + " " + current.ToString("F3") + " → " + kg.ToString("F3") + " кг");
            return true;
        }
    }

    /// <summary>Время готовки: 10 минут на каждый килограмм веса рыбы.</summary>
    internal static class FishCooking
    {
        public const float MinutesPerKg = 10f;

        /// <summary>Выход масла на килограмм сырого веса (как m_LitersLampOilPerKG у ванили).</summary>
        private static readonly Dictionary<string, float> LampOilPerKg = new()
        {
            ["GEAR_RawHerring"] = 0.040f,
            ["GEAR_RawChinook"] = 0.035f,
            ["GEAR_RawHalibut"] = 0.022f,
            ["GEAR_RawLakeTrout"] = 0.020f,
            ["GEAR_RawDollyVarden"] = 0.016f,
            ["GEAR_RawCusk"] = 0.012f,
            ["GEAR_RawGrayling"] = 0.010f,
            ["GEAR_RawPike"] = 0.008f,
        };

        public static void Apply(GearItem gi)
        {
            if (gi == null) return;

            string name = FishPlusRegistry.Normalize(gi.name);
            if (!FishPlusRegistry.IsOurFish(name)) return;

            Cookable cookable = gi.m_Cookable;
            if (cookable == null) return;

            float oilPerKg = 0f;
            if (LampOilPerKg.TryGetValue(name, out float oil))
            {
                oilPerKg = oil;
                cookable.m_LitersLampOilPerKG = oilPerKg;
            }

            float kg = FishMass.WeightKg(gi);
            if (kg <= 0f) return;

            float minutes = Mathf.Max(1f, MinutesPerKg * kg);
            cookable.m_CookTimeMinutes = minutes;

            FishingPlusLogger.Msg("[FishingPlus] Готовка " + name + ": "
                + kg.ToString("F2") + " кг → " + minutes.ToString("F1") + " мин"
                + (oilPerKg > 0f ? ", масло " + oilPerKg.ToString("F3") + " л/кг" : ""));
        }
    }

    internal static class FishRestoreHooks
    {
        public static void Restore(GearItem gi)
        {
            if (gi == null) return;
            if (!FishMass.TryRestore(gi)) return;
            FishCooking.Apply(gi);
            CookedWeightFix.NoteRaw(gi);
        }
    }

    /// <summary>После загрузки предмета из сейва.</summary>
    [HarmonyPatch(typeof(GearItem), "Deserialize", new Type[] { typeof(GearItemSaveDataProxy), typeof(bool) })]
    internal static class RestoreFishWeightOnLoad
    {
        private static void Postfix(GearItem __instance)
        {
            try { FishRestoreHooks.Restore(__instance); }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] RestoreFishWeight(load): "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    /// <summary>Игра переигрывает вес из диапазона префаба — возвращаем наш.</summary>
    [HarmonyPatch(typeof(GearItem), "MaybeRollRandomWeightAndCalories")]
    internal static class RestoreFishWeightAfterRoll
    {
        private static void Postfix(GearItem __instance)
        {
            try { FishRestoreHooks.Restore(__instance); }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] RestoreFishWeight(roll): "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    /// <summary>Калории приходят раньше веса — держим как дополнительную точку.</summary>
    [HarmonyPatch(typeof(FoodItem), nameof(FoodItem.Deserialize))]
    internal static class RestoreFishWeightOnFoodDeserialize
    {
        private static void Postfix(FoodItem __instance)
        {
            try
            {
                if (__instance == null) return;

                GearItem gi = __instance.m_GearItem;
                if (gi == null)
                {
                    try { gi = __instance.GetComponent<GearItem>(); } catch { }
                }
                if (gi == null) return;

                FishRestoreHooks.Restore(gi);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] RestoreFishWeight(food): "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
