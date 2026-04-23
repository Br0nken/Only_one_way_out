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

        // 1. Группировка по зонам
        var roomsByZone = rooms
            .GroupBy(r => r.ZoneType)
            .ToDictionary(g => g.Key, g => g.ToList());

        List<ItemData> globalPool = new List<ItemData>();

        foreach (var kvp in roomsByZone)
        {
            var zone = kvp.Key;
            var zoneRooms = kvp.Value;

            int zoneLootCount = Mathf.RoundToInt(
                (float)zoneRooms.Count / rooms.Count * totalLootCount
            );

            var zoneItems = allItems
                .Where(i => ConvertZone(i, zone))
                .ToList();

            var zoneLoot = GenerateZoneLoot(zoneItems, zoneLootCount);
            globalPool.AddRange(zoneLoot);
        }

        // 2. Перемешиваем пул
        globalPool = globalPool.OrderBy(x => Random.value).ToList();

        // 3. Распределение по комнатам
        int poolIndex = 0;

        foreach (var room in rooms)
        {
            int spawnCount = GetRoomLootCount(room);

            var holder = room.RoomObject.GetComponent<RoomDataHolder>();

            var spawnPoints = holder.LootSpawnPoints
                .OrderBy(x => Random.value)
                .ToList();

            spawnCount = Mathf.Min(spawnCount, spawnPoints.Count);

            // ВАЖНО: фильтруем предметы ПОД КОМНАТУ
            var roomItems = allItems
                .Where(i => ConvertZone(i, room.ZoneType))
                .ToList();

            // если вдруг ничего не найдено — fallback
            if (roomItems.Count == 0)
            {
                roomItems = allItems
                    .Where(i => i.zones.Contains(LootZone.Any))
                    .ToList();
            }

            // локальные счётчики (чтобы веса работали в рамках комнаты)
            Dictionary<ItemData, int> localCounts = roomItems.ToDictionary(i => i, i => 0);

            for (int i = 0; i < spawnCount; i++)
            {
                var item = GetWeightedRandom(roomItems, localCounts);

                localCounts[item]++;

                var point = spawnPoints[i];

                if (item.prefab == null)
                {
                    Debug.LogWarning($"No prefab for {item.itemName}");
                    continue;
                }

                Instantiate(item.prefab, point.position, Quaternion.identity);
            }
        }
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

    private int GetRoomLootCount(RoomData room)
    {
        int baseCount = Mathf.RoundToInt(lootPerRoom);

        float densityModifier = 1f + (room.LootDensity * 0.3f);

        return Mathf.Clamp(
            Mathf.RoundToInt(baseCount * densityModifier),
            0,
            room.PrefabSource.LootSpawnPoints.Count
        );
    }

    private List<ItemData> GenerateZoneLoot(List<ItemData> items, int targetCount)
    {
        List<ItemData> pool = new List<ItemData>();

        Dictionary<ItemData, int> counts = items.ToDictionary(i => i, i => 0);

        // Минимумы
        foreach (var item in items)
        {
            for (int i = 0; i < item.minCount; i++)
            {
                pool.Add(item);
                counts[item]++;
            }
        }

        // Добивка
        while (pool.Count < targetCount)
        {
            var item = GetWeightedRandom(items, counts);
            pool.Add(item);
            counts[item]++;
        }

        return pool;
    }

    private ItemData GetWeightedRandom(List<ItemData> items, Dictionary<ItemData, int> counts)
    {
        float totalWeight = 0f;
        Dictionary<ItemData, float> weights = new Dictionary<ItemData, float>();

        foreach (var item in items)
        {
            float weight = item.baseWeight;

            float modifier = 1f - (counts[item] / (float)Mathf.Max(1, item.maxCount));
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
}