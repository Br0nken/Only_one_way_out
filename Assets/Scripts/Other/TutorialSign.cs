using UnityEngine;
using TMPro;

public class TutorialSign : MonoBehaviour, IInteractable
{
    [TextArea(3, 10)]
    [SerializeField] private string message = "Введите текст подсказки здесь";

    public string InteractionText => "Прочитать [F]";

    public bool CanInteract(PlayerManager player) => true;

    public void Interact(PlayerManager player)
    {
        TutorialSignUI.Instance.Show(message, player);
    }
}