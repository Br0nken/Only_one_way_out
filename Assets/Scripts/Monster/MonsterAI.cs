using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MonsterAI : MonoBehaviour, IStunnable
{
    [Header("Движение")]
    public float moveSpeed = 2.5f;
    public float chaseSpeed = 3f;
    public float stoppingDistance = 0.15f;

    [Header("Чувства")]
    public float hearingRadius = 14f;
    public float visionRange = 12f;
    public float chaseLostTime = 1.5f;

    [Header("АФК игрок")]
    public float playerIdleThreshold = 20f;

    [Header("Автосближение")]
    public float autoCloseDistanceInRooms = 2f;
    public float autoCloseInterval = 10f;
    private float lastAutoCloseCheck;

    [Header("Атака")]
    public float attackCooldown = 1f;
    public float attackRange = 1f;
    public Vector2 attackOffset = new Vector2(0, -0.24f);

    [Header("Коллайдер")]
    [SerializeField] private Collider2D physicsCollider;
    [SerializeField] private float colliderEnableRadius = 1.5f;

    [Header("Стан")]
    private bool isStunned = false;
    private Coroutine stunCoroutine;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioSource oneShotSource;
    public AudioClip detectSound;
    public AudioClip chaseSound;
    public float chaseSoundDelay = 1f;
    public float calmDownTime = 2f;

    private Transform player;
    private Rigidbody2D rb;

    private RoomData homeRoom;
    private RoomData currentRoom;

    private List<Vector2Int> currentPath = new List<Vector2Int>();
    private int currentPathIndex;

    private MonsterState state = MonsterState.Patrol;
    private Vector2Int investigateTarget;
    private float playerIdleTimer;
    private Vector2Int lastPlayerTile;
    private float lastAttackTime;
    private float lastSeeTime;

    private bool chaseSoundPlaying = false;
    private bool chaseMusicStarting = false;
    private float timeSinceLostPlayer = 0f;
    private Coroutine chaseSoundCoroutine;

    private bool lastCanSeePlayer = false;
    private Vector2 lastRayDirection;
    private bool fullyCalmedDown = true;

    private float stuckTimer = 0f;
    private float stuckThreshold = 1.5f;
    private Vector3 lastStuckCheckPos;

    private float deafTimer = 0f;

    [Header("Анти-застревание в стенах")]
    [SerializeField] private float wallCheckRadius = 0.3f;
    [SerializeField] private float wallPushForce = 3f;

    public void SetHomeRoom(RoomData room)
    {
        homeRoom = room;
        currentRoom = room;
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

        if (audioSource != null)
        {
            audioSource.loop = true;
        }

        if (physicsCollider != null)
        {
            physicsCollider.enabled = false;
        }
    }

    public void Stun(float duration)
    {
        if (stunCoroutine != null) StopCoroutine(stunCoroutine);
        stunCoroutine = StartCoroutine(StunCoroutine(duration));
    }

    IEnumerator StunCoroutine(float duration)
    {
        isStunned = true;
        rb.linearVelocity = Vector2.zero;
        StopChaseSound();
        Debug.Log($"[Monster] Оглушён на {duration} сек");
        yield return new WaitForSeconds(duration);
        isStunned = false;
        stunCoroutine = null;

        // После стана — сброс в Investigate + глухота
        if (state == MonsterState.Chase)
        {
            SetState(MonsterState.Investigate);
            investigateTarget = MonsterPathfinder.Instance.WorldToGrid(transform.position);
            deafTimer = 4f;
            BuildInvestigatePath();
        }

        Debug.Log($"[Monster] Стан закончился");
    }

    void Update()
    {
        if (homeRoom == null || player == null) return;

        if (deafTimer > 0f)
            deafTimer -= Time.deltaTime;

        if (isStunned)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
                slowMultiplier = 1f;
        }

        UpdateCurrentRoom();
        UpdatePhysicsCollider();
        CheckIfInsideWall();

        bool canSeePlayer = CanSeePlayer();
        bool canHearPlayer = CanHearPlayer();

        if (canSeePlayer != lastCanSeePlayer)
        {
            lastCanSeePlayer = canSeePlayer;
            Debug.Log($"[Vision] Видит игрока: {canSeePlayer}, Состояние: {state}");
        }

        if (Time.time - lastAttackTime >= attackCooldown)
        {
            TryAttack();
        }

        Vector2Int currentPlayerTile = MonsterPathfinder.Instance.WorldToGrid(player.position);
        if (currentPlayerTile == lastPlayerTile)
            playerIdleTimer += Time.deltaTime;
        else
        {
            playerIdleTimer = 0;
            lastPlayerTile = currentPlayerTile;
        }

        CheckAutoClose();

        // ЛОГИКА СОСТОЯНИЙ И ЗВУКОВ
        if (canSeePlayer)
        {
            lastSeeTime = Time.time;
            timeSinceLostPlayer = 0f;

            if (state != MonsterState.Chase)
            {
                Debug.Log("[State] ПЕРЕХОД В CHASE - вижу игрока!");
                SetState(MonsterState.Chase);

                if (!chaseSoundPlaying && !chaseMusicStarting)
                {
                    if (fullyCalmedDown)
                    {
                        PlayDetectSound();
                    }
                    StartChaseMusic();
                }
            }
            else
            {
                if (!chaseSoundPlaying && !chaseMusicStarting)
                {
                    Debug.Log("[Sound] Перезапуск музыки после стана");
                    if (fullyCalmedDown)
                    {
                        PlayDetectSound();
                    }
                    StartChaseMusic();
                }
                else if (chaseSoundPlaying && audioSource != null && audioSource.volume < 1f)
                {
                    RestoreChaseMusicVolume();
                }
            }
        }
        else if (state == MonsterState.Chase)
        {
            timeSinceLostPlayer += Time.deltaTime;

            if (timeSinceLostPlayer > chaseLostTime)
            {
                Debug.Log("[State] Потерял игрока из виду");
                SetState(MonsterState.Investigate);
                investigateTarget = MonsterPathfinder.Instance.WorldToGrid(player.position);
                deafTimer = 3f;
                BuildInvestigatePath();
                StartFadeOutMusic();
            }
        }
        else if (state == MonsterState.Investigate)
        {
            if (canHearPlayer || playerIdleTimer > playerIdleThreshold)
            {
                Vector2Int newTarget = currentPlayerTile;
                if (investigateTarget != newTarget)
                {
                    investigateTarget = newTarget;
                    BuildInvestigatePath();
                }
            }

            if (currentPath.Count == 0 || currentPathIndex >= currentPath.Count)
            {
                Debug.Log("[State] Расследование завершено, возврат в PATROL");
                SetState(MonsterState.Patrol);
            }
        }
        else if (state == MonsterState.Patrol)
        {
            if (canHearPlayer || playerIdleTimer > playerIdleThreshold)
            {
                investigateTarget = currentPlayerTile;
                Debug.Log($"[State] Слышу игрока, иду в {investigateTarget}");
                SetState(MonsterState.Investigate);
                BuildInvestigatePath();
            }
        }

        // ДВИЖЕНИЕ
        if (state == MonsterState.Chase)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            lastRayDirection = direction;
            rb.linearVelocity = direction * chaseSpeed * slowMultiplier;
        }
        else if (state == MonsterState.Investigate)
        {
            MoveAlongPath();
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private bool stuckInWall = false;

    void UpdatePhysicsCollider()
    {
        if (physicsCollider == null) return;

        if (stuckInWall)
        {
            physicsCollider.enabled = false;
            return;
        }

        bool shouldEnable = false;

        Collider2D[] nearbyObjects = Physics2D.OverlapCircleAll(transform.position, colliderEnableRadius);

        foreach (var obj in nearbyObjects)
        {
            if (obj.gameObject == gameObject || obj.transform.IsChildOf(transform))
                continue;

            if (obj.CompareTag("Player"))
            {
                shouldEnable = true;
                break;
            }

            if (obj.GetComponent<IDamageable>() != null)
            {
                shouldEnable = true;
                break;
            }

            if (obj.GetComponent<Trap>() != null)
            {
                shouldEnable = true;
                break;
            }

            if (obj.CompareTag("Trap"))
            {
                shouldEnable = true;
                break;
            }
        }

        if (physicsCollider.enabled != shouldEnable)
        {
            physicsCollider.enabled = shouldEnable;
        }
    }

    void CheckIfInsideWall()
    {
        if (physicsCollider == null || !physicsCollider.enabled)
        {
            stuckInWall = false;
            return;
        }

        Collider2D[] overlappingWalls = Physics2D.OverlapCircleAll(transform.position, wallCheckRadius);

        bool insideWall = false;
        Vector2 pushDirection = Vector2.zero;

        foreach (var obj in overlappingWalls)
        {
            if (obj.CompareTag("Wall"))
            {
                insideWall = true;
                Vector2 wallPos = obj.ClosestPoint(transform.position);
                pushDirection = ((Vector2)transform.position - wallPos).normalized;
                break;
            }
        }

        if (insideWall)
        {
            if (!stuckInWall)
            {
                Debug.LogWarning("[Wall] Монстр застрял в стене! Выключаю коллайдер и выталкиваю...");
                stuckInWall = true;
            }

            physicsCollider.enabled = false;
            rb.linearVelocity = pushDirection * wallPushForce;
        }
        else if (stuckInWall)
        {
            Debug.Log("[Wall] Монстр выбрался из стены!");
            stuckInWall = false;
            lastStuckCheckPos = transform.position;
        }
    }

    // =================== ЗВУКИ ===================

    void PlayDetectSound()
    {
        if (detectSound != null)
        {
            if (oneShotSource != null)
            {
                oneShotSource.PlayOneShot(detectSound);
            }
            else if (audioSource != null)
            {
                audioSource.PlayOneShot(detectSound);
            }
            Debug.Log("[Sound] Звук обнаружения");
        }
    }

    void StartChaseMusic()
    {
        if (chaseMusicStarting || chaseSoundPlaying) return;

        if (chaseSoundCoroutine != null)
            StopCoroutine(chaseSoundCoroutine);

        chaseSoundCoroutine = StartCoroutine(StartChaseMusicCoroutine());
    }

    IEnumerator StartChaseMusicCoroutine()
    {
        chaseMusicStarting = true;
        yield return new WaitForSeconds(chaseSoundDelay);

        if (state == MonsterState.Chase && audioSource != null && chaseSound != null)
        {
            chaseSoundPlaying = true;
            fullyCalmedDown = false;

            audioSource.clip = chaseSound;
            audioSource.loop = true;
            audioSource.volume = 1f;
            audioSource.Play();

            Debug.Log("[Sound] Музыка погони запущена");
        }

        chaseMusicStarting = false;
    }

    void RestoreChaseMusicVolume()
    {
        if (audioSource != null && audioSource.volume < 1f)
        {
            audioSource.volume = Mathf.MoveTowards(audioSource.volume, 1f, Time.deltaTime * 3f);
            if (audioSource.volume >= 0.99f)
            {
                fullyCalmedDown = false;
            }
        }
    }

    void StartFadeOutMusic()
    {
        if (chaseSoundPlaying || chaseMusicStarting)
        {
            if (chaseSoundCoroutine != null)
                StopCoroutine(chaseSoundCoroutine);

            chaseSoundCoroutine = StartCoroutine(FadeOutMusicCoroutine());
        }
    }

    IEnumerator FadeOutMusicCoroutine()
    {
        chaseSoundPlaying = false;
        chaseMusicStarting = false;

        float startVolume = audioSource != null ? audioSource.volume : 1f;
        float elapsed = 0f;

        while (elapsed < calmDownTime)
        {
            elapsed += Time.deltaTime;

            if (state == MonsterState.Chase)
            {
                Debug.Log("[Sound] Затухание прервано - игрок найден");
                chaseSoundPlaying = true;
                yield break;
            }

            float newVolume = Mathf.Lerp(startVolume, 0f, elapsed / calmDownTime);
            if (audioSource != null)
            {
                audioSource.volume = newVolume;
            }

            yield return null;
        }

        fullyCalmedDown = true;

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = 0f;
        }

        Debug.Log("[Sound] Музыка полностью затихла");
    }

    void StopChaseSound()
    {
        chaseSoundPlaying = false;
        chaseMusicStarting = false;

        if (chaseSoundCoroutine != null)
        {
            StopCoroutine(chaseSoundCoroutine);
            chaseSoundCoroutine = null;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = 0f;
        }
    }

    // =================== ЗРЕНИЕ ===================

    bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector2 direction = (player.position - transform.position).normalized;
        float dist = Vector3.Distance(transform.position, player.position);

        if (dist > visionRange) return false;

        lastRayDirection = direction;

        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, direction, dist);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.collider.CompareTag("Player"))
            {
                Debug.DrawRay(transform.position, direction * hit.distance, Color.green, 0.1f);
                return true;
            }

            if (hit.collider.CompareTag("Wall"))
            {
                Debug.DrawRay(transform.position, direction * hit.distance, Color.red, 0.1f);
                return false;
            }
        }

        Debug.DrawRay(transform.position, direction * dist, Color.green, 0.1f);
        return true;
    }

    bool CanHearPlayer()
    {
        if (player == null) return false;
        if (deafTimer > 0f) return false;
        if (Vector3.Distance(transform.position, player.position) > hearingRadius) return false;
        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        return playerRb != null && playerRb.linearVelocity.magnitude > 0.1f;
    }

    public void SetDeaf(float duration)
    {
        deafTimer = duration;
        Debug.Log($"[Monster] Оглушён на {duration} сек");
    }

    private float slowTimer = 0f;
    private float slowMultiplier = 1f;

    public void ApplySlow(float duration, float amount)
    {
        slowTimer = duration;
        slowMultiplier = amount;
    }

    // =================== АВТОСБЛИЖЕНИЕ ===================

    void CheckAutoClose()
    {
        if (state == MonsterState.Investigate || state == MonsterState.Chase) return;

        if (Time.time - lastAutoCloseCheck < autoCloseInterval) return;
        lastAutoCloseCheck = Time.time;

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

    // =================== ПОИСК ПУТИ ===================

    void BuildInvestigatePath()
    {
        Vector2Int currentTile = MonsterPathfinder.Instance.WorldToGrid(transform.position);
        List<Vector2Int> newPath = MonsterPathfinder.Instance.FindPath(currentTile, investigateTarget);

        if (newPath != null && newPath.Count > 0)
        {
            if (newPath[0] != currentTile)
                newPath.Insert(0, currentTile);
            currentPath = newPath;
            currentPathIndex = 1;
            stuckTimer = 0f;
            Debug.Log($"[Path] Построен путь из {currentPath.Count} шагов");
        }
        else
        {
            Debug.LogWarning($"[Path] Нет пути от {currentTile} до {investigateTarget}");
            currentPath.Clear();
            currentPathIndex = 0;
        }
    }

    void MoveAlongPath()
    {
        if (currentPath == null || currentPath.Count == 0 || currentPathIndex >= currentPath.Count)
        {
            if (state == MonsterState.Investigate)
            {
                BuildInvestigatePath();
                if (currentPath.Count == 0)
                {
                    SetState(MonsterState.Patrol);
                }
            }
            else
            {
                SetState(MonsterState.Patrol);
            }
            return;
        }

        Vector3 targetPos = MonsterPathfinder.Instance.GridToWorld(currentPath[currentPathIndex]);
        Vector3 direction = targetPos - transform.position;
        float distanceToTarget = direction.magnitude;

        if (distanceToTarget > 0.1f && Vector3.Distance(transform.position, lastStuckCheckPos) < 0.02f)
        {
            stuckTimer += Time.deltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }
        lastStuckCheckPos = transform.position;

        if (stuckTimer > stuckThreshold)
        {
            Debug.LogWarning($"[Move] Застрял на {stuckTimer} сек, иду к центру тайла");

            Vector2Int currentTile = MonsterPathfinder.Instance.WorldToGrid(transform.position);
            Vector3 centerPos = MonsterPathfinder.Instance.GridToWorld(currentTile);
            Vector3 toCenter = centerPos - transform.position;

            if (toCenter.magnitude > 0.1f)
            {
                rb.linearVelocity = toCenter.normalized * moveSpeed;
                return;
            }

            Debug.Log("[Move] Дошёл до центра, перестраиваю путь");
            transform.position = centerPos;
            stuckTimer = 0f;
            lastStuckCheckPos = transform.position;
            BuildInvestigatePath();
            return;
        }

        if (distanceToTarget < stoppingDistance)
        {
            transform.position = targetPos;
            currentPathIndex++;
            stuckTimer = 0f;
            lastStuckCheckPos = transform.position;
            return;
        }

        rb.linearVelocity = direction.normalized * moveSpeed * slowMultiplier;
    }

    // =================== СОСТОЯНИЯ ===================

    void SetState(MonsterState newState)
    {
        if (state != newState)
        {
            Debug.Log($"[State] {state} -> {newState}");
            state = newState;

            if (state == MonsterState.Patrol)
            {
                rb.linearVelocity = Vector2.zero;
                currentPath.Clear();
                currentPathIndex = 0;
            }

            stuckTimer = 0f;
        }
    }

    public void OnPlayerKilled()
    {
        StopChaseSound();
        SetState(MonsterState.Patrol);
        rb.linearVelocity = Vector2.zero;
        Debug.Log("[Monster] Игрок убит, останавливаю музыку");
    }

    void UpdateCurrentRoom()
    {
        Vector2Int tile = MonsterPathfinder.Instance.WorldToGrid(transform.position);
        RoomData newRoom = RoomGraph.Instance.GetRoomAtTile(tile);
        if (newRoom != null && newRoom != currentRoom)
            currentRoom = newRoom;
    }

    // =================== АТАКА ===================

    void TryAttack()
    {
        Vector2 attackPos = (Vector2)transform.position + attackOffset;
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPos, attackRange);
        lastAttackTime = Time.time;

        bool attackedSuccessfully = false;

        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject || hit.transform.IsChildOf(transform))
                continue;

            IDamageable damageable = hit.GetComponent<IDamageable>();
            if (damageable == null)
                damageable = hit.GetComponentInParent<IDamageable>();

            if (damageable != null)
            {
                damageable.TakeDamage(10);
                Debug.Log($"[Monster] Атаковал {hit.name}!");
                attackedSuccessfully = true;
                break;
            }

            if (hit.CompareTag("Player"))
            {
                PlayerManager playerManager = hit.GetComponent<PlayerManager>();
                if (playerManager == null)
                    playerManager = hit.GetComponentInParent<PlayerManager>();

                if (playerManager != null && playerManager.playerHealth != null)
                {
                    playerManager.playerHealth.TakeDamage(10);
                    Debug.Log($"[Monster] Атаковал игрока!");
                    attackedSuccessfully = true;
                    break;
                }
            }
        }

        if (attackedSuccessfully)
        {
            stuckTimer = 0f;
            lastStuckCheckPos = transform.position;
        }
    }

    // =================== GIZMOS ===================

    void OnDrawGizmos()
    {
        Vector2 attackPos = (Vector2)transform.position + attackOffset;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPos, attackRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, visionRange);

        Gizmos.color = new Color(1, 0.5f, 0);
        Gizmos.DrawWireSphere(transform.position, hearingRadius);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, colliderEnableRadius);

        if (player != null)
        {
            Gizmos.color = CanSeePlayer() ? Color.green : Color.red;
            Vector2 direction = (player.position - transform.position).normalized;
            Gizmos.DrawRay(transform.position, direction * visionRange);
        }

        if (currentPath != null && currentPath.Count > 0 && state == MonsterState.Investigate)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                Vector3 from = MonsterPathfinder.Instance.GridToWorld(currentPath[i]);
                Vector3 to = MonsterPathfinder.Instance.GridToWorld(currentPath[i + 1]);
                Gizmos.DrawLine(from, to);
            }

            if (currentPathIndex < currentPath.Count)
            {
                Gizmos.color = Color.green;
                Vector3 target = MonsterPathfinder.Instance.GridToWorld(currentPath[currentPathIndex]);
                Gizmos.DrawWireSphere(target, 0.5f);
            }
        }
    }
}

public enum MonsterState
{
    Patrol,
    Investigate,
    Chase
}