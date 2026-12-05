using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using GameLocalization = Il2Cpp.Localization;

namespace FishingPlus
{
    /// <summary>
    /// Подписи страницы настроек: [0] — английский, [1] — русский.
    /// Язык берётся из s_Language (реально загруженная таблица), затем PlayerPrefs, затем из системы.
    /// </summary>
    internal static class FishingPlusLocalization
    {
        private static readonly Dictionary<string, string[]> Texts = new()
        {
            // ---- Разделы ----
            ["SECTION_FISHING"] = new[] { "Fishing", "Рыбалка" },
            ["SECTION_HOLE"] = new[] { "Ice hole", "Лунка" },
            ["SECTION_DIAG"] = new[] { "Diagnostics", "Диагностика" },

            // ---- Количество рыбы ----
            ["FISH_AMOUNT"] = new[] { "Fish amount", "Количество рыбы" },
            ["FISH_AMOUNT_DESC"] = new[]
            {
                "How many fish a fresh ice hole can give before it needs rest.",
                "Сколько рыбы может дать новая лунка, прежде чем ей потребуется отдых."
            },
            ["LEVEL_0"] = new[] { "Very low", "Очень низкое" },
            ["LEVEL_1"] = new[] { "Low", "Низкое" },
            ["LEVEL_2"] = new[] { "Medium", "Среднее" },
            ["LEVEL_3"] = new[] { "High", "Высокое" },
            ["LEVEL_4"] = new[] { "Very high", "Очень высокое" },

            // ---- Клёв ----
            ["BITE_RATE"] = new[] { "Bite rate multiplier", "Множитель клёва" },
            ["BITE_RATE_DESC"] = new[]
            {
                "Global bite speed. Higher values mean fish bite more often.",
                "Общая скорость клёва. Чем выше значение, тем чаще клюёт рыба."
            },
            ["BITE_0"] = new[] { "Very low", "Очень низкий" },
            ["BITE_1"] = new[] { "Low", "Низкий" },
            ["BITE_2"] = new[] { "Medium", "Средний" },
            ["BITE_3"] = new[] { "High", "Высокий" },
            ["BITE_4"] = new[] { "Very high", "Очень высокий" },

            // ---- Вес ----
            ["FISH_WEIGHT"] = new[] { "Fish weight multiplier", "Множитель веса рыбы" },
            ["FISH_WEIGHT_DESC"] = new[]
            {
                "Global weight bonus for caught fish. Record-sized fish stay rare and are not raised above their maximum.",
                "Общий бонус к весу пойманной рыбы. Рекордные экземпляры остаются редкостью и не поднимаются выше своего максимума."
            },
            ["WEIGHT_0"] = new[] { "Very low", "Очень низкий" },
            ["WEIGHT_1"] = new[] { "Low", "Низкий" },
            ["WEIGHT_2"] = new[] { "Medium", "Средний" },
            ["WEIGHT_3"] = new[] { "High", "Высокий" },
            ["WEIGHT_4"] = new[] { "Very high", "Очень высокий" },

            // ---- Форель и кижуч ----
            ["TROUT_COHO"] = new[]
            {
                "Rainbow trout and coho in freshwater",
                "Радужная форель и кижуч в пресной воде"
            },
            ["TROUT_COHO_DESC"] = new[]
            {
                "Allow rainbow trout and coho salmon to be caught in freshwater lakes and rivers.",
                "Разрешить ловить радужную форель и кижуча в пресных озёрах и реках."
            },

            // ---- Сияние ----
            ["AURORA"] = new[] { "Aurora bonus", "Бонус северного сияния" },
            ["AURORA_DESC"] = new[]
            {
                "Fish bite noticeably more actively during the northern lights.",
                "Во время северного сияния рыба клюёт заметно активнее."
            },

            // ---- Крупная рыба ----
            ["BIG_FISH"] = new[] { "Big fish chance", "Шанс поимки крупной рыбы" },
            ["BIG_FISH_DESC"] = new[]
            {
                "Chance, in percent, that a caught fish is larger than its usual weight range.",
                "Шанс в процентах, что пойманная рыба окажется крупнее обычного диапазона веса."
            },

            // ---- Лунка ----
            ["DEPLETION"] = new[] { "Ice hole depletion", "Истощение лунки" },
            ["DEPLETION_DESC"] = new[]
            {
                "An ice hole runs out of fish after a number of catches and then needs rest time.",
                "Лунка перестаёт давать рыбу после определённого числа уловов и затем требует времени на отдых."
            },
            ["REST_MIN"] = new[] { "Rest: minimum days", "Отдых: минимум дней" },
            ["REST_MIN_DESC"] = new[]
            {
                "Minimum rest time for a depleted ice hole, in days.",
                "Минимальное время отдыха истощённой лунки в днях."
            },
            ["REST_MAX"] = new[] { "Rest: maximum days", "Отдых: максимум дней" },
            ["REST_MAX_DESC"] = new[]
            {
                "Maximum rest time for a depleted ice hole, in days.",
                "Максимальное время отдыха истощённой лунки в днях."
            },
            ["TIPUP_WAIT"] = new[] { "Tip-up wait time", "Время ожидания на жерлице" },
            ["TIPUP_WAIT_DESC"] = new[]
            {
                "How long a tip-up waits for a bite. Lower values mean faster bites.",
                "Сколько ждать поклёвки на жерлице. Чем ниже значение, тем быстрее поклёвка."
            },

            // ---- Диагностика ----
            ["VERBOSE"] = new[] { "Verbose logging", "Подробный лог" },
            ["VERBOSE_DESC"] = new[]
            {
                "Write detailed fishing logs to UserData/FishingPlus/FishingPlus.log.",
                "Писать подробный лог рыбалки в UserData/FishingPlus/FishingPlus.log."
            },
        };

        // Индексируются оба языка сразу: сравнение без учёта регистра и без крайних пробелов.
        private static readonly Dictionary<string, string> Lookup = new(StringComparer.OrdinalIgnoreCase);

        private static bool _russian;
        private static bool _initialized;
        private static string _lastReport;
        private static Transform _panel;

        static FishingPlusLocalization()
        {
            foreach (var item in Texts)
            {
                foreach (string variant in item.Value)
                {
                    if (!string.IsNullOrEmpty(variant)) Lookup[variant.Trim()] = item.Key;
                }
            }
        }

        /// <summary>Язык, реально загруженный в игре. Поле, а не свойство: не тянет загрузку бандлов.</summary>
        internal static void Refresh()
        {
            string language = Detect(out string source);

            _russian = LooksRussian(language);
            _initialized = true;

            Report(language, source);
        }

        internal static bool IsRussian()
        {
            // Пока s_Language пуст, игра ещё не загрузила таблицу языка: значение
            // из PlayerPrefs в этот момент может быть устаревшим, поэтому не кэшируем.
            if (!_initialized || string.IsNullOrEmpty(SafeGameLanguage())) Refresh();
            return _russian;
        }

        internal static void MarkApplied()
        {
            Refresh();
            _watchKey = WatchKey();
        }

        private static string _watchKey;

        private static string WatchKey() => SafeGameLanguage() + "|" + SafePrefsLanguage();

        /// <summary>
        /// Дешёвая проверка раз в полсекунды: сменился ли язык. Нужна на случай,
        /// если события смены языка не сработали.
        /// </summary>
        internal static void Watch()
        {
            string key = WatchKey();

            if (!string.IsNullOrEmpty(SafeGameLanguage()) && key != _watchKey)
            {
                _watchKey = key;
                ApplyAll();
                return;
            }

            RefreshVisiblePage();
        }

        private static UnityEngine.Component _gui;
        private static Type _guiType;

        /// <summary>
        /// ModSettings выставляет описания и значения списков уже после сборки страницы,
        /// поэтому пока страница открыта, повторяем замену по её дереву.
        /// </summary>
        private static void RefreshVisiblePage()
        {
            try
            {
                if (_guiType == null) _guiType = Type.GetType("ModSettings.ModSettingsGUI, ModSettings");
                if (_guiType == null) return;

                if (_gui == null)
                {
                    Il2CppSystem.Type il2CppType = Il2CppInterop.Runtime.Il2CppType.From(_guiType);

                    foreach (UnityEngine.Object candidate in Resources.FindObjectsOfTypeAll(il2CppType))
                    {
                        UnityEngine.Component component = candidate as UnityEngine.Component;
                        if (component == null || component.gameObject == null) continue;
                        if (!component.gameObject.activeInHierarchy) continue;

                        _gui = component;
                        break;
                    }
                }

                if (_gui == null || _gui.gameObject == null || !_gui.gameObject.activeInHierarchy) return;

                Il2Cpp.UILabel[] labels = _gui.gameObject.GetComponentsInChildren<Il2Cpp.UILabel>(true);
                foreach (Il2Cpp.UILabel label in labels) Rewrite(label);
            }
            catch
            {
            }
        }

        internal static void TrackPanel(Transform panel)
        {
            if (panel != null) _panel = panel;
        }

        /// <summary>Переписать уже созданные подписи на текущем языке.</summary>
        internal static void ApplyAll()
        {
            Refresh();

            FishingPlusLogger.Local("Обновление подписей меню: " + (_russian ? "ru" : "en"));

            try
            {
                int panelTotal = 0;
                int panelChanged = 0;
                int sceneTotal = 0;
                int sceneChanged = 0;

                if (_panel != null)
                {
                    Il2Cpp.UILabel[] panelLabels = Collect(_panel);
                    panelTotal = panelLabels.Length;

                    foreach (Il2Cpp.UILabel label in panelLabels)
                    {
                        if (Rewrite(label)) panelChanged++;
                    }
                }

                Il2Cpp.UILabel[] allLabels = AllLabels();
                if (allLabels != null)
                {
                    sceneTotal = allLabels.Length;

                    foreach (Il2Cpp.UILabel label in allLabels)
                    {
                        if (Rewrite(label)) sceneChanged++;
                    }
                }

                FishingPlusLogger.Local("Локализация меню: " + (_russian ? "ru" : "en")
                    + " | панель: " + panelChanged + "/" + panelTotal
                    + " | сцена: " + sceneChanged + "/" + sceneTotal);

                if (!_russian) LogUntranslated(allLabels);
            }
            catch (Exception e)
            {
                FishingPlusLogger.LocalWarning("Ошибка обновления подписей: " + e.Message);
            }
        }

        private static Il2Cpp.UILabel[] Collect(Transform root)
        {
            try { return root.GetComponentsInChildren<Il2Cpp.UILabel>(true); }
            catch { return Array.Empty<Il2Cpp.UILabel>(); }
        }

        private static void LogUntranslated(Il2Cpp.UILabel[] labels)
        {
            if (labels == null) return;

            int shown = 0;

            foreach (Il2Cpp.UILabel label in labels)
            {
                try
                {
                    string text = label != null ? label.text : null;
                    if (string.IsNullOrEmpty(text) || !HasCyrillic(text)) continue;

                    FishingPlusLogger.Local("Без перевода: «" + text + "»");
                    if (++shown >= 10) break;
                }
                catch { }
            }
        }

        private static bool HasCyrillic(string text)
        {
            foreach (char c in text)
            {
                if ((c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё') return true;
            }

            return false;
        }

        private static Il2Cpp.UILabel[] AllLabels()        {
            try { return UnityEngine.Object.FindObjectsOfType<Il2Cpp.UILabel>(true); }
            catch { }

            try { return Resources.FindObjectsOfTypeAll<Il2Cpp.UILabel>(); }
            catch { return null; }
        }

        /// <summary>Подставить перевод, если строка совпала со словарём. true — текст изменён.</summary>
        internal static bool Rewrite(Il2Cpp.UILabel label)
        {
            if (label == null) return false;

            try
            {
                if (!TryTranslate(label.text, out string translated)) return false;
                label.text = translated;
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static bool TryTranslate(string text, out string result)
        {
            result = null;
            if (string.IsNullOrEmpty(text)) return false;

            if (!Lookup.TryGetValue(text, out string key))
            {
                string trimmed = text.Trim();
                if (trimmed.Length == 0 || !Lookup.TryGetValue(trimmed, out key)) return false;
            }

            string[] pair = Texts[key];
            string target = IsRussian() ? pair[1] : pair[0];
            if (string.Equals(target, text, StringComparison.Ordinal)) return false;

            result = target;
            return true;
        }

        internal static string GetRaw(string key)
        {
            if (!Texts.TryGetValue(key, out string[] pair)) return key;
            return IsRussian() ? pair[1] : pair[0];
        }

        private static string Detect(out string source)
        {
            string game = SafeGameLanguage();
            if (!string.IsNullOrEmpty(game))
            {
                source = "s_Language";
                return game;
            }

            string prefs = SafePrefsLanguage();
            if (!string.IsNullOrEmpty(prefs))
            {
                source = "PlayerPrefs Language";
                return prefs;
            }

            source = "system language";
            return SafeSystemLanguage();
        }

        private static string SafeGameLanguage()
        {
            try { return GameLocalization.s_Language ?? string.Empty; }
            catch { return string.Empty; }
        }

        private static string SafePrefsLanguage()
        {
            try { return PlayerPrefs.GetString("Language", string.Empty) ?? string.Empty; }
            catch { return string.Empty; }
        }

        private static string SafeSystemLanguage()
        {
            try { return Application.systemLanguage.ToString(); }
            catch { }

            try { return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; }
            catch { return string.Empty; }
        }

        private static bool LooksRussian(string language)
        {
            if (string.IsNullOrEmpty(language)) return false;

            return language.StartsWith("ru", StringComparison.OrdinalIgnoreCase)
                || language.IndexOf("russian", StringComparison.OrdinalIgnoreCase) >= 0
                || language.IndexOf("русск", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void Report(string language, string source)
        {
            string prefs = SafePrefsLanguage();
            string game = SafeGameLanguage();
            string key = prefs + "|" + game + "|" + source + "|" + _russian;
            if (key == _lastReport) return;

            _lastReport = key;
            FishingPlusLogger.Local("Меню настроек: "
                + (_russian ? "ru" : "en") + " (источник: " + source
                + ", язык: «" + language + "», s_Language: «" + game
                + "», PlayerPrefs: «" + prefs + "»)");
        }
    }
}

