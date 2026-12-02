using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gameplay;
using Il2CppTLD.Gameplay.Fishing;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace FishingPlus
{
    internal enum FishWater
    {
        Unknown = 0,
        Fresh = 1,
        Salt = 2
    }

    /// <summary>
    /// Данные о десяти новых сырых рыбах: вода, GUID ассета, базовый вес в лут-таблице.
    /// </summary>
    internal static class FishData
    {
        public static readonly Dictionary<string, FishWater> Water = new()
        {
            ["GEAR_RawLakeChub"] = FishWater.Fresh,
            ["GEAR_RawLakeTrout"] = FishWater.Fresh,
            ["GEAR_RawGrayling"] = FishWater.Fresh,
            ["GEAR_RawPike"] = FishWater.Fresh,
            ["GEAR_RawDollyVarden"] = FishWater.Fresh,

            ["GEAR_RawChinook"] = FishWater.Salt,
            ["GEAR_RawSardine"] = FishWater.Salt,
            ["GEAR_RawHalibut"] = FishWater.Salt,
            ["GEAR_RawCusk"] = FishWater.Salt,
            ["GEAR_RawHerring"] = FishWater.Salt,
        };

        public static readonly Dictionary<string, string> Guid = new()
        {
            ["GEAR_RawLakeChub"] = "c4a0b55b132c8874eaf6bd08043b1130",
            ["GEAR_RawLakeTrout"] = "b818cc0111169494290b0105028d823d",
            ["GEAR_RawGrayling"] = "cc77401c6c9a90c44afa02c61f3df195",
            ["GEAR_RawPike"] = "2b24f1d382f97da4a9a1a388be24256b",
            ["GEAR_RawDollyVarden"] = "784094b9b2b500f41b556cb98670be87",

            ["GEAR_RawChinook"] = "78c6d11e463d09648b3f2e856ce97463",
            ["GEAR_RawSardine"] = "f69d7963121d53a49952fc7df4d1e6e7",
            ["GEAR_RawHalibut"] = "f6023f4154b63f4498ba657b64506708",
            ["GEAR_RawCusk"] = "46ab5361a9266a745a03dd4119d5ab32",
            ["GEAR_RawHerring"] = "d5224cc34a6f9374c8c99baa71a7c15a",
        };

        /// <summary>Базовый вес записи в лут-таблице (до множителей наживки/приманки).</summary>
        public static readonly Dictionary<string, int> SpawnWeight = new()
        {
            ["GEAR_RawLakeChub"] = 40,
            ["GEAR_RawGrayling"] = 20,
            ["GEAR_RawLakeTrout"] = 18,
            ["GEAR_RawPike"] = 12,
            ["GEAR_RawDollyVarden"] = 8,

            ["GEAR_RawSardine"] = 40,
            ["GEAR_RawHerring"] = 26,
            ["GEAR_RawCusk"] = 22,
            ["GEAR_RawChinook"] = 5,
            ["GEAR_RawHalibut"] = 2,
        };

        public static bool IsOurs(string name)
        {
            return !string.IsNullOrEmpty(name) && Water.ContainsKey(name);
        }

        public static FishWater WaterOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return FishWater.Unknown;
            return Water.TryGetValue(name, out FishWater w) ? w : FishWater.Unknown;
        }
    }

    /// <summary>
    /// Определяет тип водоёма по содержимому лут-таблицы и дописывает в неё наших рыб.
    /// </summary>
    internal static class FishLootTables
    {
        private static readonly HashSet<string> VanillaFresh = new()
        {
            "GEAR_RawGoldeye", "GEAR_RawSmallMouthBass",
            "GEAR_RawLakeWhiteFish", "GEAR_RawRainbowTrout"
        };

        private static readonly HashSet<string> VanillaSalt = new()
        {
            "GEAR_RawRockfish", "GEAR_RawRedIrishLord"
        };

        private static readonly Dictionary<int, FishWater> _waterCache = new();
        private static readonly HashSet<int> _dumped = new();

        public static FishWater Classify(FishLootTableData table)
        {
            if (table == null) return FishWater.Unknown;

            int id = table.GetInstanceID();
            if (_waterCache.TryGetValue(id, out FishWater cached)) return cached;

            int fresh = 0, salt = 0;
            try
            {
                var entries = table.m_BaseEntries;
                if (entries != null)
                {
                    for (int i = 0; i < entries.Count; i++)
                    {
                        string n = LootTableHelper.ResolveName(entries[i]);
                        if (n == null) continue;
                        if (VanillaFresh.Contains(n)) fresh++;
                        else if (VanillaSalt.Contains(n)) salt++;
                    }
                }
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] Classify: " + e.GetType().Name + ": " + e.Message);
            }

            FishWater result = fresh > salt ? FishWater.Fresh
                             : salt > fresh ? FishWater.Salt
                             : FishWater.Unknown;

            _waterCache[id] = result;
            FishingPlusLogger.Msg("[FishingPlus] Лут-таблица '" + table.name + "': вода="
                + result + " (пресных " + fresh + ", морских " + salt + ")");
            return result;
        }

        public static void Ensure(FishLootTableData table)
        {
            if (table == null) return;

            FishWater water = Classify(table);
            if (water == FishWater.Unknown) return;

            try
            {
                var entries = table.m_BaseEntries;
                if (entries == null) return;

                DumpOnce(table, water);

                int added = 0;
                foreach (var pair in FishData.Guid)
                {
                    if (FishData.WaterOf(pair.Key) != water) continue;
                    if (ContainsGuid(table, pair.Value)) continue;

                    var entry = new RandomTableDataEntry<AssetReferenceGearItem>
                    {
                        m_Item = new AssetReferenceGearItem(pair.Value),
                        m_Weight = FishData.SpawnWeight.TryGetValue(pair.Key, out int w) ? w : 10
                    };
                    entries.Add(entry);
                    added++;
                    FishingPlusLogger.Msg("[FishingPlus] В таблицу '" + table.name + "' добавлена "
                        + pair.Key + " (вес " + entry.m_Weight + ")");
                }

                if (added > 0)
                {
                    try { table.FilterEntries(); } catch (Exception e) { FishingPlusLogger.Warning("[FishingPlus] FilterEntries: " + e.Message); }
                    FishingPlusLogger.Msg("[FishingPlus] Таблица '" + table.name + "': добавлено рыб " + added);
                    LogResolution(table);
                }
            }
            catch (Exception e)
            {
                FishingPlusLogger.Warning("[FishingPlus] Ensure(" + (table != null ? table.name : "?") + "): "
                    + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void LogResolution(FishLootTableData table)
        {
            try
            {
                var entries = table.m_BaseEntries;
                if (entries == null) return;
                int ok = 0, bad = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e == null) continue;
                    string n = LootTableHelper.ResolveName(e);
                    if (n == null) { bad++; continue; }
                    if (FishData.IsOurs(n)) ok++;
                }
                if (ok > 0)
                    FishingPlusLogger.Msg("[FishingPlus] Таблица '" + table.name
                        + "': наших рыб разрешилось " + ok);
                if (bad > 0)
                    FishingPlusLogger.Warning("[FishingPlus] Таблица '" + table.name
                        + "': ассетов не разрешилось " + bad + " (возможна асинхронная подгрузка)");
            }
            catch { }
        }

        private static void DumpOnce(FishLootTableData table, FishWater water)
        {
            int id = table.GetInstanceID();
            if (!_dumped.Add(id)) return;

            try
            {
                var entries = table.m_BaseEntries;
                if (entries == null) return;
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e == null) continue;
                    FishingPlusLogger.Msg("[FishingPlus]   состав: " + (LootTableHelper.ResolveName(e) ?? "?")
                        + " вес " + e.m_Weight);
                }
            }
            catch { }
        }

        public static bool ContainsGuid(FishLootTableData table, string guid)
        {
            if (table?.m_BaseEntries == null || string.IsNullOrEmpty(guid)) return false;
            try
            {
                var entries = table.m_BaseEntries;
                for (int i = 0; i < entries.Count; i++)
                {
                    var ar = entries[i]?.m_Item;
                    if (ar == null) continue;
                    try { if (ar.AssetGUID == guid) return true; } catch { }
                }
            }
            catch { }
            return false;
        }
    }
}
