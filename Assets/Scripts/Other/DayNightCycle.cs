using System.Collections.Generic;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance;

    [SerializeField] private float cycleTime = 180f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip dayToNightClip;
    [SerializeField] private AudioClip nightToDayClip;

    public bool IsNight { get; private set; }

    private float timer;
    private List<RoomDataHolder> rooms = new();

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (GameManager.Instance.State != GameState.Playing)
            return;

        timer += Time.deltaTime;

        if (timer >= cycleTime)
        {
            timer = 0f;
            ToggleCycle();
        }
    }

    private void ToggleCycle()
    {
        IsNight = !IsNight;

        if (audioSource != null)
        {
            if (IsNight)
                audioSource.PlayOneShot(dayToNightClip);
            else
                audioSource.PlayOneShot(nightToDayClip);
        }

        foreach (var room in rooms)
            room.SetLights(!IsNight);

        if (IsNight)
            MonsterManager.Instance.EnableMonster();
        else
            MonsterManager.Instance.DisableMonster();

        if (!IsNight)
        {
            QuotaManager.Instance.EndOfNight();
        }
    }

    public void RegisterRooms(List<RoomDataHolder> newRooms)
    {
        rooms = newRooms;
    }
}