using System.Collections.Generic;
using Il2Cpp;

namespace FishingPlus
{
    /// <summary>
    /// Приготовление в игре не переносит вес конкретного экземпляра: готовая рыба
    /// появляется с параметрами префаба. Приводим её к ванильным правилам:
    /// вес теряет 1/3, плотность калорий растёт на 87,5% (итого +25% калорий).
    /// </summary>
    internal static class CookedWeightFix
    {
        private const float WeightFactor = 2f / 3f;

        // Последний известный вес сырой рыбы по виду.
        private static readonly Dictionary<string, float> RawKg = new();

        public static void NoteRaw(GearItem gi)
        {
            if (gi == null) return;

            string name = FishPlusRegistry.Normalize(gi.name);
            if (!FishPlusRegistry.IsRaw(name)) return;

            string species = FishScaling.SpeciesKey(name);
            if (species == null) return;

            float kg = FishMass.WeightKg(gi);
            if (kg > 0.01f) RawKg[species] = kg;
        }

        public static void TryApply(GearItem gi)
        {
            if (gi == null) return;

            string name = FishPlusRegistry.Normalize(gi.name);
            if (!FishPlusRegistry.IsCooked(name)) return;

            string species = FishScaling.SpeciesKey(name);
            if (species == null || !RawKg.TryGetValue(species, out float rawKg)) return;

            float cookedKg = rawKg * WeightFactor;
            if (cookedKg <= 0.01f) return;

            float before = FishMass.WeightKg(gi);

            FishMass.SetWeightKg(gi, cookedKg);
            FishMass.SetCaloriesFromWeight(gi);

            FishingPlusLogger.Msg("Готовка " + name + ": "
                + before.ToString("F2") + " → " + cookedKg.ToString("F2") + " кг");
        }
    }
}

