using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float interactionDistance = 2f;
    [SerializeField] private LayerMask interactionMask = ~0;

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            Debug.Log("F tuşuna basıldı!");

            CheckInteraction();
        }
    }

    private void CheckInteraction()
    {
        if (cameraTransform == null)
        {
            Debug.LogError("Kamera atanmamış!");
            return;
        }

        if (Physics.Raycast(
            cameraTransform.position,
            cameraTransform.forward,
            out RaycastHit hit,
            interactionDistance,
            interactionMask,
            QueryTriggerInteraction.Ignore))
        {
            Debug.Log("Algılanan nesne: " + hit.collider.name);

            IInteractable interactable =
                hit.collider.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                Debug.Log("Etkileşim başlatıldı!");
                interactable.Interact();
            }
            else
            {
                Debug.Log("Nesne etkileşime uygun değil!");
            }
        }
        else
        {
            Debug.Log("Hiçbir nesne algılanmadı!");
        }
    }
}