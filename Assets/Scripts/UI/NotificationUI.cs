using UnityEngine;
using System.Collections.Generic;

public class NotificationUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;

    [Header("Notification Settings")]
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float fadeDuration = 1f;

    private Queue<string> notifications = new Queue<string>();

    private string currentMessage = "";
    private float timer;
    private bool isShowing;

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnItemCollected += OnItemCollected;

        GameSaveController.OnGameSaved += OnGameSaved;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnItemCollected -= OnItemCollected;

        GameSaveController.OnGameSaved -= OnGameSaved;
    }

    private void OnItemCollected(PlayerInventory.ItemType item)
    {
        switch (item)
        {
            case PlayerInventory.ItemType.TeddyBear:
                ShowNotification("Oyuncak Ayı alındı.");
                break;

            case PlayerInventory.ItemType.WeddingRing:
                ShowNotification("Alyans alındı.");
                break;

            case PlayerInventory.ItemType.CarKey:
                ShowNotification("Araba Anahtarı alındı.");
                break;
        }
    }

    private void OnGameSaved()
    {
        ShowNotification("Oyun kaydedildi.");
    }

    public void ShowNotification(string message)
    {
        notifications.Enqueue(message);
    }

    private void Update()
    {
        if (!isShowing && notifications.Count > 0)
        {
            currentMessage = notifications.Dequeue();

            timer = displayDuration + fadeDuration;
            isShowing = true;
        }

        if (!isShowing)
            return;

        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            isShowing = false;
            currentMessage = "";
        }
    }

    private void OnGUI()
    {
        if (!isShowing || Time.timeScale == 0f)
            return;

        float alpha = fadeDuration > 0f
            ? Mathf.Clamp01(timer / fadeDuration)
            : 1f;

        Color oldColor = GUI.color;

        float width = Screen.width * 0.24f;
        float height = Screen.height * 0.06f;

        float x = Screen.width - width - Screen.width * 0.03f;
        float y = Screen.height - height - Screen.height * 0.06f;

        // Arka plan
        GUI.color = new Color(0f, 0f, 0f, 0.75f * alpha);

        GUI.DrawTexture(
            new Rect(x, y, width, height),
            Texture2D.whiteTexture
        );

        // Altın renkli yan çizgi
        GUI.color = new Color(1f, 0.75f, 0.35f, alpha);

        GUI.DrawTexture(
            new Rect(x, y, 4f, height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle style = new GUIStyle(GUI.skin.label);

        style.fontSize =
            Mathf.RoundToInt(Screen.height * 0.021f);

        style.alignment = TextAnchor.MiddleCenter;

        style.normal.textColor =
            new Color(1f, 0.85f, 0.55f, alpha);

        GUI.Label(
            new Rect(x, y, width, height),
            currentMessage,
            style
        );

        GUI.color = oldColor;
    }

    [ContextMenu("TEST - Eşya Bildirimi")]
    private void TestItemNotification()
    {
        if (Application.isPlaying)
            ShowNotification("Oyuncak Ayı alındı.");
    }

    [ContextMenu("TEST - Kayıt Bildirimi")]
    private void TestSaveNotification()
    {
        if (Application.isPlaying)
            ShowNotification("Oyun kaydedildi.");
    }
}