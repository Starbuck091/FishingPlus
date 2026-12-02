using System.Reflection;
using HarmonyLib;
using MelonLoader;
using ModSettings;

namespace FishingPlus
{
    /// <summary>
    /// ModSettings С‡РёС‚Р°РµС‚ Р°С‚СЂРёР±СѓС‚С‹ РїСЂРё РєР°Р¶РґРѕРј РїРѕСЃС‚СЂРѕРµРЅРёРё РјРµРЅСЋ вЂ”
    /// Р·РґРµСЃСЊ РїРѕРґРјРµРЅСЏРµРј Р°РЅРіР»РёР№СЃРєРёРµ РїРѕРґРїРёСЃРё РЅР° СЏР·С‹Рє РёРіСЂС‹.
    /// </summary>
    [HarmonyPatch]
    internal static class ModSettingsAttributesPatch
    {
        private static MethodBase TargetMethod()
        {
            System.Type attributesType = AccessTools.TypeByName("ModSettings.Attributes");
            if (attributesType == null) return null;

            return attributesType.GetMethod(
                "GetAttributes",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        }

        private static void Postfix(
            FieldInfo field,
            ref SectionAttribute section,
            ref NameAttribute name,
            ref DescriptionAttribute description,
            ref ChoiceAttribute choice,
            ref SliderAttribute slider)
        {
            if (field == null || field.DeclaringType != typeof(FishPlusSettings)) return;

            try
            {
                if (section != null)
                {
                    string key = SectionKey(section.Title);
                    if (key != null) section = new SectionAttribute(FishingPlusLocalization.GetRaw(key));
                }

                if (name != null)
                {
                    string key = NameKey(field.Name);
                    if (key != null) name = new NameAttribute(FishingPlusLocalization.GetRaw(key));
                }

                if (description != null)
                {
                    string key = DescriptionKey(field.Name);
                    if (key != null) description = new DescriptionAttribute(FishingPlusLocalization.GetRaw(key));
                }

                if (choice != null)
                {
                    string[] keys = ChoiceKeys(field.Name);
                    if (keys != null && keys.Length == choice.Names.Length)
                    {
                        string[] values = new string[keys.Length];
                        for (int i = 0; i < keys.Length; i++)
                            values[i] = FishingPlusLocalization.GetRaw(keys[i]);

                        choice = new ChoiceAttribute(values);
                    }
                }
            }
            catch
            {
                // Ошибка локализации не должна ломать меню: остаются английские подписи.
            }

            try
            {
                MelonLogger.Msg("[FishingPlus] Подпись поля " + field.Name + " = «"
                    + (name != null ? name.Name : "?") + "»"
                    + (section != null ? " | раздел «" + section.Title + "»" : ""));
            }
            catch { }

            FishingPlusLocalization.MarkApplied();
        }

        private static string SectionKey(string title)
        {
            switch (title)
            {
                case "Fishing": return "SECTION_FISHING";
                case "Ice hole": return "SECTION_HOLE";
                case "Diagnostics": return "SECTION_DIAG";
                default: return null;
            }
        }

        private static string NameKey(string field)
        {
            switch (field)
            {
                case nameof(FishPlusSettings.FishAmount): return "FISH_AMOUNT";
                case nameof(FishPlusSettings.BiteRate): return "BITE_RATE";
                case nameof(FishPlusSettings.FishWeight): return "FISH_WEIGHT";
                case nameof(FishPlusSettings.TroutCohoFreshwater): return "TROUT_COHO";
                case nameof(FishPlusSettings.AuroraBonus): return "AURORA";
                case nameof(FishPlusSettings.BigFishChance): return "BIG_FISH";
                case nameof(FishPlusSettings.Depletion): return "DEPLETION";
                case nameof(FishPlusSettings.RestMinDays): return "REST_MIN";
                case nameof(FishPlusSettings.RestMaxDays): return "REST_MAX";
                case nameof(FishPlusSettings.VerboseLog): return "VERBOSE";
                default: return null;
            }
        }

        private static string DescriptionKey(string field)
        {
            string name = NameKey(field);
            return name == null ? null : name + "_DESC";
        }

        private static string[] ChoiceKeys(string field)
        {
            switch (field)
            {
                case nameof(FishPlusSettings.FishAmount):
                    return new[] { "LEVEL_0", "LEVEL_1", "LEVEL_2", "LEVEL_3", "LEVEL_4" };
                case nameof(FishPlusSettings.BiteRate):
                    return new[] { "BITE_0", "BITE_1", "BITE_2", "BITE_3", "BITE_4" };
                case nameof(FishPlusSettings.FishWeight):
                    return new[] { "WEIGHT_0", "WEIGHT_1", "WEIGHT_2", "WEIGHT_3", "WEIGHT_4" };
                default:
                    return null;
            }
        }
    }
}

