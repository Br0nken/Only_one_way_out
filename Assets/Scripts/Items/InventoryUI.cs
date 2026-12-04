using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] GameObject _slotPrefab;
    [SerializeField] Sprite _placeholderIcon;
    [SerializeField] Transform _slotsParent;

    [SerializeField] Sprite _selectionHighlight;
    [SerializeField] Sprite _notSelectionHighlight;

    List<Image> _slotIcons = new List<Image>();
    List<Image> _slotImages = new List<Image>();
    Inventory _inventory;
    PlayerManager _playerManager;

    private void Start()
    {
        _playerManager = GetComponentInParent<PlayerManager>();
        _inventory = _playerManager.inventory;
        InitializeSlots();
    }

    private void InitializeSlots()
    {
        foreach (Transform child in _slotsParent)
        {
            Destroy(child.gameObject);
        }
        _slotIcons.Clear();
        _slotImages.Clear();

        for (int i = 0; i < _inventory.MaxSlots; i++)
        {
            var slot = Instantiate(_slotPrefab, _slotsParent);

            var slotImages = slot.GetComponent<Image>();
            _slotImages.Add(slotImages);

            var icon = slot.transform.Find("Icon").GetComponent<Image>();
            _slotIcons.Add(icon);

            var countText = slot.transform.Find("Count").GetComponent<TMP_Text>();
            countText.text = "";

            var countBG = slot.transform.Find("Panel").GetComponent<Image>();
            if (countBG != null)
            {
                countBG.enabled = false;
            }
        }
    }

    public void UpdateUI()
    {
        for (int i = 0; i < _inventory.MaxSlots; i++)
        {
            var slot = (i < _inventory.Slots.Count) ? _inventory.Slots[i] : null;
            if (slot != null && !slot.IsEmpty)
            {
                Sprite itemIcon = slot.ItemData != null
                    ? slot.ItemData.icon
                    : (slot.Items[0] != null ? slot.Items[0].Icon : null);

                _slotIcons[i].sprite = itemIcon != null ? itemIcon : _placeholderIcon;
                _slotIcons[i].enabled = true;

                var countText = _slotsParent.GetChild(i).Find("Count").GetComponent<TMP_Text>();
                countText.text = slot.CurrentStack > 1 ?
                    slot.CurrentStack.ToString() : "";

                var countBG = _slotsParent.GetChild(i).Find("Panel").GetComponent<Image>();
                if (slot.CurrentStack > 1)
                {
                    countBG.enabled = true;
                }
                else
                {
                    countBG.enabled = false;
                }
            }
            else
            {
                _slotIcons[i].sprite = _placeholderIcon;
                _slotIcons[i].enabled = true;

                _slotsParent.GetChild(i).Find("Panel").GetComponent<Image>().enabled = false;
                _slotsParent.GetChild(i).Find("Count").GetComponent<TMP_Text>().text = "";
            }

            _slotImages[i].sprite = (_playerManager.playerInteractor.CurrentSlot == i)
                ? _selectionHighlight
                : _notSelectionHighlight;
        }
    }
}