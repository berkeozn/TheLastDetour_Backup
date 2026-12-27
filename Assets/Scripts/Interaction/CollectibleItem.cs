using UnityEngine;

public class CollectibleItem : MonoBehaviour, IInteractable
{
    [Header("Item Settings")]
    [SerializeField] private PlayerInventory.ItemType itemType;

    [SerializeField] private string itemName;

    [Header("References")]
    [SerializeField] private PlayerInventory inventory;

    private bool isCollected;

    public string GetInteractionText()
    {
        return "[F] " + itemName + " al";
    }

    public void Interact()
    {
        if (isCollected)
            return;

        if (inventory == null)
        {
            Debug.LogError("Player Inventory atanmamış!", this);
            return;
        }

        if (inventory.HasItem(itemType))
            return;

        isCollected = true;

        inventory.AddItem(itemType);
        DetourSoundBus.Play("memory",.32f);

        gameObject.SetActive(false);
    }
    public void ResetCollectible()
{
    isCollected = false;
    gameObject.SetActive(true);
}
public void LoadItem(PlayerInventory savedInventory)
{
    isCollected = savedInventory.HasItem(itemType);

    if (isCollected)
    {
        gameObject.SetActive(false);
    }
    else if (itemType != PlayerInventory.ItemType.WeddingRing)
    {
        gameObject.SetActive(true);
    }
}
}