using UnityEngine;
using UnityEngine.UI;

public class PlayPanelUI : MonoBehaviour
{
    [SerializeField] private Button continueButton;

    private void OnEnable()
    {
        continueButton.interactable = SaveManager.HasSave();
    }
}