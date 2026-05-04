using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RoomPlacer
{
    public List<RoomData> placedRooms = new List<RoomData>();
    public List<(RoomData, RoomData)> roomPairsToConnect = new List<(RoomData, RoomData)>();
    public HashSet<Vector2Int> occupiedTiles = new HashSet<Vector2Int>();

    public int mainBranchCount = 7;
    public int branchCount = 3;
    public int branchLength = 3;
    public int microBranchesCount = 2;
    public int microBranchLength = 2;

    public int subZoneMainCount = 4;
    public int subZoneBranchCount = 3;
    public int subZoneBranchLength = 2;

    int roomCountBeforeSubZone;

    int roomCountMainZone;
    int roomCountSubZone;

    public int roomsForWorkbench = 5;

    int workbenchPlace = 0;
    int currentZoneRooms = 0;
    bool canPlaceInteractive = true;
    bool canPlaceWorkbench = true;
    int workbenchCount;
    int currentWorkbenchCount;
    int workbenchZoneCount;
    int currentWorkbenchZoneCount;

    List<RoomDataHolder> zonePrefabs;
    List<RoomDataHolder> availableRoomPrefabs;
    List<RoomDataHolder> availableRoomNonePrefabs;
    List<RoomDataHolder> availableRoomQuotaPrefabs;
    List<RoomDataHolder> availableRoomWorkbenchPrefabs;
    List<RoomDataHolder> availableRoomInteractivePrefabs;
    List<RoomDataHolder> zoneWorkbenchPrefabs;
    List<RoomDataHolder> zoneNonePrefabs;

    public List<RoomData> subZoneCandidates = new List<RoomData>();

    public void GenerateLayout(List<RoomDataHolder> allRoomPrefabs)
    {
        placedRooms.Clear();
        roomPairsToConnect.Clear();
        occupiedTiles.Clear();

        roomCountMainZone = mainBranchCount + branchCount * branchLength + microBranchesCount * microBranchLength - 1;
        workbenchCount = (roomCountMainZone - (roomCountMainZone % roomsForWorkbench)) / roomsForWorkbench;
        roomCountSubZone = subZoneMainCount + subZoneBranchCount * subZoneBranchLength;
        workbenchZoneCount = (roomCountSubZone - (roomCountSubZone % roomsForWorkbench)) / roomsForWorkbench;

        availableRoomPrefabs = allRoomPrefabs.Where(p => p.ZoneType == RoomZoneType.Base).ToList();

        Debug.Log("=== НАЧАЛО ГЕНЕРАЦИИ ЛАЙАУТА ===");

        availableRoomNonePrefabs = availableRoomPrefabs.Where(p => p.Interactive == RoomInteractiveType.None).ToList();
        availableRoomQuotaPrefabs = availableRoomPrefabs.Where(p => p.Interactive == RoomInteractiveType.QuotaTerminal).ToList();
        availableRoomWorkbenchPrefabs = availableRoomPrefabs.Where(p => p.Interactive == RoomInteractiveType.Workbench).ToList(); 

        var startRoom = CreateRandomRoom(Vector2Int.zero, availableRoomQuotaPrefabs);
        placedRooms.Add(startRoom);
        MarkOccupied(startRoom);
        Debug.Log($"Создана стартовая комната в {startRoom.WorldPosition}");

        RoomData previousRoom = startRoom;

        for (int i = 0; i < mainBranchCount - 1; i++)
        {
            if (workbenchPlace == roomsForWorkbench)
            {
                workbenchPlace = 1;
                canPlaceWorkbench = true;
            }
            else
            {
                workbenchPlace++;
            }
            Debug.Log($"Попытка разместить комнату {i + 1} основной ветки...");

            RoomData newRoom;

            if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace && canPlaceWorkbench && currentWorkbenchCount < workbenchCount)
            {
                newRoom = PlaceRoomNearby(previousRoom, availableRoomWorkbenchPrefabs);
                currentWorkbenchCount++;
                canPlaceWorkbench = false;
            }
            else
            {
                newRoom = PlaceRoomNearby(previousRoom, availableRoomNonePrefabs);
            }

            if (newRoom != null)
            {
                placedRooms.Add(newRoom);
                MarkOccupied(newRoom);
                roomPairsToConnect.Add((previousRoom, newRoom));
                Debug.Log($"✓ Размещена комната {i + 1} в {newRoom.WorldPosition}");
                previousRoom = newRoom;
            }
            else
            {
                Debug.LogWarning($"✗ Не удалось разместить комнату {i + 1} в основной ветке");
                break;
            }
        }

        if (placedRooms.Count >= 3)
        {
            Debug.Log($"=== НАЧАЛО ВЕТВЛЕНИЯ ===");

            List<RoomData> branchCandidates = new List<RoomData>();
            foreach (var room in placedRooms)
            {
                int connections = CountConnections(room);
                if (connections == 2) // Подходят
                    branchCandidates.Add(room);
            }

            if (branchCandidates.Count == 0)
            {
                Debug.LogWarning("Нет подходящих комнат для ветвления");
            }
            else
            {
                Shuffle(branchCandidates);

                int createdBranches = 0;
                int attempts = 0;

                while (createdBranches < branchCount && attempts < branchCandidates.Count * 2)
                {
                    RoomData branchRoot = branchCandidates[attempts % branchCandidates.Count];

                    // Пытаемся создать основную ветку
                    if (TryCreateMainBranch(branchRoot, availableRoomNonePrefabs, out int roomsCreated))
                    {
                        createdBranches++;
                        Debug.Log($"✓ Основная ветка #{createdBranches} от {branchRoot.WorldPosition}, создано комнат: {roomsCreated}");
                    }

                    attempts++;
                }

                Debug.Log($"Создано основных веток: {createdBranches}/{branchCount}");
            }
        }

        CreateMicroBranches(availableRoomNonePrefabs);

        roomCountBeforeSubZone = placedRooms.Count;

        CreateSubZone(allRoomPrefabs);
        CreateSubZone1(allRoomPrefabs);

        Debug.Log($"=== ГЕНЕРАЦИЯ ЗАВЕРШЕНА ===");
        Debug.Log($"Всего комнат: {placedRooms.Count}");
        Debug.Log($"Основных соединений: {roomPairsToConnect.Count}");
        Debug.Log($"Занято тайлов: {occupiedTiles.Count}");

        // Выводим позиции всех комнат для отладки
        for (int i = 0; i < placedRooms.Count; i++)
        {
            Debug.Log($"Комната {i}: {placedRooms[i].WorldPosition}, размер: {GetRoomBounds(placedRooms[i]).size}");
        }
    }

    private bool TryCreateMainBranch(RoomData startRoom, List<RoomDataHolder> prefabs, out int roomsCreated)
    {
        roomsCreated = 0;
        RoomData currentRoom = startRoom;

        for (int depth = 0; depth < branchLength; depth++)
        {
            if (workbenchPlace == roomsForWorkbench)
            {
                workbenchPlace = 1;
                canPlaceWorkbench = true;
            }
            else
            {
                workbenchPlace++;
            }


            RoomData nextRoom;

            if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace && canPlaceWorkbench && currentWorkbenchCount < workbenchCount)
            {
                nextRoom = PlaceRoomNearby(currentRoom, availableRoomWorkbenchPrefabs);
                currentWorkbenchCount++;
                canPlaceWorkbench = false;
            }
            else
            {
                nextRoom = PlaceRoomNearby(currentRoom, availableRoomNonePrefabs);
            }

            if (nextRoom == null)
            {
                // Не смогли разместить следующую комнату
                if (depth == 0)
                {
                    Debug.Log($"✗ Основная ветка: не удалось разместить первую комнату от {startRoom.WorldPosition}");
                    return false; // Не создали ни одной комнаты
                }
                else
                {
                    Debug.Log($"⚠ Основная ветка: создана частичная ветка ({roomsCreated}/{branchLength} комнат)");
                    break; // Создали частичную ветку
                }
            }

            placedRooms.Add(nextRoom);
            MarkOccupied(nextRoom);
            roomPairsToConnect.Add((currentRoom, nextRoom));
            roomsCreated++;

            currentRoom = nextRoom;
        }

        return roomsCreated > 0;
    }

    private void CreateMicroBranches(List<RoomDataHolder> availableRoomPrefabs)
    {
        if (microBranchesCount <= 0 || microBranchLength <= 0) return;

        Debug.Log($"=== СОЗДАНИЕ МИКРО-РАЗВИЛОК (длина: {microBranchLength}) ===");

        // Находим комнаты для развилок (с 2 соединениями)
        List<RoomData> forkCandidates = new List<RoomData>();
        foreach (var room in placedRooms)
        {
            int connections = CountConnections(room);
            if (connections == 2)
                forkCandidates.Add(room);
        }

        if (forkCandidates.Count == 0)
        {
            Debug.LogWarning("Нет подходящих комнат для микро-развилок");
            return;
        }

        Shuffle(forkCandidates);

        int createdBranches = 0;
        int attempts = 0;

        while (createdBranches < microBranchesCount && attempts < forkCandidates.Count * 2)
        {
            RoomData sourceRoom = forkCandidates[attempts % forkCandidates.Count];

            // Пытаемся создать микро-развилку заданной длины
            if (TryCreateMicroBranch(sourceRoom, availableRoomPrefabs, out int roomsCreated))
            {
                createdBranches++;
                Debug.Log($"✓ Микро-развилка #{createdBranches} от {sourceRoom.WorldPosition}, создано комнат: {roomsCreated}");
            }

            attempts++;
        }

        Debug.Log($"Создано микро-развилок: {createdBranches}/{microBranchesCount}");
    }

    private bool TryCreateMicroBranch(RoomData startRoom, List<RoomDataHolder> prefabs, out int roomsCreated)
    {
        roomsCreated = 0;
        RoomData currentRoom = startRoom;

        for (int depth = 0; depth < microBranchLength; depth++)
        {
            if (workbenchPlace == roomsForWorkbench)
            {
                workbenchPlace = 1;
                canPlaceWorkbench = true;
            }
            else
            {
                workbenchPlace++;
            }

            RoomData nextRoom;

            if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace && canPlaceWorkbench && currentWorkbenchCount < workbenchCount)
            {
                nextRoom = PlaceRoomNearby(currentRoom, availableRoomWorkbenchPrefabs);
                currentWorkbenchCount++;
                canPlaceWorkbench = false;
            }
            else
            {
                nextRoom = PlaceRoomNearby(currentRoom, availableRoomNonePrefabs);
            }

            if (nextRoom == null)
            {
                // Не смогли разместить следующую комнату
                if (depth == 0)
                    return false; // Не создали ни одной комнаты
                else
                    break; // Создали частичную ветку
            }

            placedRooms.Add(nextRoom);
            MarkOccupied(nextRoom);
            roomPairsToConnect.Add((currentRoom, nextRoom));
            roomsCreated++;

            currentRoom = nextRoom;
        }

        return roomsCreated > 0;
    }

    private int CountConnections(RoomData room)
    {
        int count = 0;
        foreach (var pair in roomPairsToConnect)
        {
            if (pair.Item1 == room || pair.Item2 == room)
                count++;
        }
        return count;
    }

    private void CreateSubZone(List<RoomDataHolder> allRoomPrefabs)
    {
        if (subZoneMainCount <= 0) return;

        Debug.Log($"=== СОЗДАНИЕ ПОД-ЗОНЫ {RoomZoneType.Med} ===");

        zonePrefabs = allRoomPrefabs.Where(p => p.ZoneType == RoomZoneType.Med).ToList();
        zoneNonePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.None).ToList();
        zoneWorkbenchPrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.Workbench).ToList();
        availableRoomInteractivePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.Capsule).ToList();

        if (zonePrefabs.Count == 0)
        {
            Debug.LogError($"Нет префабов для под-зоны {RoomZoneType.Med}");
            return;
        }

        // 5.1. Находим комнату для соединения с под-зоной
        RoomData connectionRoom = FindConnectionRoomForSubZone();
        if (connectionRoom == null)
        {
            Debug.LogWarning("Не нашлось комнаты для соединения с под-зоной");
            return;
        }

        Debug.Log($"Выбрана комната {connectionRoom.WorldPosition} для соединения с под-зоной");

        // 5.2. Создаем стартовую комнату под-зоны
        currentWorkbenchZoneCount = 0;
        RoomData subZoneStartRoom = CreateSubZoneStartRoom(connectionRoom, zonePrefabs);
        if (subZoneStartRoom == null)
        {
            Debug.LogWarning("Не удалось создать стартовую комнату под-зоны");
            return;
        }

        placedRooms.Add(subZoneStartRoom);
        MarkOccupied(subZoneStartRoom);
        roomPairsToConnect.Add((connectionRoom, subZoneStartRoom));

        Debug.Log($"Создана стартовая комната под-зоны в {subZoneStartRoom.WorldPosition}");

        // 5.3. Основной костяк под-зоны
        currentZoneRooms = 0;
        canPlaceInteractive = true;
        GenerateSubZoneMainBranch(subZoneStartRoom, zonePrefabs);

        // 5.4. Ветки под-зоны
        GenerateSubZoneBranches(zonePrefabs, true);

        Debug.Log($"Под-зона создана: {CountSubZoneRooms()} комнат");
    }

    private void CreateSubZone1(List<RoomDataHolder> allRoomPrefabs)
    {
        if (subZoneMainCount <= 0) return;

        Debug.Log($"=== СОЗДАНИЕ ПОД-ЗОНЫ {RoomZoneType.Electro} ===");

        zonePrefabs = allRoomPrefabs.Where(p => p.ZoneType == RoomZoneType.Electro).ToList();
        zoneNonePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.None).ToList();
        zoneWorkbenchPrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.Workbench).ToList();
        availableRoomInteractivePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.LightSwitch).ToList();

        if (zonePrefabs.Count == 0)
        {
            Debug.LogError($"Нет префабов для под-зоны {RoomZoneType.Electro}");
            return;
        }

        // 5.1. Находим комнату для соединения с под-зоной
        RoomData connectionRoom = FindConnectionRoomForSubZone();
        if (connectionRoom == null)
        {
            Debug.LogWarning("Не нашлось комнаты для соединения с под-зоной");
            return;
        }

        Debug.Log($"Выбрана комната {connectionRoom.WorldPosition} для соединения с под-зоной");

        // 5.2. Создаем стартовую комнату под-зоны
        currentWorkbenchZoneCount = 0;
        RoomData subZoneStartRoom = CreateSubZoneStartRoom(connectionRoom, zonePrefabs);
        if (subZoneStartRoom == null)
        {
            Debug.LogWarning("Не удалось создать стартовую комнату под-зоны");
            return;
        }

        placedRooms.Add(subZoneStartRoom);
        MarkOccupied(subZoneStartRoom);
        roomPairsToConnect.Add((connectionRoom, subZoneStartRoom));

        Debug.Log($"Создана стартовая комната под-зоны в {subZoneStartRoom.WorldPosition}");

        // 5.3. Основной костяк под-зоны
        currentZoneRooms = 0;
        canPlaceInteractive = true;
        GenerateSubZoneMainBranch(subZoneStartRoom, zonePrefabs);

        // 5.4. Ветки под-зоны
        GenerateSubZoneBranches(zonePrefabs, false);

        Debug.Log($"Под-зона создана: {CountSubZoneRooms()} комнат");
    }

    // 5.1. Найти комнату для соединения
    private RoomData FindConnectionRoomForSubZone()
    {
        if (subZoneCandidates.Count == 0)
        {
            foreach (var room in placedRooms)
            {
                int connections = CountConnections(room);
                if (connections == 1 || connections == 2)
                {
                    subZoneCandidates.Add(room);
                }
            }
            Shuffle(subZoneCandidates);
        }

        for (int i = 0; i < subZoneCandidates.Count; i++)
        {
            RoomData candidate = subZoneCandidates[i];
            RoomData testStartRoom = PlaceRoomNearby(candidate, zonePrefabs);

            if (testStartRoom != null)
            {
                // Удаляем использованную комнату из списка
                subZoneCandidates.RemoveAt(i);
                return candidate;
            }
        }

        return null;
    }

    private RoomData CreateSubZoneStartRoom(RoomData connectionRoom, List<RoomDataHolder> zonePrefabs)
    {
        workbenchPlace = 0;
        canPlaceWorkbench = true;
        if (workbenchPlace == roomsForWorkbench)
        {
            workbenchPlace = 1;
            canPlaceWorkbench = true;
        }
        else
        {
            workbenchPlace++;
        }

        RoomData startRoom;

        if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace && canPlaceWorkbench && currentWorkbenchZoneCount < workbenchZoneCount)
        {
            startRoom = PlaceRoomNearby(connectionRoom, zoneWorkbenchPrefabs);
            currentWorkbenchZoneCount++;
            canPlaceWorkbench = false;
        }
        else
        {
            startRoom = PlaceRoomNearby(connectionRoom, zoneNonePrefabs);
        }

        if (startRoom != null)
            return startRoom;

        // Если не получилось - пробуем с бОльшим расстоянием
        Debug.LogWarning($"Не удалось создать стартовую комнату рядом с {connectionRoom.WorldPosition}");

        // Пробуем все направления с расстояниями 2-4
        List<Direction> directions = new List<Direction> { Direction.North, Direction.South, Direction.East, Direction.West };
        Shuffle(directions);

        foreach (Direction dir in directions)
        {
            for (int distance = 2; distance <= 4; distance++)
            {
                Vector2Int tryPosition = CalculatePosition(connectionRoom, dir, distance);
                RoomData testRoom = CreateRandomRoom(tryPosition, zonePrefabs);

                if (testRoom != null && !WouldDirectlyCollide(testRoom))
                {
                    Debug.Log($"✓ Найдено место на расстоянии {distance} в направлении {dir}");
                    return testRoom;
                }
            }
        }

        return null;
    }

    // 5.3. Основной костяк под-зоны
    private void GenerateSubZoneMainBranch(RoomData startRoom, List<RoomDataHolder> zonePrefabs)
    {
        Debug.Log($"Создание основного костяка под-зоны ({subZoneMainCount} комнат)");

        RoomData previousRoom = startRoom;
        int created = 1;

        while (created < subZoneMainCount)
        {
            RoomData newRoom;

            currentZoneRooms++;
            if (Random.Range(1, roomCountSubZone) > roomCountSubZone - 2 - currentZoneRooms && canPlaceInteractive && workbenchPlace != 4)
            {
                newRoom = PlaceRoomNearby(previousRoom, availableRoomInteractivePrefabs);
                canPlaceInteractive = false;
                workbenchPlace++;
            }
            else
            {
                currentZoneRooms++;
                if (workbenchPlace == roomsForWorkbench)
                {
                    workbenchPlace = 1;
                    canPlaceWorkbench = true;
                }
                else
                {
                    workbenchPlace++;
                }

                if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace && canPlaceWorkbench && currentWorkbenchZoneCount < workbenchZoneCount)
                {
                    newRoom = PlaceRoomNearby(previousRoom, zoneWorkbenchPrefabs);
                    currentWorkbenchZoneCount++;
                    canPlaceWorkbench = false;
                }
                else
                {
                    newRoom = PlaceRoomNearby(previousRoom, zoneNonePrefabs);
                }
            }

            if (newRoom != null)
            {
                placedRooms.Add(newRoom);
                MarkOccupied(newRoom);
                roomPairsToConnect.Add((previousRoom, newRoom));
                created++;
                previousRoom = newRoom;
            }
            else
            {
                Debug.LogWarning($"Не удалось разместить комнату {created + 1} под-зоны");
                break;
            }
        }

        Debug.Log($"Создано комнат основного костяка под-зоны: {created}/{subZoneMainCount}");
    }

    private void GenerateSubZoneBranches(List<RoomDataHolder> zonePrefabs, bool isFirstZone = false)
    {
        if (subZoneBranchCount <= 0) return;

        Debug.Log($"Создание веток под-зоны ({subZoneBranchCount} веток)");

        // Определяем комнаты текущей под-зоны
        List<RoomData> currentZoneRooms;

        if (!isFirstZone)
        {
            int firstZoneCount = GetFirstZoneRoomCount();
            int secondZoneCount = GetSecondZoneRoomCount();

            currentZoneRooms = placedRooms
                .Skip(placedRooms.Count - secondZoneCount)
                .ToList();

            Debug.Log($"Вторая зона: {secondZoneCount} комнат, первая зона: {firstZoneCount} комнат");
        }
        else
        {
            // Для первой зоны берем комнаты первой под-зоны
            currentZoneRooms = placedRooms
                .Skip(placedRooms.Count - CountSubZoneRooms())
                .ToList();
        }

        // Кандидаты для ветвления - только из текущей под-зоны
        List<RoomData> branchCandidates = new List<RoomData>();
        foreach (var room in currentZoneRooms)
        {
            int connections = CountConnections(room);
            if (connections == 1 || connections == 2)
                branchCandidates.Add(room);
        }

        if (branchCandidates.Count == 0)
        {
            Debug.LogWarning("Нет подходящих комнат для ветвления в под-зоне");
            return;
        }

        Shuffle(branchCandidates);

        int createdBranches = 0;
        int attempts = 0;

        while (createdBranches < subZoneBranchCount && attempts < branchCandidates.Count * 2)
        {
            RoomData branchRoot = branchCandidates[attempts % branchCandidates.Count];

            if (TryCreateSubZoneBranch(branchRoot, zonePrefabs, out int roomsCreated))
            {
                createdBranches++;
                Debug.Log($"✓ Ветка под-зоны #{createdBranches}, создано комнат: {roomsCreated}");
            }

            attempts++;
        }

        Debug.Log($"Создано веток под-зоны: {createdBranches}/{subZoneBranchCount}");
    }

    private bool TryCreateSubZoneBranch(RoomData startRoom, List<RoomDataHolder> prefabs, out int roomsCreated)
    {
        roomsCreated = 0;
        RoomData currentRoom = startRoom;

        for (int depth = 0; depth < subZoneBranchLength; depth++)
        {
            RoomData nextRoom;

            currentZoneRooms++;
            if (Random.Range(1, roomCountSubZone) > roomCountSubZone - 2 - currentZoneRooms && canPlaceInteractive)
            {
                nextRoom = PlaceRoomNearby(currentRoom, availableRoomInteractivePrefabs);
                canPlaceInteractive = false;
                workbenchPlace++;
            }
            else
            {
                if (workbenchPlace == roomsForWorkbench)
                {
                    workbenchPlace = 1;
                    canPlaceWorkbench = true;
                }
                else
                {
                    workbenchPlace++;
                }

                if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace && canPlaceWorkbench && currentWorkbenchZoneCount < workbenchZoneCount)
                {
                    nextRoom = PlaceRoomNearby(currentRoom, zoneWorkbenchPrefabs);
                    currentWorkbenchZoneCount++;
                    canPlaceWorkbench = false;
                }
                else
                {
                    nextRoom = PlaceRoomNearby(currentRoom, zoneNonePrefabs);
                }
            }

            if (nextRoom == null)
            {
                if (depth == 0) return false;
                else break;
            }

            placedRooms.Add(nextRoom);
            MarkOccupied(nextRoom);
            roomPairsToConnect.Add((currentRoom, nextRoom));
            roomsCreated++;
            currentRoom = nextRoom;
        }

        return roomsCreated > 0;
    }

    private int CountSubZoneRooms()
    {
        return placedRooms.Count - roomCountBeforeSubZone;
    }

    private int GetFirstZoneRoomCount()
    {
        return placedRooms.Count - roomCountBeforeSubZone - GetSecondZoneRoomCount();
    }

    private int GetSecondZoneRoomCount()
    {
        return placedRooms.Count(r => r.ZoneType == RoomZoneType.Electro);
    }

    private RoomData CreateRandomRoom(Vector2Int position, List<RoomDataHolder> prefabs)
    {
        if (prefabs.Count == 0) return null;

        RoomDataHolder prefab = prefabs[Random.Range(0, prefabs.Count)];
        RoomData room = prefab.GetRoomData(position);
        room.PrefabSource = prefab;

        return room;
    }

    private RoomData PlaceRoomNearby(RoomData anchorRoom, List<RoomDataHolder> prefabs)
    {
        List<Direction> directions = new List<Direction>
    {
        Direction.North, Direction.South, Direction.East, Direction.West
    };
        Shuffle(directions);

        // Собираем ВСЕ возможные варианты
        List<(RoomData room, int distance, Vector2Int position)> possibleRooms = new List<(RoomData, int, Vector2Int)>();

        foreach (Direction dir in directions)
        {
            for (int distance = 1; distance <= 2; distance++)
            {
                Vector2Int tryPosition = CalculatePosition(anchorRoom, dir, distance);

                RoomData testRoom = CreateRandomRoom(tryPosition, prefabs);
                if (testRoom == null) continue;

                if (!WouldDirectlyCollide(testRoom))
                {
                    possibleRooms.Add((testRoom, distance, tryPosition));
                }
            }
        }

        if (possibleRooms.Count == 0)
            return null;

        return possibleRooms[Random.Range(0, possibleRooms.Count)].room;
    }

    private bool WouldDirectlyCollide(RoomData newRoom)
{
    BoundsInt newBounds = GetRoomBounds(newRoom);
    
    foreach (var existingRoom in placedRooms)
    {
        BoundsInt existingBounds = GetRoomBounds(existingRoom);
        
        // Прямое пересечение (без расширения границ)
        if (BoundsIntersect(newBounds, existingBounds))
        {
            return true;
        }
    }
    
    return false;
}

    private Vector2Int CalculatePosition(RoomData anchorRoom, Direction direction, int minDistance)
    {
        BoundsInt anchorBounds = GetRoomBounds(anchorRoom);

        return direction switch
        {
            Direction.North => new Vector2Int(
                anchorRoom.WorldPosition.x,
                anchorBounds.yMax + minDistance
            ),
            Direction.South => new Vector2Int(
                anchorRoom.WorldPosition.x,
                anchorBounds.yMin - minDistance - GetRoomHeight(anchorRoom)
            ),
            Direction.East => new Vector2Int(
                anchorBounds.xMax + minDistance,
                anchorRoom.WorldPosition.y
            ),
            Direction.West => new Vector2Int(
                anchorBounds.xMin - minDistance - GetRoomWidth(anchorRoom),
                anchorRoom.WorldPosition.y
            ),
            _ => anchorRoom.WorldPosition
        };
    }

    private bool BoundsIntersect(BoundsInt a, BoundsInt b)
    {
        return !(a.xMin > b.xMax || a.xMax < b.xMin ||
                 a.yMin > b.yMax || a.yMax < b.yMin);
    }

    private void MarkOccupied(RoomData room)
    {
        foreach (var tile in room.OccupiedTiles)
        {
            occupiedTiles.Add(tile + room.WorldPosition);
        }

        // НОВОЕ: регистрируем связи между тайлами внутри комнаты
        GridManager.RegisterRoomConnections(room);
    }

    private BoundsInt GetRoomBounds(RoomData room)
    {
        if (room.OccupiedTiles.Count == 0)
            return new BoundsInt(room.WorldPosition.x, room.WorldPosition.y, 0, 1, 1, 1);

        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        foreach (var tile in room.OccupiedTiles)
        {
            minX = Mathf.Min(minX, tile.x);
            maxX = Mathf.Max(maxX, tile.x);
            minY = Mathf.Min(minY, tile.y);
            maxY = Mathf.Max(maxY, tile.y);
        }

        return new BoundsInt(
            room.WorldPosition.x + minX,
            room.WorldPosition.y + minY,
            0,
            maxX - minX + 1,
            maxY - minY + 1,
            1
        );
    }

    private int GetRoomWidth(RoomData room)
    {
        var bounds = GetRoomBounds(room);
        return bounds.size.x;
    }

    private int GetRoomHeight(RoomData room)
    {
        var bounds = GetRoomBounds(room);
        return bounds.size.y;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = Random.Range(i, list.Count);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
}