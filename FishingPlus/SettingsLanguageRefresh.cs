using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using GameLocalization = Il2Cpp.Localization;

namespace FishingPlus
{
    /// <summary>
    /// ModSettings строит страницу настроек один раз за сессию, поэтому смена языка
    /// в игре до готовых подписей не доходит. Здесь ловим смену языка и переписываем
    /// уже созданные UILabel, а также переводим строки в момент их присваивания.
    /// </summary>
    internal static class SettingsLanguagePatches
    {
        internal static Type GuiType() => Type.GetType("ModSettings.ModSettingsGUI, ModSettings");

        /// <summary>
        /// ModSettingsGUI — internal, поэтому его патчим вручную после инициализации,
        /// чтобы ошибка поиска цели не срывала остальные патчи сборки.
        /// </summary>
        internal static void InstallGuiPatches()
        {
            Type gui = GuiType();
            if (gui == null)
            {
                MelonLogger.Warning("[FishingPlus] ModSettingsGUI не найден");
                return;
            }

            HarmonyLib.Harmony harmony = new("FishingPlus.LanguageGui");

            TryPatch(harmony, gui, "OnEnable", nameof(OnGuiEnable));
            TryPatch(harmony, gui, "SelectMod", nameof(OnGuiSelectMod));
        }

        private static void TryPatch(HarmonyLib.Harmony harmony, Type type, string name, string postfixName)
        {
            try
            {
                MethodBase target = AccessTools.Method(type, name);
                if (target == null)
                {
                    MelonLogger.Warning("[FishingPlus] не найден метод " + name);
                    return;
                }

                MethodInfo postfix = typeof(SettingsLanguagePatches).GetMethod(
                    postfixName, BindingFlags.Static | BindingFlags.NonPublic);

                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            }
            catch (Exception e)
            {
                MelonLogger.Warning("[FishingPlus] патч " + name + ": " + e.Message);
            }
        }

        private static void OnGuiEnable() => FishingPlusLocalization.ApplyAll();

        private static void OnGuiSelectMod() => FishingPlusLocalization.ApplyAll();
    }

    /// <summary>Запоминаем панель настроек, чтобы обход был быстрым и точным.</summary>
    [HarmonyPatch(typeof(Il2Cpp.Panel_OptionsMenu), "InitializeAutosaveMenuItems")]
    internal static class OptionsMenuTrackPatch
    {
        private static void Postfix(Il2Cpp.Panel_OptionsMenu __instance)
        {
            try { FishingPlusLocalization.TrackPanel(__instance.transform); }
            catch { }
        }
    }

    [HarmonyPatch(typeof(GameLocalization), "set_Language")]
    internal static class LocalizationSetLanguagePatch
    {
        private static void Postfix() => FishingPlusLocalization.ApplyAll();
    }

    [HarmonyPatch(typeof(GameLocalization), "SelectLanguage")]
    internal static class LocalizationSelectLanguagePatch
    {
        private static void Postfix() => FishingPlusLocalization.ApplyAll();
    }

    [HarmonyPatch(typeof(Il2Cpp.Panel_OptionsMenu), "SetLanguage")]
    internal static class OptionsMenuSetLanguagePatch
    {
        private static void Postfix() => FishingPlusLocalization.ApplyAll();
    }

    [HarmonyPatch(typeof(Il2Cpp.Panel_OptionsMenu), "OnConfirmLanguage")]
    internal static class OptionsMenuConfirmLanguagePatch
    {
        private static void Postfix() => FishingPlusLocalization.ApplyAll();
    }

    [HarmonyPatch(typeof(Il2Cpp.Panel_OptionsMenu), "RefreshLanguage")]
    internal static class OptionsMenuRefreshLanguagePatch
    {
        private static void Postfix() => FishingPlusLocalization.ApplyAll();
    }

    [HarmonyPatch(typeof(Il2Cpp.UILabel), "set_text")]
    internal static class LabelTextPatch
    {
        [ThreadStatic] private static bool _busy;

        private static void Postfix(Il2Cpp.UILabel __instance)
        {
            if (_busy || __instance == null) return;

            try
            {
                _busy = true;
                FishingPlusLocalization.Rewrite(__instance);
            }
            catch
            {
            }
            finally
            {
                _busy = false;
            }
        }
    }

    /// <summary>Диагностика: какие наши патчи реально висят на целях.</summary>
    internal static class PatchProbe
    {
        internal static void Log()
        {
            MelonLogger.Msg("[FishingPlus] Патчи: "
                + Status(typeof(GameLocalization), "set_Language")
                + " | " + Status(typeof(GameLocalization), "SelectLanguage")
                + " | " + Status(typeof(Il2Cpp.Panel_OptionsMenu), "InitializeAutosaveMenuItems")
                + " | " + Status(typeof(Il2Cpp.Panel_OptionsMenu), "SetLanguage")
                + " | " + Status(typeof(Il2Cpp.UILabel), "set_text")
                + " | " + Status(SettingsLanguagePatches.GuiType(), "OnEnable")
                + " | " + Status(SettingsLanguagePatches.GuiType(), "SelectMod"));
        }

        private static string Status(Type type, string name)
        {
            try
            {
                if (type == null) return name + "=нет типа";

                MethodBase method = AccessTools.Method(type, name);
                if (method == null) return name + "=нет метода";

                Patches info = HarmonyLib.Harmony.GetPatchInfo(method);
                if (info == null) return name + "=без патчей";

                int ours = 0;
                System.Text.StringBuilder owners = new();

                foreach (Patch patch in info.Postfixes)
                {
                    owners.Append(patch.owner).Append('/');
                    if (patch.owner != null && patch.owner.Contains("FishingPlus")) ours++;
                }

                foreach (Patch patch in info.Prefixes)
                {
                    owners.Append(patch.owner).Append('/');
                    if (patch.owner != null && patch.owner.Contains("FishingPlus")) ours++;
                }

                return name + "=" + (ours > 0 ? "ок" : "ЧУЖОЙ[" + owners + "]");
            }
            catch (Exception e)
            {
                return name + "=" + e.GetType().Name;
            }
        }
    }
}
