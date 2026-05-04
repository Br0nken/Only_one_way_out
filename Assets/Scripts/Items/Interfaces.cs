using UnityEngine;

public interface IPickable
{
    void OnPickup(PlayerManager player);
    void OnDrop(PlayerManager player);
    Sprite Icon { get; }
    bool IsStackable { get; }
    int StackSize { get; }
}

public interface IUseable
{
    void Use(PlayerManager player);
}

public interface IInteractable
{
    string InteractionText { get; }
    void Interact(PlayerManager player);
    bool CanInteract(PlayerManager player);
}

public interface IDamageable
{
    void TakeDamage(float amount);
}

public interface IStunnable
{
    void Stun(float duration);
}