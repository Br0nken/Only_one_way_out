using UnityEngine;

public class QuotaTerminal : MonoBehaviour, IInteractable
{
    public string InteractionText => "Открыть терминал [F]";

    public bool CanInteract(PlayerManager player) => true;

    public void Interact(PlayerManager player)
    {
        QuotaUI.Instance.Show(player);
    }
}