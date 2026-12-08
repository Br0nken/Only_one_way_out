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
        roomCountSubZone = subZoneMainCount + subZoneBranchCount * subZoneBranchLength + 1;
        workbenchZoneCount = (roomCountSubZone - (roomCountSubZone % roomsForWorkbench)) / roomsForWorkbench;

        availableRoomPrefabs = allRoomPrefabs.Where(p => p.ZoneType == RoomZoneType.Base).ToList();

        LevelGenLog.Log("=== НАЧАЛО ГЕНЕРАЦИИ ЛАЙАУТА ===");

        availableRoomNonePrefabs = availableRoomPrefabs.Where(p => p.Interactive == RoomInteractiveType.None).ToList();
        availableRoomQuotaPrefabs = availableRoomPrefabs.Where(p => p.Interactive == RoomInteractiveType.QuotaTerminal).ToList();
        availableRoomWorkbenchPrefabs = availableRoomPrefabs.Where(p => p.Interactive == RoomInteractiveType.Workbench).ToList();

        var startRoom = CreateRandomRoom(Vector2Int.zero, availableRoomQuotaPrefabs);
        placedRooms.Add(startRoom);
        MarkOccupied(startRoom);
        LevelGenLog.Log($"Создана стартовая комната в {startRoom.WorldPosition}");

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

            LevelGenLog.Log($"Попытка разместить комнату {i + 1} основной ветки...");

            RoomData newRoom = TryPlaceWorkbenchOrNormal(previousRoom, availableRoomWorkbenchPrefabs, availableRoomNonePrefabs,
                ref currentWorkbenchCount, ref canPlaceWorkbench, workbenchCount);

            if (newRoom != null)
            {
                placedRooms.Add(newRoom);
                MarkOccupied(newRoom);
                roomPairsToConnect.Add((previousRoom, newRoom));
                LevelGenLog.Log($"✓ Размещена комната {i + 1} в {newRoom.WorldPosition}");
                previousRoom = newRoom;
            }
            else
            {
                LevelGenLog.Warn($"✗ Не удалось разместить комнату {i + 1} в основной ветке");
                break;
            }
        }

        if (placedRooms.Count >= 3)
        {
            LevelGenLog.Log($"=== НАЧАЛО ВЕТВЛЕНИЯ ===");

            List<RoomData> branchCandidates = new List<RoomData>();
            foreach (var room in placedRooms)
            {
                int connections = CountConnections(room);
                if (connections == 2)
                    branchCandidates.Add(room);
            }

            if (branchCandidates.Count == 0)
            {
                LevelGenLog.Warn("Нет подходящих комнат для ветвления");
            }
            else
            {
                Shuffle(branchCandidates);

                int createdBranches = 0;
                int attempts = 0;

                while (createdBranches < branchCount && attempts < branchCandidates.Count * 2)
                {
                    RoomData branchRoot = branchCandidates[attempts % branchCandidates.Count];

                    if (TryCreateMainBranch(branchRoot, out int roomsCreated))
                    {
                        createdBranches++;
                        LevelGenLog.Log($"✓ Основная ветка #{createdBranches} от {branchRoot.WorldPosition}, создано комнат: {roomsCreated}");
                    }

                    attempts++;
                }

                LevelGenLog.Log($"Создано основных веток: {createdBranches}/{branchCount}");
            }
        }

        CreateMicroBranches();

        roomCountBeforeSubZone = placedRooms.Count;

        CreateSubZone(allRoomPrefabs);
        CreateSubZone1(allRoomPrefabs);

#if LEVELGEN_LOGS
        int totalWorkbenches = placedRooms.Count(r => r.Interactive == RoomInteractiveType.Workbench);
        int baseWorkbenches = placedRooms.Count(r => r.Interactive == RoomInteractiveType.Workbench && r.ZoneType == RoomZoneType.Base);
        int medWorkbenches = placedRooms.Count(r => r.Interactive == RoomInteractiveType.Workbench && r.ZoneType == RoomZoneType.Med);
        int electroWorkbenches = placedRooms.Count(r => r.Interactive == RoomInteractiveType.Workbench && r.ZoneType == RoomZoneType.Electro);

        LevelGenLog.Log($"=== СТАТИСТИКА ВЕРСТАКОВ ===");
        LevelGenLog.Log($"Всего верстаков: {totalWorkbenches} (цель: {workbenchCount + workbenchZoneCount * 2})");
        LevelGenLog.Log($"  Основная зона: {baseWorkbenches} / цель: {workbenchCount}");
        LevelGenLog.Log($"  Med зона: {medWorkbenches} / цель: {workbenchZoneCount}");
        LevelGenLog.Log($"  Electro зона: {electroWorkbenches} / цель: {workbenchZoneCount}");

        LevelGenLog.Log($"=== ГЕНЕРАЦИЯ ЗАВЕРШЕНА ===");
        LevelGenLog.Log($"Всего комнат: {placedRooms.Count}");
        LevelGenLog.Log($"Основных соединений: {roomPairsToConnect.Count}");
        LevelGenLog.Log($"Занято тайлов: {occupiedTiles.Count}");

        for (int i = 0; i < placedRooms.Count; i++)
        {
            LevelGenLog.Log($"Комната {i}: {placedRooms[i].WorldPosition}, размер: {GetRoomBounds(placedRooms[i]).size}");
        }
#endif
    }

    // Вспомогательный метод: пытается поставить верстак, если нет — обычную комнату
    private RoomData TryPlaceWorkbenchOrNormal(RoomData anchorRoom,
        List<RoomDataHolder> workbenchPrefabs, List<RoomDataHolder> normalPrefabs,
        ref int currentCount, ref bool canPlace, int maxCount)
    {
        if (Random.Range(1, roomsForWorkbench + 1) > roomsForWorkbench - workbenchPlace
            && canPlace && currentCount < maxCount)
        {
            RoomData room = PlaceRoomNearby(anchorRoom, workbenchPrefabs);
            if (room != null)
            {
                currentCount++;
                canPlace = false;
                LevelGenLog.Log($"✅ Верстак размещён в {room.WorldPosition}");
                return room;
            }
        }

        return PlaceRoomNearby(anchorRoom, normalPrefabs);
    }

    private bool TryCreateMainBranch(RoomData startRoom, out int roomsCreated)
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

            RoomData nextRoom = TryPlaceWorkbenchOrNormal(currentRoom, availableRoomWorkbenchPrefabs, availableRoomNonePrefabs,
                ref currentWorkbenchCount, ref canPlaceWorkbench, workbenchCount);

            if (nextRoom == null)
            {
                if (depth == 0)
                {
                    LevelGenLog.Log($"✗ Основная ветка: не удалось разместить первую комнату от {startRoom.WorldPosition}");
                    return false;
                }
                else
                {
                    LevelGenLog.Log($"⚠ Основная ветка: создана частичная ветка ({roomsCreated}/{branchLength} комнат)");
                    break;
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

    private void CreateMicroBranches()
    {
        if (microBranchesCount <= 0 || microBranchLength <= 0) return;

        LevelGenLog.Log($"=== СОЗДАНИЕ МИКРО-РАЗВИЛОК (длина: {microBranchLength}) ===");

        List<RoomData> forkCandidates = new List<RoomData>();
        foreach (var room in placedRooms)
        {
            int connections = CountConnections(room);
            if (connections == 2)
                forkCandidates.Add(room);
        }

        if (forkCandidates.Count == 0)
        {
            LevelGenLog.Warn("Нет подходящих комнат для микро-развилок");
            return;
        }

        Shuffle(forkCandidates);

        int createdBranches = 0;
        int attempts = 0;

        while (createdBranches < microBranchesCount && attempts < forkCandidates.Count * 2)
        {
            RoomData sourceRoom = forkCandidates[attempts % forkCandidates.Count];

            if (TryCreateMicroBranch(sourceRoom, out int roomsCreated))
            {
                createdBranches++;
                LevelGenLog.Log($"✓ Микро-развилка #{createdBranches} от {sourceRoom.WorldPosition}, создано комнат: {roomsCreated}");
            }

            attempts++;
        }

        LevelGenLog.Log($"Создано микро-развилок: {createdBranches}/{microBranchesCount}");
    }

    private bool TryCreateMicroBranch(RoomData startRoom, out int roomsCreated)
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

            RoomData nextRoom = TryPlaceWorkbenchOrNormal(currentRoom, availableRoomWorkbenchPrefabs, availableRoomNonePrefabs,
                ref currentWorkbenchCount, ref canPlaceWorkbench, workbenchCount);

            if (nextRoom == null)
            {
                if (depth == 0)
                    return false;
                else
                    break;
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

        LevelGenLog.Log($"=== СОЗДАНИЕ ПОД-ЗОНЫ {RoomZoneType.Med} ===");

        zonePrefabs = allRoomPrefabs.Where(p => p.ZoneType == RoomZoneType.Med).ToList();
        zoneNonePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.None).ToList();
        zoneWorkbenchPrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.Workbench).ToList();
        availableRoomInteractivePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.Capsule).ToList();

        if (zonePrefabs.Count == 0)
        {
            Debug.LogError($"Нет префабов для под-зоны {RoomZoneType.Med}");
            return;
        }

        RoomData connectionRoom = FindConnectionRoomForSubZone(zonePrefabs);
        if (connectionRoom == null)
        {
            LevelGenLog.Warn("Не нашлось комнаты для соединения с под-зоной");
            return;
        }

        LevelGenLog.Log($"Выбрана комната {connectionRoom.WorldPosition} для соединения с под-зоной");

        currentWorkbenchZoneCount = 0;
        RoomData subZoneStartRoom = CreateSubZoneStartRoom(connectionRoom, zonePrefabs, zoneWorkbenchPrefabs, zoneNonePrefabs);
        if (subZoneStartRoom == null)
        {
            LevelGenLog.Warn("Не удалось создать стартовую комнату под-зоны");
            return;
        }

        placedRooms.Add(subZoneStartRoom);
        MarkOccupied(subZoneStartRoom);
        roomPairsToConnect.Add((connectionRoom, subZoneStartRoom));

        LevelGenLog.Log($"Создана стартовая комната под-зоны в {subZoneStartRoom.WorldPosition}");

        currentZoneRooms = 0;
        canPlaceInteractive = true;
        GenerateSubZoneMainBranch(subZoneStartRoom, zoneNonePrefabs, zoneWorkbenchPrefabs, availableRoomInteractivePrefabs);

        GenerateSubZoneBranches(zoneNonePrefabs, zoneWorkbenchPrefabs, availableRoomInteractivePrefabs, true);

        AddTerminalToZone(zonePrefabs);

        LevelGenLog.Log($"Под-зона Med создана: {CountSubZoneRooms()} комнат");
    }

    private void CreateSubZone1(List<RoomDataHolder> allRoomPrefabs)
    {
        if (subZoneMainCount <= 0) return;

        LevelGenLog.Log($"=== СОЗДАНИЕ ПОД-ЗОНЫ {RoomZoneType.Electro} ===");

        zonePrefabs = allRoomPrefabs.Where(p => p.ZoneType == RoomZoneType.Electro).ToList();
        zoneNonePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.None).ToList();
        zoneWorkbenchPrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.Workbench).ToList();
        availableRoomInteractivePrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.LightSwitch).ToList();

        if (zonePrefabs.Count == 0)
        {
            Debug.LogError($"Нет префабов для под-зоны {RoomZoneType.Electro}");
            return;
        }

        RoomData connectionRoom = FindConnectionRoomForSubZone(zonePrefabs);
        if (connectionRoom == null)
        {
            LevelGenLog.Warn("Не нашлось комнаты для соединения с под-зоной Electro");
            return;
        }

        LevelGenLog.Log($"Выбрана комната {connectionRoom.WorldPosition} для соединения с под-зоной Electro");

        currentWorkbenchZoneCount = 0;
        RoomData subZoneStartRoom = CreateSubZoneStartRoom(connectionRoom, zonePrefabs, zoneWorkbenchPrefabs, zoneNonePrefabs);
        if (subZoneStartRoom == null)
        {
            LevelGenLog.Warn("Не удалось создать стартовую комнату под-зоны Electro");
            return;
        }

        placedRooms.Add(subZoneStartRoom);
        MarkOccupied(subZoneStartRoom);
        roomPairsToConnect.Add((connectionRoom, subZoneStartRoom));

        LevelGenLog.Log($"Создана стартовая комната под-зоны Electro в {subZoneStartRoom.WorldPosition}");

        currentZoneRooms = 0;
        canPlaceInteractive = true;
        GenerateSubZoneMainBranch(subZoneStartRoom, zoneNonePrefabs, zoneWorkbenchPrefabs, availableRoomInteractivePrefabs);

        GenerateSubZoneBranches(zoneNonePrefabs, zoneWorkbenchPrefabs, availableRoomInteractivePrefabs, false);
        AddTerminalToZone(zonePrefabs);

        LevelGenLog.Log($"Под-зона Electro создана: {CountSubZoneRooms()} комнат");
    }

    private void AddTerminalToZone(List<RoomDataHolder> zonePrefabs)
    {
        var terminalPrefabs = zonePrefabs.Where(p => p.Interactive == RoomInteractiveType.QuotaTerminal).ToList();
        if (terminalPrefabs.Count == 0)
        {
            LevelGenLog.Warn($"Нет префабов терминалов для зоны {zonePrefabs[0].ZoneType}");
            return;
        }

        // Ищем комнату для привязки (с 1-2 соединениями)
        var zoneRooms = placedRooms.Where(r => r.ZoneType == zonePrefabs[0].ZoneType).ToList();
        var candidates = zoneRooms.Where(r => CountConnections(r) <= 2).ToList();
        if (candidates.Count == 0) candidates = zoneRooms;

        Shuffle(candidates);

        foreach (var anchor in candidates)
        {
            RoomData terminalRoom = PlaceRoomNearby(anchor, terminalPrefabs);
            if (terminalRoom != null)
            {
                placedRooms.Add(terminalRoom);
                MarkOccupied(terminalRoom);
                roomPairsToConnect.Add((anchor, terminalRoom));
                LevelGenLog.Log($"✓ Терминал добавлен в {terminalRoom.WorldPosition} (зона {terminalRoom.ZoneType})");
                return;
            }
        }

        LevelGenLog.Warn($"Не удалось добавить терминал в зону {zonePrefabs[0].ZoneType}");
    }

    private RoomData FindConnectionRoomForSubZone(List<RoomDataHolder> targetZonePrefabs)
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
            RoomData testStartRoom = PlaceRoomNearby(candidate, targetZonePrefabs);

            if (testStartRoom != null)
            {
                subZoneCandidates.RemoveAt(i);
                return candidate;
            }
        }

        return null;
    }

    private RoomData CreateSubZoneStartRoom(RoomData connectionRoom, List<RoomDataHolder> allZonePrefabs,
        List<RoomDataHolder> workbenchPrefabs, List<RoomDataHolder> nonePrefabs)
    {
        workbenchPlace = 0;
        canPlaceWorkbench = true;
        workbenchPlace++;

        RoomData startRoom = TryPlaceWorkbenchOrNormal(connectionRoom, workbenchPrefabs, nonePrefabs,
            ref currentWorkbenchZoneCount, ref canPlaceWorkbench, workbenchZoneCount);

        if (startRoom != null)
            return startRoom;

        LevelGenLog.Warn($"Не удалось создать стартовую комнату рядом с {connectionRoom.WorldPosition}");

        List<Direction> directions = new List<Direction> { Direction.North, Direction.South, Direction.East, Direction.West };
        Shuffle(directions);

        foreach (Direction dir in directions)
        {
            for (int distance = 2; distance <= 4; distance++)
            {
                Vector2Int tryPosition = CalculatePosition(connectionRoom, dir, distance);
                RoomData testRoom = CreateRandomRoom(tryPosition, allZonePrefabs);

                if (testRoom != null && !WouldDirectlyCollide(testRoom))
                {
                    LevelGenLog.Log($"✓ Найдено место на расстоянии {distance} в направлении {dir}");
                    return testRoom;
                }
            }
        }

        return null;
    }

    private void GenerateSubZoneMainBranch(RoomData startRoom,
        List<RoomDataHolder> nonePrefabs, List<RoomDataHolder> workbenchPrefabs,
        List<RoomDataHolder> interactivePrefabs)
    {
        LevelGenLog.Log($"Создание основного костяка под-зоны ({subZoneMainCount} комнат)");

        RoomData previousRoom = startRoom;
        int created = 1;

        while (created < subZoneMainCount)
        {
            RoomData newRoom = null;

            currentZoneRooms++;
            if (Random.Range(1, roomCountSubZone) > roomCountSubZone - 2 - currentZoneRooms && canPlaceInteractive && workbenchPlace != 4)
            {
                newRoom = PlaceRoomNearby(previousRoom, interactivePrefabs);
                if (newRoom != null)
                {
                    canPlaceInteractive = false;
                    workbenchPlace++;
                }
            }

            if (newRoom == null)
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

                newRoom = TryPlaceWorkbenchOrNormal(previousRoom, workbenchPrefabs, nonePrefabs,
                    ref currentWorkbenchZoneCount, ref canPlaceWorkbench, workbenchZoneCount);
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
                LevelGenLog.Warn($"Не удалось разместить комнату {created + 1} под-зоны");
                break;
            }
        }

        LevelGenLog.Log($"Создано комнат основного костяка под-зоны: {created}/{subZoneMainCount}");
    }

    private void GenerateSubZoneBranches(List<RoomDataHolder> nonePrefabs, List<RoomDataHolder> workbenchPrefabs,
        List<RoomDataHolder> interactivePrefabs, bool isFirstZone = false)
    {
        if (subZoneBranchCount <= 0) return;

        LevelGenLog.Log($"Создание веток под-зоны ({subZoneBranchCount} веток)");

        List<RoomData> currentZoneRoomsList;

        if (!isFirstZone)
        {
            int secondZoneCount = GetSecondZoneRoomCount();
            currentZoneRoomsList = placedRooms
                .Skip(placedRooms.Count - secondZoneCount)
                .ToList();
        }
        else
        {
            currentZoneRoomsList = placedRooms
                .Skip(placedRooms.Count - CountSubZoneRooms())
                .ToList();
        }

        List<RoomData> branchCandidates = new List<RoomData>();
        foreach (var room in currentZoneRoomsList)
        {
            int connections = CountConnections(room);
            if (connections == 1 || connections == 2)
                branchCandidates.Add(room);
        }

        if (branchCandidates.Count == 0)
        {
            LevelGenLog.Warn("Нет подходящих комнат для ветвления в под-зоне");
            return;
        }

        Shuffle(branchCandidates);

        int createdBranches = 0;
        int attempts = 0;

        while (createdBranches < subZoneBranchCount && attempts < branchCandidates.Count * 2)
        {
            RoomData branchRoot = branchCandidates[attempts % branchCandidates.Count];

            if (TryCreateSubZoneBranch(branchRoot, nonePrefabs, workbenchPrefabs, interactivePrefabs, out int roomsCreated))
            {
                createdBranches++;
                LevelGenLog.Log($"✓ Ветка под-зоны #{createdBranches}, создано комнат: {roomsCreated}");
            }

            attempts++;
        }

        LevelGenLog.Log($"Создано веток под-зоны: {createdBranches}/{subZoneBranchCount}");
    }

    private bool TryCreateSubZoneBranch(RoomData startRoom,
        List<RoomDataHolder> nonePrefabs, List<RoomDataHolder> workbenchPrefabs,
        List<RoomDataHolder> interactivePrefabs, out int roomsCreated)
    {
        roomsCreated = 0;
        RoomData currentRoom = startRoom;

        for (int depth = 0; depth < subZoneBranchLength; depth++)
        {
            RoomData nextRoom = null;

            currentZoneRooms++;
            if (Random.Range(1, roomCountSubZone) > roomCountSubZone - 2 - currentZoneRooms && canPlaceInteractive)
            {
                nextRoom = PlaceRoomNearby(currentRoom, interactivePrefabs);
                if (nextRoom != null)
                {
                    canPlaceInteractive = false;
                    workbenchPlace++;
                }
            }

            if (nextRoom == null)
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

                nextRoom = TryPlaceWorkbenchOrNormal(currentRoom, workbenchPrefabs, nonePrefabs,
                    ref currentWorkbenchZoneCount, ref canPlaceWorkbench, workbenchZoneCount);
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

        // Раньше здесь для каждой из 8 проб создавался полноценный RoomData (копии списков тайлов и
        // точек соединения), а 7 из них выбрасывались. Теперь храним только префаб и позицию,
        // RoomData создаётся один раз - для выбранного варианта.
        // Порядок вызовов Random сохранён: один Range на пробу и один на финальный выбор.
        List<(RoomDataHolder prefab, Vector2Int position)> possible =
            new List<(RoomDataHolder, Vector2Int)>();

        foreach (Direction dir in directions)
        {
            for (int distance = 1; distance <= 2; distance++)
            {
                Vector2Int tryPosition = CalculatePosition(anchorRoom, dir, distance);

                if (prefabs.Count == 0) continue;
                RoomDataHolder prefab = prefabs[Random.Range(0, prefabs.Count)];

                if (!WouldCollide(prefab, tryPosition))
                {
                    possible.Add((prefab, tryPosition));
                }
            }
        }

        if (possible.Count == 0)
            return null;

        var chosen = possible[Random.Range(0, possible.Count)];
        RoomData room = chosen.prefab.GetRoomData(chosen.position);
        room.PrefabSource = chosen.prefab;
        return room;
    }

    private bool WouldCollide(RoomDataHolder prefab, Vector2Int position)
    {
        BoundsInt newBounds = GetPrefabBounds(prefab, position);

        foreach (var existingRoom in placedRooms)
        {
            if (BoundsIntersect(newBounds, GetPlacedBounds(existingRoom)))
                return true;
        }

        return false;
    }

    private bool WouldDirectlyCollide(RoomData newRoom)
    {
        BoundsInt newBounds = GetRoomBounds(newRoom);

        foreach (var existingRoom in placedRooms)
        {
            if (BoundsIntersect(newBounds, GetPlacedBounds(existingRoom)))
            {
                return true;
            }
        }

        return false;
    }

    // Границы уже размещённых комнат считаются один раз и кэшируются
    private readonly Dictionary<RoomData, BoundsInt> placedBoundsCache = new Dictionary<RoomData, BoundsInt>();

    private BoundsInt GetPlacedBounds(RoomData room)
    {
        if (!placedBoundsCache.TryGetValue(room, out BoundsInt bounds))
        {
            bounds = GetRoomBounds(room);
            placedBoundsCache[room] = bounds;
        }
        return bounds;
    }

    // Границы префаба в локальных координатах считаются один раз на префаб
    private readonly Dictionary<RoomDataHolder, (int minX, int maxX, int minY, int maxY)> prefabExtents =
        new Dictionary<RoomDataHolder, (int, int, int, int)>();

    private BoundsInt GetPrefabBounds(RoomDataHolder prefab, Vector2Int position)
    {
        if (prefab.OccupiedTiles.Count == 0)
            return new BoundsInt(position.x, position.y, 0, 1, 1, 1);

        if (!prefabExtents.TryGetValue(prefab, out var e))
        {
            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;

            foreach (var tile in prefab.OccupiedTiles)
            {
                minX = Mathf.Min(minX, tile.x);
                maxX = Mathf.Max(maxX, tile.x);
                minY = Mathf.Min(minY, tile.y);
                maxY = Mathf.Max(maxY, tile.y);
            }

            e = (minX, maxX, minY, maxY);
            prefabExtents[prefab] = e;
        }

        return new BoundsInt(
            position.x + e.minX,
            position.y + e.minY,
            0,
            e.maxX - e.minX + 1,
            e.maxY - e.minY + 1,
            1
        );
    }

    private Vector2Int CalculatePosition(RoomData anchorRoom, Direction direction, int minDistance)
    {
        BoundsInt anchorBounds = GetPlacedBounds(anchorRoom);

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
        var bounds = GetPlacedBounds(room);
        return bounds.size.x;
    }

    private int GetRoomHeight(RoomData room)
    {
        var bounds = GetPlacedBounds(room);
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