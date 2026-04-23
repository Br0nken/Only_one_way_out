using UnityEngine;
using System.Collections.Generic;

public class RoomVisibilityManager : MonoBehaviour
{
    public static RoomVisibilityManager Instance;

    public List<GameObject> allRooms = new List<GameObject>();
    private Transform player;
    private float activationRadius = 20f;
    private float checkInterval = 0.5f;
    private float lastCheckTime;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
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
                    room.SetActive(shouldBeActive);
                }
            }
        }
    }

    public static void RegisterRoomStatic(GameObject room)
    {
        if (Instance != null)
        {
            Instance.RegisterRoom(room);
        }
    }
}