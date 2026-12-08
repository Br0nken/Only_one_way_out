using UnityEngine;
using System.Collections.Generic;

public class RoomVisibilityManager : MonoBehaviour
{
    public static RoomVisibilityManager Instance;

    public List<GameObject> allRooms = new List<GameObject>();
    private Transform player;
    private float activationRadius = 30f;
    private float checkInterval = 1f;
    private float lastCheckTime;
    private bool isInitialized = false;


    private const int MaxDeactivationsPerPass = 3;
    private bool pendingDeactivations;

    void Awake()
    {
        Instance = this;
        enabled = false;
    }

    public void Initialize()
    {
        isInitialized = true;
        enabled = true;

        foreach (var room in allRooms)
        {
            if (room != null) room.SetActive(true);
        }

        LevelGenLog.Log($"[RoomVisibility] Инициализирован с {allRooms.Count} комнатами");
    }

    void Update()
    {
        if (!isInitialized) return;

        if (player == null)
        {
            player = FindObjectOfType<PlayerMovement>()?.transform;
            return;
        }

        if (pendingDeactivations || Time.time - lastCheckTime > checkInterval)
        {
            pendingDeactivations = UpdateRoomVisibility();
            lastCheckTime = Time.time;
        }
    }

    public void RegisterRoom(GameObject room)
    {
        if (!allRooms.Contains(room))
        {
            allRooms.Add(room);
        }
    }

    private bool UpdateRoomVisibility()
    {
        int deactivated = 0;

        foreach (GameObject room in allRooms)
        {
            if (room == null) continue;

            float dist = Vector3.Distance(room.transform.position, player.position);
            bool shouldBeActive = dist < activationRadius;

            if (room.activeSelf == shouldBeActive) continue;

            if (shouldBeActive)
            {
                room.SetActive(true);

                if (LevelGeneratorCoordinator.Instance != null)
                {
                    LevelGeneratorCoordinator.Instance.ForceRemoveWallsInRoom(room);
                }
            }
            else
            {
                if (deactivated >= MaxDeactivationsPerPass)
                    return true;

                room.SetActive(false);
                deactivated++;
            }
        }

        return false;
    }
}
