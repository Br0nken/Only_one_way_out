using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LootManager : MonoBehaviour
{
    [SerializeField] private float lootPerRoom = 1.5f;

    private ItemData[] allItems;

    public void GenerateLoot(List<RoomData> rooms)
    {
        allItems = Resources.LoadAll<ItemData>("Items");

        int totalLootCount = Mathf.RoundToInt(rooms.Count * lootPerRoom);

        // Группируем комнаты по зонам
        var roomsByZone = rooms
            .GroupBy(r => r.ZoneType)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Собираем ВСЕ спаунпоинты по зонам
        Dictionary<RoomZoneType, List<Transform>> zoneSpawnPoints = new();

        foreach (var room in rooms)
        {
            var holder = room.RoomObject.GetComponent<RoomDataHolder>();

            if (holder == null || holder.LootSpawnPoints == null)
                continue;

            if (!zoneSpawnPoints.ContainsKey(room.ZoneType))
                zoneSpawnPoints[room.ZoneType] = new List<Transform>();

            zoneSpawnPoints[room.ZoneType].AddRange(holder.LootSpawnPoints);
        }

        int totalSpawned = 0;

        // Работаем по каждой зоне отдельно
        foreach (var kvp in roomsByZone)
        {
            var zone = kvp.Key;
            var zoneRooms = kvp.Value;

            int zoneLootCount = Mathf.RoundToInt(
                (float)zoneRooms.Count / rooms.Count * totalLootCount
            );

            // Предметы этой зоны
            var zoneItems = allItems
                .Where(i => ConvertZone(i, zone))
                .ToList();

            if (zoneItems.Count == 0)
                continue;

            // Генерим пул (с минимумами и весами)
            var zoneLoot = GenerateZoneLoot(zoneItems, zoneLootCount, zone);

            // Берём спауны этой зоны
            if (!zoneSpawnPoints.ContainsKey(zone))
                continue;

            var spawnPoints = zoneSpawnPoints[zone]
                .OrderBy(x => Random.value)
                .ToList();

            int spawnCount = Mathf.Min(zoneLoot.Count, spawnPoints.Count);

            for (int i = 0; i < spawnCount; i++)
            {
                var item = zoneLoot[i];
                var point = spawnPoints[i];

                if (item.prefab == null)
                {
                    LevelGenLog.Warn($"No prefab for {item.itemName}");
                    continue;
                }

                Instantiate(item.prefab, point.position, Quaternion.identity);
                totalSpawned++;
            }

            LevelGenLog.Log($"[{zone}] заспавнено: {spawnCount}");
        }

        LevelGenLog.Log($"Всего заспавнено лута: {totalSpawned} / {totalLootCount}");
    }

    private bool ConvertZone(ItemData item, RoomZoneType zone)
    {
        foreach (var z in item.zones)
        {
            if (z == LootZone.Any)
                return true;

            if ((z == LootZone.Common && zone == RoomZoneType.Base) ||
                (z == LootZone.Medical && zone == RoomZoneType.Med) ||
                (z == LootZone.Electrical && zone == RoomZoneType.Electro))
                return true;
        }

        return false;
    }

    private List<ItemData> GenerateZoneLoot(List<ItemData> items, int targetCount, RoomZoneType zone)
    {
        List<ItemData> pool = new List<ItemData>();
        Dictionary<ItemData, int> counts = items.ToDictionary(i => i, i => 0);

        // Минимумы (с учётом зоны)
        foreach (var item in items)
        {
            LootZone lootZone = ConvertToLootZone(zone);
            item.GetSpawnSettings(lootZone, out int weight, out int minCount, out int maxCount);

            for (int i = 0; i < minCount; i++)
            {
                pool.Add(item);
                counts[item]++;
            }
        }

        // Добивка весами
        while (pool.Count < targetCount)
        {
            var item = GetWeightedRandom(items, counts, zone);
            pool.Add(item);
            counts[item]++;
        }

        return pool;
    }

    private ItemData GetWeightedRandom(List<ItemData> items, Dictionary<ItemData, int> counts, RoomZoneType zone)
    {
        float totalWeight = 0f;
        Dictionary<ItemData, float> weights = new Dictionary<ItemData, float>();

        foreach (var item in items)
        {
            LootZone lootZone = ConvertToLootZone(zone);
            item.GetSpawnSettings(lootZone, out int baseW, out int minC, out int maxC);

            float weight = baseW;

            float modifier = 1f - (counts[item] / (float)Mathf.Max(1, maxC));
            modifier = Mathf.Clamp(modifier, 0.3f, 1.5f);

            weight *= modifier;

            weights[item] = weight;
            totalWeight += weight;
        }

        float roll = Random.value * totalWeight;

        foreach (var kvp in weights)
        {
            roll -= kvp.Value;
            if (roll <= 0)
                return kvp.Key;
        }

        return items[Random.Range(0, items.Count)];
    }

    private LootZone ConvertToLootZone(RoomZoneType roomZone)
    {
        return roomZone switch
        {
            RoomZoneType.Base => LootZone.Common,
            RoomZoneType.Med => LootZone.Medical,
            RoomZoneType.Electro => LootZone.Electrical,
            _ => LootZone.Common
        };
    }
}