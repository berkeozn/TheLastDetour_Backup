using UnityEngine;
using System;

public class PlayerInventory : MonoBehaviour
{
    public enum ItemType
    {
        TeddyBear,
        WeddingRing,
        CarKey
    }

    [Header("Collected Items")]
    [SerializeField] private bool hasTeddyBear;
    [SerializeField] private bool hasWeddingRing;
    [SerializeField] private bool hasCarKey;

    public bool HasTeddyBear => hasTeddyBear;
    public bool HasWeddingRing => hasWeddingRing;
    public bool HasCarKey => hasCarKey;

    public bool HasAllItems =>
        hasTeddyBear && hasWeddingRing && hasCarKey;

    public event Action<ItemType> OnItemCollected;

    public void AddItem(ItemType item)
    {
        if (HasItem(item))
            return;

        switch (item)
        {
            case ItemType.TeddyBear:
                hasTeddyBear = true;
                Debug.Log("Oyuncak ayı alındı!");
                break;

            case ItemType.WeddingRing:
                hasWeddingRing = true;
                Debug.Log("Alyans alındı!");
                break;

            case ItemType.CarKey:
                hasCarKey = true;
                Debug.Log("Araba anahtarı alındı!");
                break;

            default:
                return;
        }

        OnItemCollected?.Invoke(item);

        if (HasAllItems)
            Debug.Log("Bütün eşyalar toplandı!");
    }

    public bool HasItem(ItemType item)
    {
        switch (item)
        {
            case ItemType.TeddyBear:
                return hasTeddyBear;

            case ItemType.WeddingRing:
                return hasWeddingRing;

            case ItemType.CarKey:
                return hasCarKey;

            default:
                return false;
        }
    }
    public void RemoveCarKey()
{
    hasCarKey = false;

    Debug.Log("Araba anahtarı envanterden çıkarıldı.");
}
public void LoadInventory(
    bool teddyBear,
    bool weddingRing,
    bool carKey)
{
    hasTeddyBear = teddyBear;
    hasWeddingRing = weddingRing;
    hasCarKey = carKey;
}
}