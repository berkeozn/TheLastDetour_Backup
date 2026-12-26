using UnityEngine;

public class FirstAidCabinet : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;

    public string GetInteractionText()
    {
        if (playerHealth == null)
            return "";

        if (playerHealth.IsFullHealth)
            return "Canın zaten dolu";

        return "[F] İlk yardım dolabını kullan";
    }

    public void Interact()
    {
        if (playerHealth == null)
        {
            Debug.LogError("Player Health atanmamış!", this);
            return;
        }

        if (playerHealth.IsDead)
            return;

        if (playerHealth.IsFullHealth)
        {
            Debug.Log("Canın zaten dolu!");
            return;
        }

        playerHealth.HealFull();

        Debug.Log("İlk yardım dolabı kullanıldı.");
    }
}