using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace FishingPlus
{
    /// <summary>
    /// Р Р°Р·РјРµСЂ РЅР°С€РёС… СЂС‹Р± РїСЂРѕРїРѕСЂС†РёРѕРЅР°Р»РµРЅ РІРµСЃСѓ вЂ” РїРѕ С‚РѕР№ Р¶Рµ РёРґРµРµ, С‡С‚Рѕ РІ ScaledFishMod,
    /// РЅРѕ С‚РѕР»СЊРєРѕ РґР»СЏ СЂС‹Р± FishingPlus. Р’Р°РЅРёР»СЊРЅС‹Рµ РІРёРґС‹ РѕСЃС‚Р°СЋС‚СЃСЏ Р·Р° ScaledFishMod.
    /// </summary>
    internal static class FishScaling
    {
        private struct Curve
        {
            public float MinKg;
            public float MaxKg;
            public float MinScale;
            public float MaxScale;
        }

        private static Curve C(float minKg, float maxKg, float minScale, float maxScale) => new Curve
        {
            MinKg = minKg,
            MaxKg = maxKg,
            MinScale = minScale,
            MaxScale = maxScale
        };

        // Р”РёР°РїР°Р·РѕРЅС‹ СЃРѕРІРїР°РґР°СЋС‚ СЃ FishWeights: РІРµСЃ РІРЅРµ РґРёР°РїР°Р·РѕРЅР° РѕР±СЂРµР·Р°РµС‚СЃСЏ.
        private static readonly Dictionary<string, Curve> Curves = new()
        {
            ["herring"] = C(0.200f, 1.000f, 0.85f, 1.20f),
            ["grayling"] = C(0.300f, 2.000f, 0.80f, 1.25f),
            ["dollyvarden"] = C(0.700f, 6.000f, 0.80f, 1.30f),
            ["laketrout"] = C(1.000f, 8.000f, 0.85f, 1.35f),
            ["pike"] = C(1.000f, 12.000f, 0.85f, 1.45f),
            ["cusk"] = C(1.000f, 6.000f, 0.85f, 1.30f),
            ["chinook"] = C(4.000f, 17.000f, 0.90f, 1.40f),
            ["halibut"] = C(5.000f, 38.000f, 0.90f, 1.45f),
        };

        private static readonly Dictionary<int, Vector3> BaseScales = new();
        private static readonly HashSet<string> Reported = new();

        public static string SpeciesKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            string n = FishPlusRegistry.Normalize(name);
            if (n.StartsWith("GEAR_Raw")) n = n.Substring("GEAR_Raw".Length);
            else if (n.StartsWith("GEAR_Cooked")) n = n.Substring("GEAR_Cooked".Length);
            else return null;

            return n.ToLowerInvariant();
        }

        public static void Apply(GearItem gi)
        {
            try
            {
                if (gi == null) return;
                if (gi.m_InPlayerInventory) return;

                string key = SpeciesKey(gi.name);
                if (key == null) return;
                if (!Curves.TryGetValue(key, out Curve curve)) return;

                float kg = FishMass.WeightKg(gi);
                if (kg <= 0.01f) return;

                float t = Mathf.Clamp01(Mathf.InverseLerp(curve.MinKg, curve.MaxKg, kg));
                float factor = Mathf.Lerp(curve.MinScale, curve.MaxScale, t);

                Transform tr = gi.transform;
                if (tr == null) return;

                int id = gi.GetInstanceID();
                if (!BaseScales.TryGetValue(id, out Vector3 baseScale))
                {
                    baseScale = tr.localScale;
                    BaseScales[id] = baseScale;
                }

                tr.localScale = baseScale * factor;

                if (Reported.Add(key))
                    FishingPlusLogger.Msg("[FishingPlus] РњР°СЃС€С‚Р°Р± РїРѕ РІРµСЃСѓ: " + key
                        + " " + kg.ToString("F2") + " РєРі в†’ x" + factor.ToString("F2"));
            }
            catch { }
        }

        public static IEnumerator ApplyAfterSpawn(GearItem gi)
        {
            yield return null;
            yield return null;
            yield return null;

            Apply(gi);
        }

        public static IEnumerator ApplyAfterDrop(GearItem gi)
        {
            if (gi == null) yield break;

            int guard = 0;
            while (gi.m_InPlayerInventory)
            {
                yield return null;
                if (++guard > 30) yield break;
            }

            Apply(gi);
        }
    }

    [HarmonyPatch(typeof(GearItem), nameof(GearItem.Awake))]
    internal static class FishScaleOnAwake
    {
        private static void Postfix(GearItem __instance)
        {
            try
            {
                if (__instance == null || __instance.m_InPlayerInventory) return;
                if (FishScaling.SpeciesKey(__instance.name) == null) return;

                CookedWeightFix.NoteRaw(__instance);
                CookedWeightFix.TryApply(__instance);

                MelonCoroutines.Start(FishScaling.ApplyAfterSpawn(__instance));
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(GearItem), nameof(GearItem.Drop))]
    internal static class FishScaleOnDrop
    {
        private static void Postfix(GearItem __instance)
        {
            try
            {
                if (__instance == null) return;
                if (FishScaling.SpeciesKey(__instance.name) == null) return;

                MelonCoroutines.Start(FishScaling.ApplyAfterDrop(__instance));
            }
            catch { }
        }
    }
}


