using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MonsterAI : MonoBehaviour, IStunnable
{
    [Header("Движение")]
    public float moveSpeed = 4f;
    public float chaseSpeed = 7f;
    public float stoppingDistance = 0.15f;

    [Header("Чувства")]
    public float hearingRadius = 20f;
    public float visionRange = 12f;

    [Header("Патруль")]
    public float patrolChangeInterval = 5f;

    [Header("АФК игрок")]
    public float playerIdleThreshold = 20f;

    [Header("Автосближение")]
    public float autoCloseDistanceInRooms = 2f;
    public float autoCloseInterval = 10f;

    [Header("Атака")]
    public float attackCooldown = 1f;
    public float attackRange = 1f;
    public Vector2 attackOffset = new Vector2(0, -0.24f);

    [Header("Стан")]
    private bool isStunned = false;
    private Coroutine stunCoroutine;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip detectSound;
    public AudioClip chaseSound;
    public float chaseSoundInterval = 3f;
    public float chaseSoundDelay = 1f;
    public float calmDownTime = 2f;

    private Transform player;
    private Rigidbody2D rb;

    private RoomData homeRoom;
    private RoomData currentRoom;
    private float timeInCurrentRoom;

    private List<Vector2Int> currentPath = new List<Vector2Int>();
    private int currentPathIndex;

    private MonsterState state = MonsterState.Patrol;
    private float lastPathUpdate;
    private float lastPatrolChange;
    private float lastAutoCloseCheck;
    private Vector2Int investigateTarget;
    private float playerIdleTimer;
    private Vector2Int lastPlayerTile;

    private bool hasValidPath = false;
    private float lastAttackTime;
    private float lastSeeTime;
    private float chaseLostTime = 0.5f;

    // Для отложенной смены пути
    private Vector2Int pendingTarget;
    private bool hasPendingTarget = false;

    // Для звуков
    private float lastChaseSoundTime;
    private bool hasPlayedDetectSound = false;
    private bool isPlayingChaseSound = false;
    private float timeSinceLostPlayer = 0f;

    public void SetHomeRoom(RoomData room)
    {
        homeRoom = room;
        currentRoom = room;
        timeInCurrentRoom = 0f;
        FindNewPatrolTarget();
        Debug.Log($"[Monster] Спавн в комнате {room.WorldPosition}");
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.freezeRotation = true;

        lastAttackTime = -attackCooldown;

        // Инициализация для звуков
        timeSinceLostPlayer = calmDownTime; // Чтобы detectSound мог сыграть сразу
        hasPlayedDetectSound = false;
        isPlayingChaseSound = false;
    }

    public void Stun(float duration)
    {
        if (stunCoroutine != null)
            StopCoroutine(stunCoroutine);

        stunCoroutine = StartCoroutine(StunCoroutine(duration));
    }

    IEnumerator StunCoroutine(float duration)
    {
        isStunned = true;
        rb.velocity = Vector2.zero;
        Debug.Log($"[Monster] Оглушён на {duration} сек");

        yield return new WaitForSeconds(duration);

        isStunned = false;
        stunCoroutine = null;
        Debug.Log($"[Monster] Стан закончился");
    }

    void Update()
    {
        if (homeRoom == null || player == null) return;

        if (isStunned)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        UpdateCurrentRoom();
        UpdateHomeRoom();

        bool canSeePlayer = CanSeePlayer();
        bool canHearPlayer = CanHearPlayer();
        float distToPlayer = Vector3.Distance(transform.position, player.position);

        // Атака
        if (Time.time - lastAttackTime >= attackCooldown)
        {
            TryAttack();
        }

        // Обновляем таймер АФК
        Vector2Int currentPlayerTile = MonsterPathfinder.Instance.WorldToGrid(player.position);
        if (currentPlayerTile == lastPlayerTile)
        {
            playerIdleTimer += Time.deltaTime;
        }
        else
        {
            playerIdleTimer = 0;
            lastPlayerTile = currentPlayerTile;
        }

        CheckAutoClose();

        // Определение состояния
        if (canSeePlayer)
        {
            lastSeeTime = Time.time;
            if (state != MonsterState.Chase)
            {
                SetState(MonsterState.Chase);
                Debug.Log($"[Chase] Начал преследование! dist={distToPlayer:F1}");
            }
        }
        else if (state == MonsterState.Chase && Time.time - lastSeeTime > chaseLostTime)
        {
            SetState(MonsterState.Investigate);
            investigateTarget = MonsterPathfinder.Instance.WorldToGrid(player.position);
            Debug.Log($"[Chase] Потерял игрока, иду к {investigateTarget}");
            BuildInvestigatePath();
        }
        else if (canHearPlayer || playerIdleTimer > playerIdleThreshold)
        {
            Vector2Int newTarget = canHearPlayer ? MonsterPathfinder.Instance.WorldToGrid(player.position) : currentPlayerTile;
            string reason = canHearPlayer ? "СЛЫШУ" : "АФК";

            // Если уже в Chase - не мешаем
            if (state == MonsterState.Chase)
            {
                // Ничего не делаем, продолжаем Chase
            }
            // Если в Investigate - обновляем цель с отложенной сменой
            else if (state == MonsterState.Investigate)
            {
                if (investigateTarget != newTarget)
                {
                    if (currentPath == null || currentPath.Count == 0)
                    {
                        investigateTarget = newTarget;
                        BuildInvestigatePath();
                        hasPendingTarget = false;
                        Debug.Log($"[Investigate] {reason}: немедленная смена цели на {investigateTarget}");
                    }
                    else if (currentPathIndex < currentPath.Count)
                    {
                        pendingTarget = newTarget;
                        hasPendingTarget = true;
                        Debug.Log($"[Investigate] {reason}: отложена смена пути с {investigateTarget} на {pendingTarget}, дойду до следующего тайла");
                    }
                    else
                    {
                        investigateTarget = newTarget;
                        BuildInvestigatePath();
                        hasPendingTarget = false;
                    }
                }
            }
            // Если в Patrol - начинаем Investigate
            else
            {
                SetState(MonsterState.Investigate);
                investigateTarget = newTarget;
                Debug.Log($"[Investigate] {reason}: иду к {investigateTarget}");
                BuildInvestigatePath();
                hasPendingTarget = false;
            }
        }
        else if (state != MonsterState.Patrol && state != MonsterState.Investigate)
        {
            SetState(MonsterState.Patrol);
            Debug.Log($"[Patrol] Возврат к патрулю");
            FindNewPatrolTarget();
        }

        // Обновление для Patrol
        if (state == MonsterState.Patrol)
        {
            PatrolUpdate();
        }

        if (state == MonsterState.Chase)
        {
            // Сброс таймера потери
            timeSinceLostPlayer = 0f; // ВАЖНО: сбрасываем в 0, а не оставляем

            // При входе в Chase - звук обнаружения
            if (!hasPlayedDetectSound)
            {
                hasPlayedDetectSound = true;
                PlaySound(detectSound);
                StartCoroutine(StartChaseSoundAfterDelay());
            }

            // Периодический звук преследования
            if (isPlayingChaseSound && Time.time - lastChaseSoundTime > chaseSoundInterval)
            {
                lastChaseSoundTime = Time.time;
                PlaySound(chaseSound);
            }
        }
        else
        {
            // Увеличиваем таймер только если не в Chase
            timeSinceLostPlayer += Time.deltaTime;

            // Сброс флагов через calmDownTime
            if (timeSinceLostPlayer >= calmDownTime)
            {
                hasPlayedDetectSound = false;
                isPlayingChaseSound = false;
            }
        }

        MoveAlongPath();
    }

    IEnumerator StartChaseSoundAfterDelay()
    {
        yield return new WaitForSeconds(chaseSoundDelay);
        isPlayingChaseSound = true;
        lastChaseSoundTime = Time.time;
        PlaySound(chaseSound);
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    void TryAttack()
    {
        Vector2 attackPos = (Vector2)transform.position + attackOffset;
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPos, attackRange);

        foreach (var hit in hits)
        {
            IDamageable damageable = hit.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(10);
                lastAttackTime = Time.time;
                Debug.Log($"[Monster] Атаковал {hit.name}!");
                break;
            }
        }
    }

    bool CanSeePlayer()
    {
        if (player == null) return false;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > visionRange) return false;

        Vector2 direction = (player.position - transform.position).normalized;

        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, direction, dist);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.collider == null) continue;

            if (hit.collider.CompareTag("Player"))
                return true;

            if (hit.collider.CompareTag("Wall"))
                return false;

            if (hit.collider.GetComponent<Obstacle>() != null)
                return false;

            if (hit.collider.GetComponent<Pickup>() != null)
                continue;

            if (!hit.collider.isTrigger)
                return false;
        }

        return true;
    }

    bool CanHearPlayer()
    {
        if (player == null) return false;
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > hearingRadius) return false;

        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        return playerRb != null && playerRb.velocity.magnitude > 0.1f;
    }

    void CheckAutoClose()
    {
        if (Time.time - lastAutoCloseCheck < autoCloseInterval) return;
        lastAutoCloseCheck = Time.time;

        if (state == MonsterState.Chase) return;

        int roomDistance = GetPlayerDistanceInRooms();
        if (roomDistance > autoCloseDistanceInRooms)
        {
            Debug.Log($"[AutoClose] Игрок на расстоянии {roomDistance} комнат, сближаюсь");

            RoomData playerRoom = GetPlayerRoom();
            if (playerRoom != null)
            {
                investigateTarget = GetRandomTileInRoom(playerRoom);
            }
            else
            {
                // Игрок в коридоре - идём на его тайл
                investigateTarget = MonsterPathfinder.Instance.WorldToGrid(player.position);
            }
            SetState(MonsterState.Investigate);
            BuildInvestigatePath();
        }
    }

    int GetPlayerDistanceInRooms()
    {
        RoomData playerRoom = GetPlayerRoom();
        if (playerRoom == null || currentRoom == null) return 999;
        return RoomGraph.Instance.GetRoomDistance(currentRoom, playerRoom);
    }

    RoomData GetPlayerRoom()
    {
        Vector2Int playerTile = MonsterPathfinder.Instance.WorldToGrid(player.position);
        return RoomGraph.Instance.GetRoomAtTile(playerTile);
    }

    Vector2Int GetRandomTileInRoom(RoomData room)
    {
        if (room == null || room.OccupiedTiles.Count == 0) return default;
        var localTile = room.OccupiedTiles[Random.Range(0, room.OccupiedTiles.Count)];
        return room.WorldPosition + localTile;
    }

    void UpdateHomeRoom()
    {
        if (currentRoom == null) return;

        if (currentRoom == homeRoom)
        {
            timeInCurrentRoom = 0f;
            return;
        }

        timeInCurrentRoom += Time.deltaTime;

        if (timeInCurrentRoom >= 3f)
        {
            homeRoom = currentRoom;
            timeInCurrentRoom = 0f;
            Debug.Log($"[Home] Новая домашняя комната: {homeRoom.WorldPosition}");
        }
    }

    void BuildInvestigatePath()
    {
        Vector2Int currentTile = MonsterPathfinder.Instance.WorldToGrid(transform.position);
        Vector2Int targetTile = investigateTarget;

        if (currentTile == targetTile)
        {
            SetState(MonsterState.Patrol);
            FindNewPatrolTarget();
            return;
        }

        List<Vector2Int> newPath = MonsterPathfinder.Instance.FindPath(currentTile, targetTile);

        if (newPath != null && newPath.Count > 0)
        {
            if (newPath[0] != currentTile)
            {
                newPath.Insert(0, currentTile);
            }

            currentPath = newPath;
            currentPathIndex = 1;
            hasValidPath = true;
            Debug.Log($"[Path] Путь от {currentTile} до {targetTile}: {currentPath.Count} шагов");
        }
        else
        {
            Debug.LogWarning($"[Path] НЕТ ПУТИ от {currentTile} до {targetTile}");
            SetState(MonsterState.Patrol);
            FindNewPatrolTarget();
        }
    }

    void SetState(MonsterState newState)
    {
        if (state != newState)
        {
            Debug.Log($"[State] {state} -> {newState}");
            state = newState;
        }
    }

    void PatrolUpdate()
    {
        if (Time.time - lastPatrolChange > patrolChangeInterval)
        {
            lastPatrolChange = Time.time;
            FindNewPatrolTarget();
        }
    }

    void MoveAlongPath()
    {
        // Режим Chase - прямое движение к игроку
        if (state == MonsterState.Chase)
        {
            Vector3 direction = (player.position - transform.position).normalized;
            rb.velocity = direction * chaseSpeed;
            return;
        }

        // Режимы Patrol и Investigate - движение по тайлам
        if (currentPath == null || currentPath.Count == 0 || currentPathIndex >= currentPath.Count)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2Int targetTile = currentPath[currentPathIndex];
        Vector3 targetPos = MonsterPathfinder.Instance.GridToWorld(targetTile);
        Vector3 directionPath = targetPos - transform.position;

        // Если почти дошли до центра тайла
        if (directionPath.magnitude < stoppingDistance)
        {
            currentPathIndex++;

            // Применяем отложенную смену пути после достижения тайла
            if (hasPendingTarget && currentPathIndex < currentPath.Count)
            {
                investigateTarget = pendingTarget;
                Debug.Log($"[Investigate] Применяю отложенную смену пути к {investigateTarget}");
                BuildInvestigatePath();
                hasPendingTarget = false;
            }
            return;
        }

        rb.velocity = directionPath.normalized * moveSpeed;
    }

    void FindNewPatrolTarget()
    {
        if (homeRoom == null || homeRoom.OccupiedTiles.Count == 0) return;

        List<Vector2Int> worldTiles = new List<Vector2Int>();
        foreach (var localTile in homeRoom.OccupiedTiles)
        {
            worldTiles.Add(homeRoom.WorldPosition + localTile);
        }

        Vector2Int startTile = MonsterPathfinder.Instance.WorldToGrid(transform.position);
        Vector2Int targetTile = worldTiles[Random.Range(0, worldTiles.Count)];

        List<Vector2Int> newPath = MonsterPathfinder.Instance.FindPath(startTile, targetTile);

        if (newPath != null && newPath.Count > 0)
        {
            if (newPath[0] != startTile)
                newPath.Insert(0, startTile);

            currentPath = newPath;
            currentPathIndex = 1;
            hasValidPath = true;
        }
        else
        {
            currentPath = new List<Vector2Int> { targetTile };
            currentPathIndex = 0;
            hasValidPath = true;
        }
    }

    void UpdateCurrentRoom()
    {
        Vector2Int currentTile = MonsterPathfinder.Instance.WorldToGrid(transform.position);
        RoomData newRoom = RoomGraph.Instance.GetRoomAtTile(currentTile);

        if (newRoom != null && newRoom != currentRoom)
        {
            currentRoom = newRoom;
            Debug.Log($"[Room] Вошёл в комнату {currentRoom.WorldPosition}");
        }
    }

    void OnDrawGizmos()
    {
        if (currentPath != null && currentPath.Count > 0 && state != MonsterState.Chase)
        {
            Gizmos.color = state == MonsterState.Patrol ? Color.green : Color.yellow;
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                Vector3 from = MonsterPathfinder.Instance.GridToWorld(currentPath[i]);
                Vector3 to = MonsterPathfinder.Instance.GridToWorld(currentPath[i + 1]);
                Gizmos.DrawLine(from, to);
            }

            if (currentPathIndex < currentPath.Count)
            {
                Gizmos.color = Color.white;
                Vector3 target = MonsterPathfinder.Instance.GridToWorld(currentPath[currentPathIndex]);
                Gizmos.DrawWireSphere(target, 0.3f);
            }
        }

        if (homeRoom != null && homeRoom.OccupiedTiles.Count > 0)
        {
            Gizmos.color = new Color(0, 1, 0, 0.15f);
            foreach (var tile in homeRoom.OccupiedTiles)
            {
                Vector3 pos = MonsterPathfinder.Instance.GridToWorld(homeRoom.WorldPosition + tile);
                Gizmos.DrawCube(pos, Vector3.one * 5.5f);
            }
        }

        if (player != null)
        {
            if (CanSeePlayer())
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(transform.position, player.position);
            }
            else if (state == MonsterState.Chase)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(transform.position, player.position);
            }
        }

        Gizmos.color = Color.red;
        Vector2 attackPos = (Vector2)transform.position + attackOffset;
        Gizmos.DrawWireSphere(attackPos, attackRange);

        Gizmos.color = new Color(1, 0.5f, 0);
        Gizmos.DrawWireSphere(transform.position, hearingRadius);
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, visionRange);
    }
}

public enum MonsterState
{
    Patrol,
    Investigate,
    Chase
}