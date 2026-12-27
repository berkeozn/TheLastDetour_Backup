using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerInteraction interaction;

    private bool showInventory;

    private void Awake()
    {
        if (inventory == null ||
            playerHealth == null ||
            interaction == null)
        {
            Debug.LogError("InventoryUI referansları eksik!");
            enabled = false;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null ||
            playerHealth.IsDead ||
            !interaction.enabled ||
            Time.timeScale == 0f)
        {
            showInventory = false;
            return;
        }

        showInventory = Keyboard.current.tabKey.isPressed;
    }

    private void OnGUI()
    {
        if (!showInventory)
            return;

        Color oldColor = GUI.color;

        float width = Screen.width;
        float height = Screen.height;

        float panelWidth = width * 0.55f;
        float panelHeight = height * 0.35f;

        float panelX = (width - panelWidth) / 2f;
        float panelY = (height - panelHeight) / 2f;

        // Arka plan
        GUI.color = new Color(0f, 0f, 0f, 0.9f);

        GUI.DrawTexture(
            new Rect(panelX, panelY, panelWidth, panelHeight),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);

        titleStyle.fontSize =
            Mathf.RoundToInt(height * 0.035f);

        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(
                panelX,
                panelY + height * 0.02f,
                panelWidth,
                height * 0.06f
            ),
            "HATIRALAR",
            titleStyle
        );

        float slotWidth = panelWidth * 0.27f;
        float slotHeight = panelHeight * 0.50f;
        float spacing = (panelWidth - slotWidth * 3f) / 4f;

        float slotY = panelY + panelHeight * 0.30f;

        DrawItem(
            panelX + spacing,
            slotY,
            slotWidth,
            slotHeight,
            "Oyuncak Ayı",
            inventory.HasTeddyBear
        );

        DrawItem(
            panelX + spacing * 2f + slotWidth,
            slotY,
            slotWidth,
            slotHeight,
            "Alyans",
            inventory.HasWeddingRing
        );

        DrawItem(
            panelX + spacing * 3f + slotWidth * 2f,
            slotY,
            slotWidth,
            slotHeight,
            "Araba Anahtarı",
            inventory.HasCarKey
        );

        int collected = 0;

        if (inventory.HasTeddyBear) collected++;
        if (inventory.HasWeddingRing) collected++;
        if (inventory.HasCarKey) collected++;

        GUIStyle countStyle = new GUIStyle(GUI.skin.label);

        countStyle.fontSize =
            Mathf.RoundToInt(height * 0.02f);

        countStyle.alignment = TextAnchor.MiddleCenter;
        countStyle.normal.textColor = Color.gray;

        GUI.Label(
            new Rect(
                panelX,
                panelY + panelHeight * 0.83f,
                panelWidth,
                height * 0.05f
            ),
            collected + " / 3",
            countStyle
        );

        GUI.color = oldColor;
    }

    private void DrawItem(
        float x,
        float y,
        float width,
        float height,
        string itemName,
        bool collected)
    {
        GUI.color = collected
            ? new Color(0.22f, 0.18f, 0.12f, 1f)
            : new Color(0.08f, 0.08f, 0.08f, 1f);

        GUI.DrawTexture(
            new Rect(x, y, width, height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle itemStyle = new GUIStyle(GUI.skin.label);

        itemStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.022f);

        itemStyle.alignment = TextAnchor.MiddleCenter;
        itemStyle.fontStyle = FontStyle.Bold;

        itemStyle.normal.textColor = collected
            ? new Color(1f, 0.8f, 0.45f)
            : Color.gray;

        GUI.Label(
            new Rect(x, y, width, height),
            collected ? itemName : "???",
            itemStyle
        );
    }
}