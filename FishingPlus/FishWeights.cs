using System.Collections.Generic;
using UnityEngine;

namespace FishingPlus
{
    /// <summary>
    /// Собственный разброс веса для рыб: обычный диапазон + редкие крупные экземпляры.
    /// Вес дробный, без «ровных» шагов вроде кратности 5 граммам.
    /// </summary>
    internal static class FishWeights
    {
        private struct Range
        {
            public float Min;
            public float Common;
            public float Max;
        }

        private static Range R(float min, float common, float max) => new Range
        {
            Min = min,
            Common = common,
            Max = max
        };

        private static readonly Dictionary<string, Range> Ranges = new()
        {
            // Наши рыбы, добавленные модом
            ["GEAR_RawLakeChub"] = R(0.010f, 0.070f, 0.100f),
            ["GEAR_RawLakeTrout"] = R(1.000f, 3.000f, 8.000f),
            ["GEAR_RawGrayling"] = R(0.300f, 0.600f, 2.000f),
            ["GEAR_RawPike"] = R(1.000f, 3.000f, 12.000f),
            ["GEAR_RawDollyVarden"] = R(0.700f, 2.000f, 6.000f),
            ["GEAR_RawChinook"] = R(4.000f, 7.000f, 17.000f),
            ["GEAR_RawSardine"] = R(0.010f, 0.070f, 0.100f),
            ["GEAR_RawHalibut"] = R(5.000f, 11.000f, 38.000f),
            ["GEAR_RawCusk"] = R(1.000f, 3.000f, 6.000f),
            ["GEAR_RawHerring"] = R(0.200f, 0.500f, 1.000f),

            // Ванильные рыбы: баланс веса
            ["GEAR_RawGoldeye"] = R(0.150f, 0.300f, 1.000f),
            ["GEAR_RawLakeWhiteFish"] = R(0.700f, 2.000f, 4.000f),
            ["GEAR_RawSmallMouthBass"] = R(1.000f, 3.000f, 9.000f),
            ["GEAR_RawBurbot"] = R(2.000f, 6.000f, 24.000f),
            ["GEAR_RawRainbowTrout"] = R(0.500f, 2.000f, 4.000f),
            ["GEAR_RawCohoSalmon"] = R(2.000f, 5.000f, 9.000f),
            ["GEAR_RawRockfish"] = R(0.800f, 3.500f, 7.000f),
            ["GEAR_RawRedIrishLord"] = R(0.200f, 0.800f, 1.500f),
        };

        public static bool TryRoll(string name, out float kg)
        {
            kg = 0f;
            if (string.IsNullOrEmpty(name)) return false;
            if (!Ranges.TryGetValue(name, out Range r)) return false;

            // Шанс крупного экземпляра берём из настроек.
            // У малоротого окуня он вчетверо ниже — так задумано.
            float bigChance = FishPlusSettings.BigFishChance01;
            if (name == "GEAR_RawSmallMouthBass") bigChance *= 0.25f;

            float commonChance = Mathf.Clamp01(1f - bigChance);

            float roll = UnityEngine.Random.value;
            if (roll < commonChance)
            {
                kg = Mathf.Lerp(r.Min, r.Common, UnityEngine.Random.value);
            }
            else
            {
                // Хвост диапазона: чем крупнее, тем реже
                float t = UnityEngine.Random.value;
                t *= t;
                kg = Mathf.Lerp(r.Common, r.Max, t);
            }

            // Убираем «ровные» значения, чтобы вес выглядел живым
            kg += UnityEngine.Random.Range(-0.00045f, 0.00045f);

            kg *= FishPlusSettings.WeightMultiplier;

            // Максимум вида не превышаем: рекордные рыбы остаются редкостью
            kg = Mathf.Clamp(kg, 0.005f, r.Max);
            return true;
        }
    }
}

