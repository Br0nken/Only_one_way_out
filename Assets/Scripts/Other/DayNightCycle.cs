using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance;

    [Header("Cycle")]
    [SerializeField] private float dayTime = 300f;   // 5 минут день
    [SerializeField] private float nightTime = 120f;  // 2 минуты ночь

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource; // SFX (смена)
    [SerializeField] private AudioSource musicSource;  // фоновая музыка

    [SerializeField] private AudioClip dayToNightClip;
    [SerializeField] private AudioClip nightToDayClip;

    [SerializeField] private AudioClip dayMusic;
    [SerializeField] private AudioClip nightMusic;

    public bool IsNight { get; private set; }

    private float timer;
    private List<RoomDataHolder> rooms = new();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        timer = 0f;
        IsNight = false;
        PlayMusic(IsNight);
    }

    private void Update()
    {
        // Таймер суток стартует только когда уровень готов
        if (LevelGeneratorCoordinator.IsLevelLoading) return;

        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameState.Playing)
            return;

        timer += Time.deltaTime;

        float currentCycleTime = IsNight ? nightTime : dayTime;

        if (timer >= currentCycleTime)
        {
            timer = 0f;
            ToggleCycle();
        }
    }

    private void ToggleCycle()
    {
        IsNight = !IsNight;

        // 1. SFX смены
        if (audioSource != null)
        {
            AudioClip clip = IsNight ? dayToNightClip : nightToDayClip;
            if (clip != null)
                audioSource.PlayOneShot(clip);
        }

        // 2. Свет в комнатах
        foreach (var room in rooms)
        {
            if (room != null)
                room.SetLights(!IsNight);
        }

        // 3. Монстр
        if (MonsterManager.Instance != null)
        {
            if (IsNight)
                MonsterManager.Instance.EnableMonster();
            else
                MonsterManager.Instance.DisableMonster();
        }

        // 4. Квота (только после полного дня+ночи)
        if (!IsNight && QuotaManager.Instance != null)
            QuotaManager.Instance.EndOfNight();

        // 5. Музыка с задержкой под SFX
        StartCoroutine(SwitchMusicWithDelay());
    }

    private IEnumerator SwitchMusicWithDelay()
    {
        yield return new WaitForSeconds(1.5f);
        PlayMusic(IsNight);
    }

    private void PlayMusic(bool night)
    {
        if (musicSource == null) return;

        musicSource.clip = night ? nightMusic : dayMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void RegisterRooms(List<RoomDataHolder> newRooms)
    {
        rooms = newRooms;
    }
}