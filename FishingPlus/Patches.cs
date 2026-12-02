using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppTLD.Gear;
using Il2CppTLD.Gameplay;
using Il2CppTLD.Gameplay.Fishing;
using Il2CppTLD.IntBackedUnit;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace FishingPlus
{
    /// <summary>
    /// Настройки жерлиц и златоглазки-наживки.
    /// Меняйте цифры — код не трогайте.
    /// </summary>
    internal static class TipUpConfig
    {
        public const float MIN_MINUTES = 240f;    // 4 часа
        public const float MAX_MINUTES = 480f;    // 8 часов
        public const float SQUID_MIN_MINUTES = 720f;   // 12 часов
        public const float SQUID_MAX_MINUTES = 2880f;  // 48 часов
        public const float SIZE_MULT = 2.0f;      // +100% к размеру
        public const float BOTTOM_TIPUP_SIZE_MULT = 1.5f; // щука и форель на донку ещё крупнее
        public const float CAPACITY_MULT = 2.5f;  // +150% к ёмкости
        public const float GOLDEYE_SIZE_MULT = 1.5f; // +50% к размеру от златоглазки
        public const float AURORA_MULT = 0.40f;
        public const float ELECTRO_FOG_MULT = 0.45f;
    }

    // 1. Выбор наживки
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.SetSelectedBait))]
    internal static class LogBait
    {
        private static void Postfix(GearItem baitGearItem)
        {
            if (baitGearItem == null) { FishingPlusLogger.Msg("Наживка снята"); return; }
            BaitItem bait = baitGearItem.GetComponent<BaitItem>();
            FishingPlusLogger.Msg("Наживка: " + baitGearItem.name
                + " | BaitItem: " + (bait != null)
                + (bait != null ? " | MinFishWeightModifier = " + bait.m_MinFishWeightModifier : ""));
        }
    }

    // 2. Выбор приманки
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.SetSelectedLure))]
    internal static class LogLure
    {
        private static void Postfix(GearItem lureGearItem)
        {
            if (lureGearItem == null) { FishingPlusLogger.Msg("Приманка снята"); return; }
            LureItem lure = lureGearItem.GetComponent<LureItem>();
            FishingPlusLogger.Msg("Приманка: " + lureGearItem.name
                + " | LureItem: " + (lure != null)
                + (lure != null ? " | CatchModifier = " + lure.m_CatchModifier
                                  + " | RareFishModifier = " + lure.m_RareFishModifier : ""));
        }
    }

    // 3. Что лежит в списках окна рыбалки + детектор региона
    [HarmonyPatch(typeof(Panel_IceFishing), "RefreshRows")]
    internal static class LogRows
    {
        private static void Postfix(Panel_IceFishing __instance)
        {
            try { FishBaitRules.GetCurrentRegionName(); } catch { }

            Dump("ПРИМАНКИ", __instance.m_LureSelection);
            Dump("НАЖИВКИ", __instance.m_BaitSelection);
        }

        private static void Dump(string title, IceFishingSelectionRow row)
        {
            if (row == null || row.m_Items == null) { FishingPlusLogger.Msg(title + ": пусто"); return; }
            FishingPlusLogger.Msg(title + ": предметов " + row.m_Items.Count);
            for (int i = 0; i < row.m_Items.Count; i++)
            {
                GearItem g = row.m_Items[i];
                if (g == null) continue;
                FishingPlusLogger.Msg("   " + g.name
                    + " | BaitItem: " + (g.GetComponent<BaitItem>() != null)
                    + " | LureItem: " + (g.GetComponent<LureItem>() != null));
            }
        }
    }

    // 4. Можно ли рыбачить сейчас
    [HarmonyPatch(typeof(Panel_IceFishing), nameof(Panel_IceFishing.CanDoFishing))]
    internal static class LogCanDo
    {
        private static string last = "";

        private static void Postfix(Panel_IceFishing __instance, bool __result)
        {
            string bait = GetSelectedItemName(__instance.m_BaitSelection);
            string lure = GetSelectedItemName(__instance.m_LureSelection);

            string now = "CanDoFishing = " + __result + " | наживка: " + bait + " | приманка: " + lure;
            if (now == last) return;
            last = now;
            FishingPlusLogger.Msg(now);
        }

        private static string GetSelectedItemName(IceFishingSelectionRow row)
        {
            if (row == null) return "нет";
            try
            {
                GearItem item = row.SelectedItem;
                return item != null ? item.name : "нет";
            }
            catch (ArgumentOutOfRangeException) { return "нет"; }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("LogCanDo: " + e.GetType().Name);
                return "нет";
            }
        }
    }

    // 5. Учёт улова и истощение лунок (in-memory)
    internal static class HoleTracker
    {
        public class HoleState
        {
            public int CapacityFish;
            public int CaughtFish;
            public bool IsDepleted;
            public float DepletedAtGameHours;
            public float RestHours;
            public float LastDepletionLogGameHours = -9999f;
            public bool HasHadTipup;

            public bool IsResting => FishPlusSettings.DepletionEnabled
                && IsDepleted
                && GetCurrentGameHours() < DepletedAtGameHours + RestHours;
            public float HoursRemaining => UnityEngine.Mathf.Max(0f, DepletedAtGameHours + RestHours - GetCurrentGameHours());

            public void Reset()
            {
                CaughtFish = 0;
                IsDepleted = false;
                DepletedAtGameHours = 0f;
                CapacityFish = RollCapacityFish();
                RestHours = UnityEngine.Random.Range(
                    FishPlusSettings.RestMinDaysValue,
                    FishPlusSettings.RestMaxDaysValue) * 24f;
                LastDepletionLogGameHours = -9999f;
                HasHadTipup = false;
            }
        }

        private static readonly Dictionary<string, HoleState> _states = new();

        public static void ResetAll()
        {
            _states.Clear();
            FishingPlusLogger.Msg("[FishingPlus] Все лунки сброшены.");
        }

        public static HoleState GetOrCreate(IceFishingHole hole)
        {
            string key = GetKey(hole);
            if (!_states.TryGetValue(key, out var state))
            {
                state = new HoleState();
                state.Reset();
                _states[key] = state;
                FishingPlusLogger.Msg("[FishingPlus] Новая лунка " + key
                    + ": ёмкость " + state.CapacityFish + " рыб"
                    + ", отдых " + (state.RestHours / 24f).ToString("F1") + " дн.");
            }
            else if (state.IsDepleted && !state.IsResting)
            {
                state.Reset();
                FishingPlusLogger.Msg("[FishingPlus] Лунка " + key
                    + " восстановилась: ёмкость " + state.CapacityFish + " рыб"
                    + ", отдых " + (state.RestHours / 24f).ToString("F1") + " дн.");
            }
            return state;
        }

        public static void AddCatch(IceFishingHole hole)
        {
            if (!FishPlusSettings.DepletionEnabled) return;

            var state = GetOrCreate(hole);
            bool hasTipup = hole.m_ActiveTipup != null;

            // Жерлица обходит истощение — учитываем улов даже в resting-состоянии
            if (state.IsResting && !hasTipup)
            {
                FishingPlusLogger.Msg("[FishingPlus] Улов в истощённой лунке — не учитывается.");
                return;
            }

            state.CaughtFish++;
            FishingPlusLogger.Msg("[FishingPlus] Улов: " + state.CaughtFish + "/" + state.CapacityFish + " рыб");

            if (!state.IsDepleted && state.CaughtFish >= state.CapacityFish)
            {
                state.IsDepleted = true;
                state.DepletedAtGameHours = GetCurrentGameHours();
                FishingPlusLogger.Warning("[FishingPlus] !!! ЛУНКА ИСТОЩЕНА !!! Поймано "
                    + state.CaughtFish + "/" + state.CapacityFish + " рыб. Отдых "
                    + (state.RestHours / 24f).ToString("F1") + " дн.");
            }
        }

        public static bool TryLogDepletion(IceFishingHole hole)
        {
            var state = GetOrCreate(hole);
            if (!state.IsResting) return false;

            float now = GetCurrentGameHours();
            if (now - state.LastDepletionLogGameHours < 1f) return true;

            state.LastDepletionLogGameHours = now;
            FishingPlusLogger.Warning("[FishingPlus] ИСТОЩЁННАЯ ЛУНКА ("
                + state.CaughtFish + "/" + state.CapacityFish + " рыб). Отдых ещё "
                + state.HoursRemaining.ToString("F0") + " ч.");
            return true;
        }

        private static string GetKey(IceFishingHole hole)
        {
            try
            {
                var pos = hole.transform.position;
                return UnityEngine.Mathf.RoundToInt(pos.x) + "_" + UnityEngine.Mathf.RoundToInt(pos.z);
            }
            catch { return "unknown_" + hole.GetInstanceID(); }
        }

        public static float GetCurrentGameHours()
        {
            try
            {
                var tod = GameManager.GetTimeOfDayComponent();
                if (tod == null) return 0f;
                return tod.GetDayNumber() * 24f + tod.GetHour();
            }
            catch { return 0f; }
        }

        private static int RollCapacityFish()
        {
            float weatherFactor = 1.0f;
            try
            {
                var weather = GameManager.GetWeatherComponent();
                if (weather != null)
                {
                    if (weather.IsClear()) weatherFactor = 1.0f;
                    else if (weather.IsBlizzard()) weatherFactor = 0.25f;
                    else if (weather.IsHeavySnow()) weatherFactor = 0.4f;
                    else if (weather.IsLightSnow()) weatherFactor = 0.7f;
                    else if (weather.IsDenseFog() || weather.IsFoggy()) weatherFactor = 0.85f;
                }
                var aurora = GameManager.GetAuroraManager();
                if (aurora != null && aurora.AuroraIsActive()) weatherFactor = 1.5f;
            }
            catch { }

            int baseRoll = UnityEngine.Random.Range(1, 79);
            float amount = FishPlusSettings.FishAmountMultiplier;
            int result = UnityEngine.Mathf.RoundToInt(baseRoll * weatherFactor * amount);
            int maxCapacity = UnityEngine.Mathf.RoundToInt(78f * amount);
            return UnityEngine.Mathf.Clamp(result, 1, maxCapacity);
        }
    }

    // 6. Логирование истощения при попытке начать рыбалку
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.StartFishing))]
    internal static class LogStartFishing
    {
        private static void Postfix(IceFishingHole __instance)
        {
            HoleTracker.TryLogDepletion(__instance);
        }
    }

    // 7. Основные механики: удочка + синергия + погода + истощение + жерлица
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.RollNextCatch))]
    internal static class FishingTweaks
    {
        private const float NEVER_CATCH_MINUTES = 1000000f;
        private const float LURE_TIME_MULTIPLIER = 0.85f;
        private const float SYNERGY_TIME_MULTIPLIER = 0.75f;
        private const float SYNERGY_WEIGHT_MULTIPLIER = 1.25f;
        private const float SYNERGY_MIN_WEIGHT_MULTIPLIER = 1.15f;
        private const float MIN_TIME_MINUTES = 1.0f;
        private const float DEPLETED_MIN_MINUTES = 360f;
        private const float DEPLETED_MAX_MINUTES = 660f;
        private const float DEPLETED_WEIGHT_MULTIPLIER = 0.5f;
        private const float HERRING_TIME_MULT = 1.8f;

        private static Weather _weather;
        private static Wind _wind;
        private static AuroraManager _aurora;
        private static TimeOfDay _timeOfDay;

        private static void Postfix(IceFishingHole __instance)
        {
            CatchParameters c = __instance.m_NextCatch;
            if (c == null) return;

            bool hasBait = __instance.m_SelectedBait != null;
            bool hasLure = __instance.m_SelectedLure != null;
            bool hasTipup = __instance.m_ActiveTipup != null;

            // Нет снастей вообще — никогда
            if (!hasBait && !hasLure)
            {
                c.m_MinutesToNextCatch = NEVER_CATCH_MINUTES;
                FishingPlusLogger.Msg("[FishingPlus] Нет снастей — поклёвка отменена.");
                return;
            }

            // ============================================================
            // ЖЕРЛИЦА
            // ============================================================
            if (hasTipup)
            {
                string tipupLure = __instance.m_SelectedLure != null
                    ? FishPlusRegistry.Normalize(__instance.m_SelectedLure.name)
                    : null;

                // На жерлицу ставятся только донная оснастка и кальмар
                if (hasLure && !FishBaitRules.IsTipupLure(tipupLure))
                {
                    c.m_MinutesToNextCatch = NEVER_CATCH_MINUTES;
                    FishingPlusLogger.Msg("[FishingPlus] Жерлица + " + tipupLure
                        + " — эта приманка на жерлицу не ставится.");
                    return;
                }

                float minMinutes = TipUpConfig.MIN_MINUTES;
                float maxMinutes = TipUpConfig.MAX_MINUTES;

                // Кальмар на жерлице: палтус и чавыча берут очень долго
                if (tipupLure == FishBaitRules.LureSquid)
                {
                    minMinutes = TipUpConfig.SQUID_MIN_MINUTES;
                    maxMinutes = TipUpConfig.SQUID_MAX_MINUTES;
                }

                float fixedTime = UnityEngine.Random.Range(minMinutes, maxMinutes);
                string tipupReason;                                   // ← переименовали
                float tipupWeather = GetTipUpWeatherMultiplier(out tipupReason);
                c.m_MinutesToNextCatch = fixedTime * tipupWeather;

                if (tipupLure == FishBaitRules.LureSquid)
                {
                    // Для кальмара держим заявленные 12–48 часов, сельдь время не растягивает
                }
                else if (IsHerringBait(__instance.m_SelectedBait))
                {
                    c.m_MinutesToNextCatch *= HERRING_TIME_MULT;
                    FishingPlusLogger.Msg("[FishingPlus] Жерлица на сельдь: время ×"
                        + HERRING_TIME_MULT.ToString("F1") + " → "
                        + (c.m_MinutesToNextCatch / 60f).ToString("F2") + " ч");
                }

                c.m_MinutesToNextCatch *= FishPlusSettings.BiteTimeMultiplier;

                FishingPlusLogger.Msg("[FishingPlus] ЖЕРЛИЦА"
                    + (tipupLure != null ? " (" + tipupLure + ")" : "")
                    + ": поклёвка через "
                    + (c.m_MinutesToNextCatch / 60f).ToString("F2") + " ч"
                    + (tipupReason.Length > 0 ? " (событие: " + tipupReason + ")" : ""));
                return;
            }

            // ============================================================
            // УДОЧКА — существующая логика
            // ============================================================
            var holeState = HoleTracker.GetOrCreate(__instance);
            if (holeState.IsResting)
            {
                float rareTime = UnityEngine.Random.Range(DEPLETED_MIN_MINUTES, DEPLETED_MAX_MINUTES);
                c.m_MinutesToNextCatch = rareTime;

                c.m_FishWeightRoll *= DEPLETED_WEIGHT_MULTIPLIER;
                c.m_FishWeightScale *= DEPLETED_WEIGHT_MULTIPLIER;
                c.m_FishMinWeightModifier *= DEPLETED_WEIGHT_MULTIPLIER;

                FishingPlusLogger.Msg("[FishingPlus] ИСТОЩЁННАЯ ЛУНКА ("
                    + holeState.CaughtFish + "/" + holeState.CapacityFish
                    + " рыб). Поклёвка через " + (rareTime / 60f).ToString("F1") + " ч.");
                return;
            }

            float originalTime = c.m_MinutesToNextCatch;

            if (hasLure)
            {
                if (__instance.m_CatchMaxTimeModifier > 1.0f)
                    c.m_MinutesToNextCatch /= __instance.m_CatchMaxTimeModifier;
                c.m_MinutesToNextCatch *= LURE_TIME_MULTIPLIER;
            }

            if (hasBait && hasLure)
            {
                c.m_FishWeightRoll *= SYNERGY_WEIGHT_MULTIPLIER;
                c.m_FishWeightScale *= SYNERGY_WEIGHT_MULTIPLIER;
                c.m_FishMinWeightModifier *= SYNERGY_MIN_WEIGHT_MULTIPLIER;
                c.m_MinutesToNextCatch *= SYNERGY_TIME_MULTIPLIER;
            }

            string reason;                                             // ← оставили как было
            float weatherMultiplier = GetWeatherMultiplier(out reason);
            c.m_MinutesToNextCatch *= weatherMultiplier;

            if (IsHerringBait(__instance.m_SelectedBait))
            {
                c.m_MinutesToNextCatch *= HERRING_TIME_MULT;
                reason += "+herring";
            }

            c.m_MinutesToNextCatch *= FishPlusSettings.BiteTimeMultiplier;

            if (c.m_MinutesToNextCatch < MIN_TIME_MINUTES)
                c.m_MinutesToNextCatch = MIN_TIME_MINUTES;

            string tag = hasBait && hasLure ? "БАТ+ЛЮР" : (hasLure ? "ТОЛЬКО LURE" : "ТОЛЬКО BAIT");
            FishingPlusLogger.Msg("[FishingPlus] " + tag + ": время " + originalTime.ToString("F1")
                + " → " + c.m_MinutesToNextCatch.ToString("F1") + " мин");
            FishingPlusLogger.Msg("[FishingPlus] Факторы: " + reason + " → ×" + weatherMultiplier.ToString("F2"));
        }

        /// <summary>
        /// Жерлица игнорирует обычную погоду, но аврора / мерцающий туман влияют.
        /// </summary>
        private static bool IsHerringBait(GearItem bait)
        {
            if (bait == null) return false;
            return FishPlusRegistry.Normalize(bait.name) == "GEAR_RawHerring";
        }

        private static float GetTipUpWeatherMultiplier(out string reason)
        {
            if (_weather == null) _weather = GameManager.GetWeatherComponent();
            if (_aurora == null) _aurora = GameManager.GetAuroraManager();

            float multiplier = 1.0f;
            string r = "";

            bool auroraActive = false;
            bool electroFog = false;
            try { auroraActive = _aurora != null && _aurora.AuroraIsActive(); } catch { }
            try { electroFog = _weather != null && _weather.IsElectrostaticFog(); } catch { }

            if (auroraActive)
            {
                multiplier *= FishPlusSettings.AuroraEnabled ? TipUpConfig.AURORA_MULT : 1.0f;
                r = FishPlusSettings.AuroraEnabled ? "aurora" : "aurora-off";
            }
            else if (electroFog) { multiplier *= TipUpConfig.ELECTRO_FOG_MULT; r = "electro-fog"; }

            reason = r;
            return multiplier;
        }

        private static float GetWeatherMultiplier(out string reason)
        {
            if (_weather == null) _weather = GameManager.GetWeatherComponent();
            if (_wind == null) _wind = GameManager.GetWindComponent();
            if (_aurora == null) _aurora = GameManager.GetAuroraManager();
            if (_timeOfDay == null) _timeOfDay = GameManager.GetTimeOfDayComponent();

            if (_weather == null) { reason = "no-data"; return 1.0f; }

            float multiplier = 1.0f;
            string r = "";

            bool auroraActive = false;
            bool electroFog = false;
            try { auroraActive = _aurora != null && _aurora.AuroraIsActive(); } catch { }
            try { electroFog = _weather.IsElectrostaticFog(); } catch { }

            if (auroraActive)
            {
                multiplier *= FishPlusSettings.AuroraEnabled ? 0.40f : 1.0f;
                r = FishPlusSettings.AuroraEnabled ? "aurora" : "aurora-off";
            }
            else if (electroFog) { multiplier *= 0.45f; r = "electro-fog"; }
            else
            {
                if (_weather.IsBlizzard()) { multiplier *= 3.50f; r = "blizzard"; }
                else if (_weather.IsHeavySnow()) { multiplier *= 2.50f; r = "heavy-snow"; }
                else if (_weather.IsLightSnow()) { multiplier *= 1.00f; r = "light-snow"; }
                else if (_weather.IsDenseFog()) { multiplier *= 1.30f; r = "dense-fog"; }
                else if (_weather.IsFoggy()) { multiplier *= 1.20f; r = "fog"; }
                else if (_weather.IsClear()) { multiplier *= 1.05f; r = "clear"; }
            }

            if (_wind != null)
            {
                try
                {
                    float windIntensity = _wind.GetNormalizedIntensity();
                    if (windIntensity > 0.7f) { multiplier *= 1.80f; r += "+strong-wind"; }
                    else if (windIntensity > 0.4f) { multiplier *= 1.25f; r += "+wind"; }
                    else if (windIntensity < 0.1f) { multiplier *= 0.90f; r += "+calm"; }

                    float angle = _wind.GetWindAngle();
                    if (angle > 135f && angle < 225f) { multiplier *= 0.90f; r += "+south"; }
                    else if ((angle > 315f || angle < 45f) || (angle > 45f && angle < 135f))
                    { multiplier *= 1.10f; r += "+north-east"; }
                }
                catch { }
            }

            try
            {
                float temp = _weather.GetCurrentTemperature();
                if (temp < -20f) { multiplier *= 1.60f; r += "+frost"; }
                else if (temp < -10f) { multiplier *= 1.20f; r += "+cold"; }
                else if (temp > -5f) { multiplier *= 0.90f; r += "+thaw"; }
            }
            catch { }

            if (_timeOfDay != null)
            {
                try
                {
                    if (_timeOfDay.IsDawn()) { multiplier *= 0.85f; r += "+dawn"; }
                    else if (_timeOfDay.IsMorning()) { multiplier *= 0.80f; r += "+morning"; }
                    else if (_timeOfDay.IsDusk()) { multiplier *= 0.85f; r += "+dusk"; }
                    else if (_timeOfDay.IsNight()) { multiplier *= 1.30f; r += "+night"; }
                    else if (_timeOfDay.IsAfternoon()) { multiplier *= 1.00f; r += "+afternoon"; }
                    else if (_timeOfDay.IsDay()) { multiplier *= 0.95f; r += "+day"; }
                }
                catch { }
            }

            reason = r.Length > 0 ? r : "unknown";
            return multiplier;
        }
    }

    // 8. Трекинг улова + правки веса + ФИКС КАЛОРИЙ И ВИТАМИНОВ
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.InstantiateFish))]
    internal static class TrackCaughtFish
    {
        private const float GOLDEYE_MAX_KG = 0.35f;
        private const float GOLDEYE_MIN_KG = 0.10f;
        private const float COHO_FRESHWATER_WEIGHT_MULT = 0.35f;

        private static readonly ItemWeight OneKg = ItemWeight.FromKilograms(1f);

        private static void Postfix(IceFishingHole __instance, GearItem __result)
        {
            if (__result == null) return;
            try
            {
                FishingPlusLogger.Msg("[FishingPlus] Поймана рыба: " + __result.name);
                float gameWeightKg = ToKg(__result.WeightKG); // вес от игры, база для плотности калорий

                // Наш собственный разброс веса (у игры шаг в 5 г)
                string caughtName = FishPlusRegistry.Normalize(__result.name);
                if (FishWeights.TryRoll(caughtName, out float rolledKg))
                {
                    __result.WeightKG = ItemWeight.FromKilograms(rolledKg);
                    FishingPlusLogger.Msg("[FishingPlus] Вес " + caughtName + ": "
                        + gameWeightKg.ToString("F3") + " → " + rolledKg.ToString("F3") + " кг");
                }

                float oldWeightKg = gameWeightKg; // Вес до бонусов мода

                // #1: Goldeye — мелкая
                if (__result.name == "GEAR_RawGoldeye")
                {
                    float before = ToKg(__result.WeightKG);
                    if (before > GOLDEYE_MAX_KG || before <= 0f)
                    {
                        float capped = UnityEngine.Random.Range(GOLDEYE_MIN_KG, GOLDEYE_MAX_KG);
                        __result.WeightKG = ItemWeight.FromKilograms(capped);
                        FishingPlusLogger.Msg("[FishingPlus] Goldeye: " + before.ToString("F2")
                            + " → " + capped.ToString("F2") + " кг");
                    }
                }

                // #3: Coho в пресной воде — дебафф к весу
                if (__result.name == "GEAR_RawCohoSalmon")
                {
                    bool fresh = false;
                    try { fresh = LootTableHelper.IsFreshwater(__instance.m_LootTable); } catch { }
                    if (fresh)
                    {
                        float before = ToKg(__result.WeightKG);
                        float after = before * COHO_FRESHWATER_WEIGHT_MULT;
                        __result.WeightKG = ItemWeight.FromKilograms(after);
                        FishingPlusLogger.Msg("[FishingPlus] Coho (freshwater): "
                            + before.ToString("F2") + " → " + after.ToString("F2") + " кг");
                    }
                }

                // Жерлица: +100% к размеру
                if (__instance.m_ActiveTipup != null)
                {
                    float before = ToKg(__result.WeightKG);
                    float after = before * TipUpConfig.SIZE_MULT;
                    __result.WeightKG = ItemWeight.FromKilograms(after);
                    FishingPlusLogger.Msg("[FishingPlus] Tip-up size: "
                        + before.ToString("F2") + " → " + after.ToString("F2") + " кг");
                }

                // Донная оснастка на жерлице: щука и озёрная форель ещё крупнее
                if (__instance.m_ActiveTipup != null
                    && __instance.m_SelectedLure != null
                    && FishPlusRegistry.Normalize(__instance.m_SelectedLure.name) == FishBaitRules.LureBottom
                    && (__result.name == "GEAR_RawPike" || __result.name == "GEAR_RawLakeTrout"))
                {
                    float before = ToKg(__result.WeightKG);
                    float after = before * TipUpConfig.BOTTOM_TIPUP_SIZE_MULT;
                    __result.WeightKG = ItemWeight.FromKilograms(after);
                    FishingPlusLogger.Msg("[FishingPlus] Bottom tip-up size (" + __result.name + "): "
                        + before.ToString("F2") + " → " + after.ToString("F2") + " кг");
                }

                // Наживка-рыба (златоглазка, гольян, сардина): +50% к размеру
                if (__instance.m_SelectedBait != null
                    && IsSizeBait(FishPlusRegistry.Normalize(__instance.m_SelectedBait.name)))
                {
                    float before = ToKg(__result.WeightKG);
                    float after = before * TipUpConfig.GOLDEYE_SIZE_MULT;
                    __result.WeightKG = ItemWeight.FromKilograms(after);
                    FishingPlusLogger.Msg("[FishingPlus] Рыба-наживка ("
                        + __instance.m_SelectedBait.name + ") size: "
                        + before.ToString("F2") + " → " + after.ToString("F2") + " кг");
                }

                // --- ФИНАЛЬНЫЙ ПЕРЕСЧЁТ КАЛОРИЙ И ВИТАМИНОВ (обход лимита игры) ---
                float newWeightKg = ToKg(__result.WeightKG);

                if (__result.m_FoodItem != null && oldWeightKg > 0.001f && newWeightKg > 0.001f)
                {
                    // 1. КАЛОРИИ (базовая плотность)
                    float baseCalorieDensity = __result.m_FoodItem.m_CaloriesRemaining / oldWeightKg;
                    float finalCalories = baseCalorieDensity * newWeightKg;

                    __result.m_FoodItem.m_CaloriesRemaining = finalCalories;
                    __result.m_FoodItem.m_CaloriesTotal = finalCalories;

                    // 2. ВИТАМИНЫ (плотность каждого витамина)
                    // Используем прямую итерацию по Il2CppList, чтобы избежать проблем с конвертацией типов
                    if (__result.m_FoodItem.m_Nutrients != null && __result.m_FoodItem.m_Nutrients.Count > 0)
                    {
                        // Создаем временный чистый C# список для хранения обновленных данных
                        List<FoodItem.Nutrient> updatedNutrients = new List<FoodItem.Nutrient>();

                        // Проходимся по Il2Cpp коллекции
                        foreach (FoodItem.Nutrient nutrient in __result.m_FoodItem.m_Nutrients)
                        {
                            if (nutrient != null && nutrient.m_Amount > 0)
                            {
                                float vitaminPerKg = (float)nutrient.m_Amount / oldWeightKg;
                                float newAmount = vitaminPerKg * newWeightKg;

                                // Меняем значение прямо в существующем объекте
                                nutrient.m_Amount = Mathf.RoundToInt(newAmount);

                                // Добавляем ссылку на тот же объект в наш временный список
                                updatedNutrients.Add(nutrient);
                            }
                        }

                        // Полностью очищаем Il2Cpp список
                        __result.m_FoodItem.m_Nutrients.Clear();

                        // Заполняем его заново обновленными данными
                        foreach (var n in updatedNutrients)
                        {
                            __result.m_FoodItem.m_Nutrients.Add(n);
                        }
                    }

                    FishingPlusLogger.Msg($"[FishingPlus] ФИКС КАЛОРИЙ И ВИТАМИНОВ: {oldWeightKg:F2} кг -> {newWeightKg:F2} кг. " +
                                          $"Итог: {__result.m_FoodItem.m_CaloriesRemaining:F0} ккал");
                }

                HoleTracker.AddCatch(__instance);
                FishCooking.Apply(__result);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] TrackCaughtFish: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static bool IsSizeBait(string name)
        {
            return name == "GEAR_RawGoldeye"
                || name == "GEAR_RawLakeChub"
                || name == "GEAR_RawSardine";
        }

        private static float ToKg(ItemWeight w)
        {
            return w / OneKg;
        }
    }

    // 9. Реестр «еды-наживки»
    internal static class BaitFoodRegistry
    {
        private static readonly HashSet<string> _baitFoods = new()
        {
            "GEAR_RawMeatDeer", "GEAR_RawMeatRabbit", "GEAR_RawMeatWolf",
            "GEAR_RawMeatBear", "GEAR_RawMeatCougar", "GEAR_RawMeatPtarmigan",
            "GEAR_RawMeatMoose",
            "GEAR_CannedSardines", "GEAR_DogFood", "GEAR_CannedHam",
            "GEAR_CannedCorn", "GEAR_AnimalFat", "GEAR_CuredMeat", "GEAR_CuredFish",
            "GEAR_RawGoldeye", "GEAR_RawLakeChub", "GEAR_RawSardine", "GEAR_RawHerring",
        };

        public static bool IsBaitFood(string name) => _baitFoods.Contains(name);

        public static void EnsureBaitComponent(GearItem gi)
        {
            try
            {
                if (gi.m_BaitItem != null) return;
                var bait = gi.gameObject.AddComponent<BaitItem>();
                if (bait != null)
                {
                    bait.m_MinFishWeightModifier = 1.0f;
                    gi.m_BaitItem = bait;
                    FishingPlusLogger.Msg("[FishingPlus] Добавлен BaitItem к " + gi.name);
                }
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] EnsureBaitComponent(" + gi.name + "): "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    // 9.5. Реестр наших приманок
    internal static class LureRegistry
    {
        private static float _catchModifier = 1f;
        private static float _rareFishModifier = 1f;
        private static bool _copiedVanilla;

        private static void CopyVanillaModifiers()
        {
            if (_copiedVanilla) return;
            _copiedVanilla = true;

            try
            {
                GearItem[] all = Resources.FindObjectsOfTypeAll<GearItem>();
                if (all == null) return;

                for (int i = 0; i < all.Length; i++)
                {
                    GearItem gi = all[i];
                    if (gi == null) continue;
                    if (gi.name != "GEAR_FishingLureA") continue;

                    LureItem vanilla = gi.GetComponent<LureItem>();
                    if (vanilla == null) continue;

                    _catchModifier = vanilla.m_CatchModifier;
                    _rareFishModifier = vanilla.m_RareFishModifier;
                    FishingPlusLogger.Msg("[FishingPlus] LureItem скопирован с ванильной: CatchModifier="
                        + _catchModifier + ", RareFishModifier=" + _rareFishModifier);
                    break;
                }
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] CopyVanillaModifiers: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }

        public static void EnsureLureComponent(GearItem gi)
        {
            try
            {
                if (gi == null) return;
                if (gi.m_LureItem != null) return;

                LureItem existing = gi.GetComponent<LureItem>();
                if (existing != null)
                {
                    gi.m_LureItem = existing;
                    return;
                }

                CopyVanillaModifiers();

                LureItem lure = gi.gameObject.AddComponent<LureItem>();
                if (lure == null) return;

                lure.m_CatchModifier = _catchModifier;
                lure.m_RareFishModifier = _rareFishModifier;
                gi.m_LureItem = lure;

                FishingPlusLogger.Msg("[FishingPlus] Добавлен LureItem к " + gi.name);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] EnsureLureComponent("
                    + (gi != null ? gi.name : "?") + "): " + e.GetType().Name + ": " + e.Message);
            }
        }

        public static void EnsureAllInInventory()
        {
            try
            {
                GearItem[] all = Resources.FindObjectsOfTypeAll<GearItem>();
                if (all == null) return;

                int count = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    GearItem gi = all[i];
                    if (gi == null) continue;
                    if (!gi.m_InPlayerInventory) continue;
                    if (!FishBaitRules.IsCustomLure(gi.name)) continue;
                    if (gi.m_LureItem != null) continue;

                    EnsureLureComponent(gi);
                    count++;
                }

                if (count > 0)
                    FishingPlusLogger.Msg("[FishingPlus] Подготовлено приманок: " + count);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] EnsureAllInInventory: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    // 9.6. Навешиваем LureItem на наши приманки при открытии панели
    [HarmonyPatch(typeof(Panel_IceFishing), "RefreshRows")]
    internal static class AddLureItemToPanel
    {
        private static void Prefix()
        {
            LureRegistry.EnsureAllInInventory();
        }
    }

    // 9.7. Открытая (выпотрошенная) модель рыбы
    internal static class OpenedFishModel
    {
        private static readonly HashSet<string> Fish = new()
        {
            "GEAR_RawPike", "GEAR_RawLakeTrout", "GEAR_RawGrayling", "GEAR_RawDollyVarden",
            "GEAR_RawCusk", "GEAR_RawChinook", "GEAR_RawHalibut", "GEAR_RawHerring",
        };

        private static readonly HashSet<string> _reported = new();

        public static bool IsOurs(string name)
        {
            return !string.IsNullOrEmpty(name) && Fish.Contains(name);
        }

        public static void Apply(GearItem gi)
        {
            try
            {
                if (gi == null) return;

                string name = FishPlusRegistry.Normalize(gi.name);
                if (!IsOurs(name)) return;

                Transform opened = gi.transform.Find("Opened");
                if (opened == null) return;

                Transform unopened = null;
                for (int i = 0; i < gi.transform.childCount; i++)
                {
                    Transform child = gi.transform.GetChild(i);
                    if (child == opened) continue;
                    unopened = child;
                    break;
                }
                if (unopened == null) return;

                MeshSwapItem swap = gi.GetComponent<MeshSwapItem>();
                if (swap == null) swap = gi.gameObject.AddComponent<MeshSwapItem>();
                if (swap == null) return;

                swap.m_GearItem = gi;
                swap.m_MeshObjUnopened = unopened.gameObject;
                swap.m_MeshObjOpened = opened.gameObject;
                swap.m_HasUnopenedMesh = true;
                swap.m_HasOpenedMesh = true;
                swap.m_HasCookingMesh = false;

                bool isOpen = gi.m_FoodItem != null && gi.m_FoodItem.m_Opened;
                unopened.gameObject.SetActive(!isOpen);
                opened.gameObject.SetActive(isOpen);

                FitCollider(gi, isOpen ? opened : unopened);
                SetupPotMaterials(gi, unopened, opened);

                if (_reported.Add(name))
                    FishingPlusLogger.Msg("[FishingPlus] Открытая модель подключена: " + name);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] OpenedFishModel.Apply("
                    + (gi != null ? gi.name : "?") + "): " + e.GetType().Name + ": " + e.Message);
            }
        }

        public static void Open(GearItem gi)
        {
            if (gi == null) return;
            FoodItem fi = gi.m_FoodItem;
            if (fi == null || fi.m_Opened) return;

            fi.m_Opened = true;

            Transform opened = gi.transform.Find("Opened");
            if (opened != null) FitCollider(gi, opened);

            FishingPlusLogger.Msg("[FishingPlus] Рыба выпотрошена: " + gi.name);
        }

        // Коллайдер подгоняем под активную модель: у выпотрошенной рыбы габарит меньше
        private static void FitCollider(GearItem gi, Transform model)
        {
            if (gi == null || model == null) return;

            BoxCollider box = gi.GetComponent<BoxCollider>();
            if (box == null) return;

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;

            Transform root = gi.transform;
            bool has = false;
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                Bounds world = renderer.bounds;
                if (world.size.sqrMagnitude < 0.0000001f) continue;

                Vector3 center = world.center;
                Vector3 extents = world.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(
                        center.x + ((i & 1) == 0 ? -extents.x : extents.x),
                        center.y + ((i & 2) == 0 ? -extents.y : extents.y),
                        center.z + ((i & 4) == 0 ? -extents.z : extents.z));
                    Vector3 local = root.InverseTransformPoint(corner);
                    if (!has) { min = local; max = local; has = true; }
                    else { min = Vector3.Min(min, local); max = Vector3.Max(max, local); }
                }
            }

            if (!has) return;

            box.center = (min + max) * 0.5f;
            box.size = max - min;
        }

        private static Texture2D _openedIcon;
        private static bool _openedIconFailed;

        private static Texture2D OpenedIcon()
        {
            if (_openedIcon != null || _openedIconFailed) return _openedIcon;
            try
            {
                using Stream stream = typeof(OpenedFishModel).Assembly
                    .GetManifestResourceStream("FishingPlus.ico_GearItem__RawOpened.png");
                if (stream == null)
                {
                    _openedIconFailed = true;
                    FishingPlusLogger.Warning("[FishingPlus] Иконка открытой рыбы не встроена в сборку");
                    return null;
                }

                byte[] bytes = new byte[stream.Length];
                int read = 0;
                while (read < bytes.Length)
                {
                    int chunk = stream.Read(bytes, read, bytes.Length - read);
                    if (chunk <= 0) break;
                    read += chunk;
                }

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, bytes))
                {
                    _openedIconFailed = true;
                    FishingPlusLogger.Warning("[FishingPlus] Не удалось прочитать иконку открытой рыбы");
                    return null;
                }

                texture.name = "ico_GearItem__RawOpened";
                _openedIcon = texture;
                FishingPlusLogger.Msg("[FishingPlus] Иконка открытой рыбы загружена: "
                    + texture.width + "x" + texture.height);
            }
            catch (Exception e)
            {
                _openedIconFailed = true;
                FishingPlusLogger.Warning("[FishingPlus] OpenedIcon: " + e.GetType().Name + ": " + e.Message);
            }
            return _openedIcon;
        }

        // Котёл, сковорода и банка берут материалы из Cookable, иначе показывают белую болванку
        private static void SetupPotMaterials(GearItem gi, Transform unopened, Transform opened)
        {
            try
            {
                Cookable cookable = gi.GetComponent<Cookable>();
                if (cookable == null) return;

                Il2CppReferenceArray<Material> current = cookable.m_CookingPotRawMaterialsList;
                if (current != null && current.Length > 0) return;

                Material raw = FirstMaterial(opened) ?? FirstMaterial(unopened);
                if (raw == null) return;

                Material cooked = null;
                if (cookable.m_CookedPrefab != null)
                    cooked = FirstMaterial(cookable.m_CookedPrefab.transform);
                if (cooked == null) cooked = raw;

                cookable.m_CookingPotRawMaterialsList =
                    new Il2CppReferenceArray<Material>(new Material[] { raw });
                cookable.m_CookingPotMaterialsList =
                    new Il2CppReferenceArray<Material>(new Material[] { cooked });
                cookable.m_RuinedMaterials =
                    new Il2CppReferenceArray<Material>(new Material[] { cooked });

                if (_reported.Add("pot:" + gi.name))
                    FishingPlusLogger.Msg("[FishingPlus] Материалы котла/сковороды заданы: " + gi.name
                        + " (сырой: " + raw.name + ", готовый: " + cooked.name + ")");
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] SetupPotMaterials(" + gi.name + "): "
                    + e.GetType().Name + ": " + e.Message);
            }
        }

        private static Material FirstMaterial(Transform model)
        {
            if (model == null) return null;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers == null) return null;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                try
                {
                    Material[] materials = renderer.sharedMaterials;
                    if (materials == null) continue;
                    foreach (Material material in materials)
                        if (material != null) return material;
                }
                catch { }
            }
            return null;
        }

        public static Texture2D Icon()
        {
            return OpenedIcon();
        }

        // Иконка для открытой рыбы, иначе null
        public static Texture2D OpenedIconFor(GearItem gi)
        {
            if (gi == null) return null;
            if (!IsOurs(FishPlusRegistry.Normalize(gi.name))) return null;

            FoodItem food = gi.m_FoodItem;
            if (food == null || !food.m_Opened) return null;

            return OpenedIcon();
        }
    }

    // Ячейка сетки инвентаря - основной путь отрисовки иконки
    [HarmonyPatch(typeof(InventoryGridItem), "Refresh")]
    internal static class OpenedFishCellIcon
    {
        private static void Postfix(InventoryGridItem __instance, GearItem __0)
        {
            try
            {
                if (__instance == null) return;
                Texture2D icon = OpenedFishModel.OpenedIconFor(__0);
                if (icon == null) return;
                if (__instance.m_GearSprite != null) __instance.m_GearSprite.mainTexture = icon;
                if (__instance.m_PhotoSprite != null) __instance.m_PhotoSprite.mainTexture = icon;
            }
            catch { }
        }
    }

    // Крупная картинка предмета в панели инвентаря
    [HarmonyPatch(typeof(GearItemCoverflow), "SetGearItem",
        new Type[] { typeof(GearItem), typeof(string), typeof(bool) })]
    internal static class OpenedFishCoverflow
    {
        private static void Postfix(GearItemCoverflow __instance, object[] __args)
        {
            try
            {
                if (__instance == null || __args == null || __args.Length == 0) return;
                GearItem gi = __args[0] as GearItem;
                if (gi == null) return;

                Texture2D icon = OpenedFishModel.OpenedIconFor(gi);
                if (icon == null) return;

                if (__instance.m_Texture != null)
                    __instance.m_Texture.mainTexture = icon;
                if (__instance.m_PhotoTexture != null)
                    __instance.m_PhotoTexture.mainTexture = icon;
            }
            catch { }
        }
    }

    // 9.8. Готовка в котле открывает нашу рыбу
    [HarmonyPatch(typeof(CookingPotItem), nameof(CookingPotItem.StartCooking))]
    internal static class PotOpensFish
    {
        private static void Postfix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length == 0) return;
                GearItem gi = __args[0] as GearItem;
                if (gi == null) return;
                if (!OpenedFishModel.IsOurs(FishPlusRegistry.Normalize(gi.name))) return;

                OpenedFishModel.Open(gi);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] PotOpensFish: " + e.Message);
            }
        }
    }

    // 10. Навешиваем BaitItem на еду при открытии панели
    [HarmonyPatch(typeof(Panel_IceFishing), "RefreshRows")]
    internal static class AddFoodBaitToPanel
    {
        private static void Prefix()
        {
            try
            {
                var all = Resources.FindObjectsOfTypeAll<GearItem>();
                int count = 0;
                foreach (var gi in all)
                {
                    if (gi == null) continue;
                    if (!gi.m_InPlayerInventory) continue;
                    if (!BaitFoodRegistry.IsBaitFood(gi.name)) continue;
                    if (gi.m_BaitItem != null) continue;
                    BaitFoodRegistry.EnsureBaitComponent(gi);
                    count++;
                }
                if (count > 0)
                    FishingPlusLogger.Msg("[FishingPlus] Подготовлено еды-наживки: " + count);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] AddFoodBaitToPanel: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    // 11. Расход еды-наживки через калории
    [HarmonyPatch(typeof(IceFishingHole), "ConsumeBait")]
    internal static class ConsumeBaitPatch
    {
        private const float KG_PER_BITE = 0.01f;

        private static bool Prefix(IceFishingHole __instance)
        {
            try
            {
                var gi = __instance.m_SelectedBait;
                if (gi == null) return true;
                if (!BaitFoodRegistry.IsBaitFood(gi.name)) return true;

                var fi = gi.m_FoodItem;
                if (fi == null) return true;

                var fw = gi.m_FoodWeight;
                float calPerKg = (fw != null && fw.m_CaloriesPerKG > 0.01f) ? fw.m_CaloriesPerKG : 1000f;
                float calToRemove = KG_PER_BITE * calPerKg;
                float calBefore = fi.m_CaloriesRemaining;

                if (calBefore <= calToRemove)
                {
                    DestroyFoodBait(__instance, gi, fi);
                    return false;
                }

                fi.m_CaloriesRemaining = calBefore - calToRemove;

                try
                {
                    var newWeight = gi.GetSingleItemWeightKG(false);
                    gi.WeightKG = newWeight;
                }
                catch (Exception e)
                {
                    FishingPlusLogger.Warning("[FishingPlus] WeightKG у " + gi.name
                        + ": " + e.GetType().Name + ": " + e.Message);
                }

                int remainingPortions = (int)(fi.m_CaloriesRemaining / calToRemove);
                FishingPlusLogger.Msg("[FishingPlus] Еда-наживка " + gi.name
                    + ": калории " + calBefore.ToString("F0") + " → "
                    + fi.m_CaloriesRemaining.ToString("F0") + ", осталось ~"
                    + remainingPortions + " порций");

                return false;
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] ConsumeBaitPatch: "
                    + e.GetType().Name + ": " + e.Message);
                return true;
            }
        }

        private static void DestroyFoodBait(IceFishingHole hole, GearItem gi, FoodItem fi)
        {
            FishingPlusLogger.Msg("[FishingPlus] Еда-наживка " + gi.name + " израсходована — уничтожаем.");
            try { fi.m_CaloriesRemaining = 0f; } catch { }
            try { hole.m_SelectedBait = null; } catch { }
            try { hole.m_SerializedBait = null; } catch { }
            try { UnityEngine.Object.Destroy(gi.gameObject); }
            catch (Exception e) { FishingPlusLogger.Warning("[FishingPlus] Destroy: " + e.Message); }
        }
    }

    // 12. Контекст текущей рыбалки
    internal static class FishingContext
    {
        public static string CurrentBait;
        public static string CurrentLure;
        public static bool CurrentIsTipup;

        public static void Clear()
        {
            CurrentBait = null;
            CurrentLure = null;
            CurrentIsTipup = false;
        }
    }

    // 12.5. Помощник для модификации лут-таблиц
    internal static class LootTableHelper
    {
        private static readonly HashSet<string> FreshwaterFish = new()
        {
            "GEAR_RawGoldeye", "GEAR_RawSmallMouthBass", "GEAR_RawLakeWhiteFish"
        };

        private const string TROUT_GUID = "1c1edd6fd975dca429ba8a801d0d4e3d";
        private const string COHO_GUID = "2ee21c6e70690ab45b48324eee72b21f";

        private static AssetReferenceGearItem _troutRef;
        private static AssetReferenceGearItem _cohoRef;
        private static string _troutGuid;
        private static string _cohoGuid;
        private static bool _warnedMissingRefs;

        public static bool IsFreshwater(FishLootTableData table)
        {
            if (table?.m_BaseEntries == null) return false;
            try
            {
                for (int i = 0; i < table.m_BaseEntries.Count; i++)
                {
                    var name = ResolveName(table.m_BaseEntries[i]);
                    if (name != null && FreshwaterFish.Contains(name)) return true;
                }
            }
            catch { }
            return false;
        }

        public static string ResolveName(RandomTableDataEntry<AssetReferenceGearItem> entry)
        {
            if (entry == null) return null;
            return ResolveName(entry.m_Item);
        }

        public static string ResolveName(AssetReferenceGearItem ar)
        {
            if (ar == null) return null;
            try { var a = ar.Asset; if (a != null) return a.name; } catch { }
            try { var gi = ar.GetOrLoadTypedAsset(); if (gi != null) return gi.name; } catch { }
            try { var go = ar.GetOrLoadAsset(); if (go != null) return go.name; } catch { }
            return null;
        }

        private static void EnsureRefs()
        {
            if (_troutRef != null && _cohoRef != null) return;

            try
            {
                var allTables = Resources.FindObjectsOfTypeAll<FishLootTableData>();
                int tableCount = allTables?.Length ?? 0;
                for (int ti = 0; ti < tableCount; ti++)
                {
                    var t = allTables[ti];
                    if (t == null || t.m_BaseEntries == null) continue;
                    for (int i = 0; i < t.m_BaseEntries.Count; i++)
                    {
                        var entry = t.m_BaseEntries[i];
                        if (entry == null || entry.m_Item == null) continue;
                        var name = ResolveName(entry);
                        if (name == null) continue;
                        if (name == "GEAR_RawRainbowTrout" && _troutRef == null)
                        {
                            _troutRef = entry.m_Item;
                            try { _troutGuid = _troutRef.AssetGUID; } catch { }
                        }
                        else if (name == "GEAR_RawCohoSalmon" && _cohoRef == null)
                        {
                            _cohoRef = entry.m_Item;
                            try { _cohoGuid = _cohoRef.AssetGUID; } catch { }
                        }
                    }
                    if (_troutRef != null && _cohoRef != null) break;
                }
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] EnsureRefs (scan): " + e.Message);
            }

            if (_troutRef == null)
            {
                try
                {
                    _troutRef = new AssetReferenceGearItem(TROUT_GUID);
                    _troutGuid = TROUT_GUID;
                }
                catch (Exception e)
                {
                    FishingPlusLogger.Warning("[FishingPlus] Trout GUID ctor: " + e.Message);
                }
            }

            if (_cohoRef == null)
            {
                try
                {
                    _cohoRef = new AssetReferenceGearItem(COHO_GUID);
                    _cohoGuid = COHO_GUID;
                }
                catch (Exception e)
                {
                    FishingPlusLogger.Warning("[FishingPlus] Coho GUID ctor: " + e.Message);
                }
            }

            if (!_warnedMissingRefs && (_troutRef == null || _cohoRef == null))
            {
                _warnedMissingRefs = true;
                FishingPlusLogger.Warning("[FishingPlus] Refs still missing. Trout="
                    + (_troutRef != null) + " Coho=" + (_cohoRef != null));
            }
        }

        private static bool ContainsGuid(FishLootTableData table, string guid)
        {
            if (table?.m_BaseEntries == null || string.IsNullOrEmpty(guid)) return false;
            for (int i = 0; i < table.m_BaseEntries.Count; i++)
            {
                var ar = table.m_BaseEntries[i]?.m_Item;
                if (ar == null) continue;
                try { if (ar.AssetGUID == guid) return true; } catch { }
            }
            return false;
        }

        public static void EnsureFish(FishLootTableData table)
        {
            if (table?.m_BaseEntries == null) return;
            if (!IsFreshwater(table)) return;
            if (!FishPlusSettings.TroutCohoAllowed) return;

            EnsureRefs();
            if (_troutRef == null && _cohoRef == null) return;

            bool changed = false;
            try
            {
                if (_troutRef != null && !ContainsGuid(table, _troutGuid))
                {
                    var e = new RandomTableDataEntry<AssetReferenceGearItem>
                    {
                        m_Item = _troutRef,
                        m_Weight = 10
                    };
                    table.m_BaseEntries.Add(e);
                    changed = true;
                }

                if (_cohoRef != null && !ContainsGuid(table, _cohoGuid))
                {
                    var e = new RandomTableDataEntry<AssetReferenceGearItem>
                    {
                        m_Item = _cohoRef,
                        m_Weight = 5
                    };
                    table.m_BaseEntries.Add(e);
                    changed = true;
                }

                if (changed) table.FilterEntries();
            }
            catch (Exception ex)
            {
                FishingPlusLogger.Warning("[FishingPlus] EnsureFish: " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }

    // 12.7. Принудительно разрешаем Trout и Coho проходить фильтр в рыбных таблицах
    [HarmonyPatch(typeof(LootTableData), nameof(LootTableData.ShouldFilterOutPrefab))]
    internal static class AllowTroutCohoInFreshwaterPatch
    {
        private static void Postfix(LootTableData __instance, GameObject prefab, ref bool __result)
        {
            if (!__result) return;
            if (prefab == null) return;
            if (!(__instance is FishLootTableData)) return;
            string n = prefab.name;
            if (n == "GEAR_RawRainbowTrout" || n == "GEAR_RawCohoSalmon")
            {
                if (FishPlusSettings.TroutCohoAllowed) __result = false;
            }
            else if (FishData.IsOurs(n))
                __result = false;
        }
    }

    // 13. Запоминаем наживку/приманку перед RollNextCatch
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.RollNextCatch))]
    internal static class RollNextCatchContext
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(IceFishingHole __instance)
        {
            try
            {
                FishingContext.CurrentBait = __instance.m_SelectedBait?.name;
                FishingContext.CurrentLure = __instance.m_SelectedLure?.name;
                FishingContext.CurrentIsTipup = __instance.m_ActiveTipup != null;
            }
            catch { FishingContext.Clear(); }
        }

        [HarmonyPriority(Priority.Last)]
        private static void Postfix()
        {
            FishingContext.Clear();
        }
    }

    // 13.5. Перед поклёвкой дописываем наших рыб в лут-таблицу лунки
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.RollNextCatch))]
    internal static class EnsureFreshwaterFishPatch
    {
        [HarmonyPriority(Priority.First - 10)]
        private static void Prefix(IceFishingHole __instance)
        {
            try
            {
                FishLootTables.Ensure(__instance.m_LootTable);
                LootTableHelper.EnsureFish(__instance.m_LootTable);
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] EnsureFish: " + e.Message);
            }
        }
    }

    // 15. Применяем правила «наживка/приманка → рыба» + региональные бонусы
    [HarmonyPatch(typeof(FishLootTableData), nameof(FishLootTableData.GetEntryWeight))]
    internal static class FishEntryWeightTweaks
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(FishLootTableData __instance, RandomTableDataEntry<AssetReferenceGearItem> entry, ref int __result)
        {
            try
            {
                if (entry == null) return;
                if (__result == 0) return;

                string fishName = LootTableHelper.ResolveName(entry);
                if (fishName == null) return;

                FishWater water = FishLootTables.Classify(__instance);

                string bait = FishingContext.CurrentBait;
                string lure = FishingContext.CurrentLure;
                float m = FishBaitRules.GetMultiplier(bait, lure, fishName, water);

                string regionName = FishBaitRules.GetCurrentRegionName();
                float regionBonus = FishBaitRules.GetRegionBonus(regionName);
                if (regionBonus != 1.0f) m *= regionBonus;

                int original = __result;
                if (m <= 0f)
                {
                    __result = 0;
                    return;
                }
                if (Math.Abs(m - 1f) > 0.001f)
                {
                    int scaled = (int)(original * m);
                    if (scaled < 1) scaled = 1;
                    __result = scaled;
                }

                FishingPlusLogger.Msg("[FishingPlus] " + fishName + " ×" + m.ToString("F2")
                    + " : " + original + " → " + __result
                    + " (bait=" + (bait ?? "—") + ", lure=" + (lure ?? "—")
                    + ", region=" + (regionName ?? "—") + ")");
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] FishEntryWeightTweaks.Postfix: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    // 16. Жерлица увеличивает ёмкость лунки в 2.5 раза (один раз на лунку)
    [HarmonyPatch(typeof(IceFishingHole), nameof(IceFishingHole.SetActiveTipup))]
    internal static class TipUpCapacityPatch
    {
        private static void Postfix(IceFishingHole __instance, GearItem tipupGearItem)
        {
            if (tipupGearItem == null) return;

            try
            {
                var state = HoleTracker.GetOrCreate(__instance);
                if (state.HasHadTipup) return;

                state.HasHadTipup = true;
                int oldCap = state.CapacityFish;
                state.CapacityFish = UnityEngine.Mathf.RoundToInt(oldCap * TipUpConfig.CAPACITY_MULT);
                FishingPlusLogger.Msg("[FishingPlus] Жерлица: ёмкость лунки " + oldCap
                    + " → " + state.CapacityFish + " (+150%)");
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] TipUpCapacityPatch: " + e.Message);
            }
        }
    }
}










