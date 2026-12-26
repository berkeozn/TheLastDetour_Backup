using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float interactionDistance = 2f;
    [SerializeField] private LayerMask interactionMask = ~0;

    [Header("HUD Settings")]
    [SerializeField] private float crosshairSize = 4f;
    [SerializeField] private int textSize = 22;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    private string interactionText = "";
    private GUIStyle textStyle;

    private void Update()
    {
        interactionText = "";

        if (cameraTransform == null)
            return;

        IInteractable target = GetTarget();

        if (target == null)
            return;

        interactionText = target.GetInteractionText();

        if (Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            target.Interact();
            interactionText = "";
        }
    }

    private IInteractable GetTarget()
    {
        int count = Physics.RaycastNonAlloc(
            cameraTransform.position,
            cameraTransform.forward,
            hitBuffer,
            interactionDistance,
            interactionMask,
            QueryTriggerInteraction.Ignore
        );

        RaycastHit[] hits = hitBuffer;

        if (count == hitBuffer.Length)
        {
            hits = Physics.RaycastAll(
                cameraTransform.position,
                cameraTransform.forward,
                interactionDistance,
                interactionMask,
                QueryTriggerInteraction.Ignore
            );

            count = hits.Length;
        }

        Collider closestCollider = null;
        float closestDistance = Mathf.Infinity;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];

            // Oyuncunun kendi colliderlarını görmezden gel.
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestCollider = hit.collider;
            }
        }

        if (closestCollider == null)
            return null;

        return closestCollider.GetComponentInParent<IInteractable>();
    }

    private void OnGUI()
    {
        Color oldColor = GUI.color;

        // Ekranın ortasındaki nokta.
        GUI.color = Color.white;

        GUI.DrawTexture(
            new Rect(
                (Screen.width - crosshairSize) / 2f,
                (Screen.height - crosshairSize) / 2f,
                crosshairSize,
                crosshairSize
            ),
            Texture2D.whiteTexture
        );

        if (!string.IsNullOrEmpty(interactionText))
        {
            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label);
                textStyle.alignment = TextAnchor.MiddleCenter;
                textStyle.normal.textColor = Color.white;
            }

            textStyle.fontSize = textSize;

            float width = textStyle.CalcSize(
                new GUIContent(interactionText)
            ).x + 40f;

            Rect box = new Rect(
                (Screen.width - width) / 2f,
                Screen.height * 0.72f,
                width,
                45f
            );

            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.Label(box, interactionText, textStyle);
        }

        GUI.color = oldColor;
    }

    private void OnDisable()
    {
        interactionText = "";
    }
}