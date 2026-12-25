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

        RaycastHit[] hits = Physics.RaycastAll(
            cameraTransform.position,
            cameraTransform.forward,
            interactionDistance,
            interactionMask,
            QueryTriggerInteraction.Ignore
        );

        Collider closestCollider = null;
        float closestDistance = Mathf.Infinity;

        foreach (RaycastHit hit in hits)
        {
            // Oyuncunun kendisini ve alt objelerini atla.
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestCollider = hit.collider;
            }
        }

        if (closestCollider == null)
        {
            Debug.Log("Hiçbir nesne algılanmadı!");
            return;
        }

        Debug.Log("Algılanan nesne: " + closestCollider.name);

        IInteractable interactable =
            closestCollider.GetComponentInParent<IInteractable>();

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
}