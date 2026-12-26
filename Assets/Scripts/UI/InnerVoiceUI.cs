using UnityEngine;
using System.Collections;

public class InnerVoiceUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Subtitle Settings")]
    [SerializeField] private float fadeDuration = 0.8f;
    [SerializeField] private float displayDuration = 4f;

    [Header("Story Lines")]
    [TextArea]
    [SerializeField] private string teddyBearLine =
        "Bunu yanından hiç ayırmazdı... O gece de elindeydi.";

    [TextArea]
    [SerializeField] private string weddingRingLine =
        "Bana anahtarları vermemi söylemişti... Neden onu dinlemedim?";

    [TextArea]
    [SerializeField] private string carKeyLine =
        "Sadece birkaç kadehti... Eve kadar gidebileceğimi sanmıştım.";

    private string currentText = "";
    private float alpha;
    private Coroutine subtitleRoutine;

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnItemCollected += OnItemCollected;

        if (playerHealth != null)
            playerHealth.OnPlayerDied += ClearSubtitle;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnItemCollected -= OnItemCollected;

        if (playerHealth != null)
            playerHealth.OnPlayerDied -= ClearSubtitle;

        ClearSubtitle();
    }

    private void OnItemCollected(PlayerInventory.ItemType item)
    {
        switch (item)
        {
            case PlayerInventory.ItemType.TeddyBear:
                ShowSubtitle(teddyBearLine);
                break;

            case PlayerInventory.ItemType.WeddingRing:
                ShowSubtitle(weddingRingLine);
                break;

            case PlayerInventory.ItemType.CarKey:
                ShowSubtitle(carKeyLine);
                break;
        }
    }

    public void ShowSubtitle(string text)
    {
        ClearSubtitle();

        subtitleRoutine = StartCoroutine(
            SubtitleSequence(text)
        );
    }

    private IEnumerator SubtitleSequence(string text)
    {
        currentText = text;

        float timer = 0f;

        // Yavaşça görünür.
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            alpha = Mathf.Clamp01(timer / fadeDuration);

            yield return null;
        }

        alpha = 1f;

        yield return new WaitForSeconds(displayDuration);

        timer = 0f;

        // Yavaşça kaybolur.
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            alpha = 1f - Mathf.Clamp01(timer / fadeDuration);

            yield return null;
        }

        alpha = 0f;
        currentText = "";
        subtitleRoutine = null;
    }

    public void ClearSubtitle()
    {
        if (subtitleRoutine != null)
            StopCoroutine(subtitleRoutine);

        subtitleRoutine = null;
        currentText = "";
        alpha = 0f;
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(currentText) ||
            Time.timeScale == 0f)
            return;

        Color oldColor = GUI.color;

        GUIStyle style = new GUIStyle(GUI.skin.label);

        style.fontSize =
            Mathf.RoundToInt(Screen.height * 0.026f);

        style.fontStyle = FontStyle.Italic;
        style.alignment = TextAnchor.MiddleCenter;
        style.wordWrap = true;

        Rect textRect = new Rect(
            Screen.width * 0.15f,
            Screen.height * 0.79f,
            Screen.width * 0.70f,
            Screen.height * 0.09f
        );

        // Yazı gölgesi
        style.normal.textColor =
            new Color(0f, 0f, 0f, alpha);

        Rect shadowRect = textRect;
        shadowRect.x += 2f;
        shadowRect.y += 2f;

        GUI.Label(shadowRect, currentText, style);

        // Ana yazı
        style.normal.textColor =
            new Color(1f, 0.96f, 0.88f, alpha);

        GUI.Label(textRect, currentText, style);

        GUI.color = oldColor;
    }

    [ContextMenu("TEST - Oyuncak Ayı")]
    private void TestBear()
    {
        if (Application.isPlaying)
            ShowSubtitle(teddyBearLine);
    }

    [ContextMenu("TEST - Alyans")]
    private void TestRing()
    {
        if (Application.isPlaying)
            ShowSubtitle(weddingRingLine);
    }

    [ContextMenu("TEST - Araba Anahtarı")]
    private void TestKey()
    {
        if (Application.isPlaying)
            ShowSubtitle(carKeyLine);
    }
}