using UnityEngine;
using TMPro;

public class QuotaUI : MonoBehaviour
{
    public static QuotaUI Instance;

    [SerializeField] GameObject panel;

    [Header("Main UI")]
    [SerializeField] GameObject normalContent;
    [SerializeField] GameObject postQuotaContent;

    [SerializeField] TMP_Text quotaText;
    [SerializeField] TMP_Text cycleText;
    [SerializeField] TMP_Text inventoryText;
    [SerializeField] TMP_Text totalValueText;

    [SerializeField] TMP_Text postQuotaText;

    public bool IsOpened => panel.activeInHierarchy;

    private PlayerManager currentPlayer;
    private bool wasPausedBefore; // Запоминаем была ли пауза

    private void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    public void Show(PlayerManager player)
    {
        currentPlayer = player;
        panel.SetActive(true);

        // Запоминаем было ли меню паузы открыто
        wasPausedBefore = PauseManager.Instance != null && PauseManager.Instance.IsPaused;

        player.playerUI.HideUIBars();
        Refresh();
    }

    private void Update()
    {
        if (!panel.activeInHierarchy) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            panel.SetActive(false);
            currentPlayer.playerUI.ShowUIBars();
            GameManager.Instance.ignoreNextEscape = true;
            GameManager.Instance.Resume();
        }
    }

    public void Refresh()
    {
        var quota = QuotaManager.Instance;

        bool quotaDone = quota.CurrentQuota >= quota.RequiredQuota;

        normalContent.SetActive(!quotaDone);
        postQuotaContent.SetActive(quotaDone);

        if (quotaDone)
        {
            postQuotaText.text = "Квота выполнена. Ожидайте завершения цикла (День + Ночь).";
            return;
        }

        quotaText.text = $"{quota.CurrentQuota}/{quota.RequiredQuota}";
        cycleText.text = $"Цикл {quota.CurrentCycle}/{quota.MaxCycles}";

        int total = 0;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        foreach (var slot in currentPlayer.inventory.Slots)
        {
            if (slot == null || slot.IsEmpty) continue;

            var itemData = slot.ItemData != null
                ? slot.ItemData
                : (slot.Items[0] as PickableObject)?.ItemData;
            if (itemData == null) continue;

            int value = itemData.value;
            int count = slot.CurrentStack;

            sb.AppendLine($"{itemData.itemName} ({value}) x{count}");

            total += value * count;
        }

        inventoryText.text = sb.ToString();
        totalValueText.text = $"Всего: {total}";
    }
}