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

        Debug.Log($"[RoomVisibility] »ÌËˆË‡ÎËÁËÓ‚‡Ì Ò {allRooms.Count} ÍÓÏÌ‡Ú‡ÏË");
    }

    void Update()
    {
        if (!isInitialized) return;

        if (player == null)
        {
            player = FindObjectOfType<PlayerMovement>()?.transform;
            return;
        }

        if (Time.time - lastCheckTime > checkInterval)
        {
            UpdateRoomVisibility();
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

    private void UpdateRoomVisibility()
    {
        foreach (GameObject room in allRooms)
        {
            if (room != null)
            {
                float dist = Vector3.Distance(room.transform.position, player.position);
                bool shouldBeActive = dist < activationRadius;

                if (room.activeSelf != shouldBeActive)
                {
                    if (shouldBeActive)
                    {
                        room.SetActive(true);

                        // œ–»Õ”ƒ»“≈À‹ÕŒ ”ƒ¿Àﬂ≈Ã —“≈Õ€ œŒ—À≈ ¿ “»¬¿÷»»
                        if (LevelGeneratorCoordinator.Instance != null)
                        {
                            LevelGeneratorCoordinator.Instance.ForceRemoveWallsInRoom(room);
                        }
                    }
                    else
                    {
                        room.SetActive(false);
                    }
                }
            }
        }
    }
}