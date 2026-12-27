using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string gameScene = "SampleScene";

    private bool showSettings;
    private bool showConfirmation;
    private bool hasSave;

    private float volume;
    private float sensitivity;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        volume = PlayerPrefs.GetFloat("Volume", 1f);
        sensitivity = PlayerPrefs.GetFloat("Sensitivity", 0.1f);

        AudioListener.volume = volume;

        hasSave = SaveManager.LoadGame() != null;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (showConfirmation)
            {
                showConfirmation = false;
            }
            else if (showSettings)
            {
                SaveSettings();
                showSettings = false;
            }
        }
    }

    private void RequestNewGame()
    {
        if (SaveManager.HasSave())
        {
            showConfirmation = true;
        }
        else
        {
            StartNewGame();
        }
    }

    private void StartNewGame()
    {
        if (!SaveManager.DeleteSave())
            return;

        GameSaveController.ShouldLoadGame = false;

        SaveSettings();

        Time.timeScale = 1f;

        SceneManager.LoadScene(gameScene);
    }

    private void ContinueGame()
    {
        if (!hasSave)
            return;

        GameSaveController.ShouldLoadGame = true;

        SaveSettings();

        Time.timeScale = 1f;

        SceneManager.LoadScene(gameScene);
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetFloat("Volume", volume);
        PlayerPrefs.SetFloat("Sensitivity", sensitivity);
        PlayerPrefs.Save();

        AudioListener.volume = volume;
    }

    private void QuitGame()
    {
        SaveSettings();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnGUI()
    {
        Color oldColor = GUI.color;

        GUI.color = new Color(0.025f, 0.025f, 0.035f);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        float width = Screen.width;
        float height = Screen.height;

        float buttonWidth = width * 0.25f;
        float buttonHeight = height * 0.065f;
        float spacing = height * 0.02f;

        float x = (width - buttonWidth) / 2f;
        float y = height * 0.40f;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);

        titleStyle.fontSize =
            Mathf.RoundToInt(height * 0.075f);

        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;

        titleStyle.normal.textColor =
            new Color(0.75f, 0.08f, 0.08f);

        GUIStyle buttonStyle =
            new GUIStyle(GUI.skin.button);

        buttonStyle.fontSize =
            Mathf.RoundToInt(height * 0.025f);

        buttonStyle.alignment = TextAnchor.MiddleCenter;

        GUIStyle labelStyle =
            new GUIStyle(GUI.skin.label);

        labelStyle.fontSize =
            Mathf.RoundToInt(height * 0.023f);

        labelStyle.alignment = TextAnchor.MiddleCenter;
        labelStyle.normal.textColor = Color.white;

        // Yeni oyun onay ekranı
        if (showConfirmation)
        {
            GUI.Label(
                new Rect(0, height * 0.20f, width, height * 0.12f),
                "EMİN MİSİN?",
                titleStyle
            );

            GUI.Label(
                new Rect(0, height * 0.33f, width, height * 0.10f),
                "Mevcut oyun kaydın silinecek.",
                labelStyle
            );

            y = height * 0.48f;

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Evet, Yeni Oyun Başlat",
                buttonStyle))
            {
                StartNewGame();
            }

            y += buttonHeight + spacing;

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Vazgeç",
                buttonStyle))
            {
                showConfirmation = false;
            }
        }

        // Ana menü
        else if (!showSettings)
        {
            GUI.Label(
                new Rect(0, height * 0.15f, width, height * 0.15f),
                "THE LAST DETOUR",
                titleStyle
            );

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Yeni Oyun",
                buttonStyle))
            {
                RequestNewGame();
            }

            y += buttonHeight + spacing;

            GUI.enabled = hasSave;

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Devam Et",
                buttonStyle))
            {
                ContinueGame();
            }

            GUI.enabled = true;

            y += buttonHeight + spacing;

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Ayarlar",
                buttonStyle))
            {
                showSettings = true;
            }

            y += buttonHeight + spacing;

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Çıkış",
                buttonStyle))
            {
                QuitGame();
            }
        }

        // Ayarlar
        else
        {
            GUI.Label(
                new Rect(0, height * 0.15f, width, height * 0.15f),
                "AYARLAR",
                titleStyle
            );

            GUI.Label(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Ses Seviyesi: " +
                Mathf.RoundToInt(volume * 100f) + "%",
                labelStyle
            );

            y += buttonHeight;

            volume = GUI.HorizontalSlider(
                new Rect(x, y, buttonWidth, 30f),
                volume,
                0f,
                1f
            );

            AudioListener.volume = volume;

            y += buttonHeight;

            GUI.Label(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Fare Hassasiyeti: " +
                sensitivity.ToString("F2"),
                labelStyle
            );

            y += buttonHeight;

            sensitivity = GUI.HorizontalSlider(
                new Rect(x, y, buttonWidth, 30f),
                sensitivity,
                0.01f,
                0.5f
            );

            y += buttonHeight * 1.5f;

            if (GUI.Button(
                new Rect(x, y, buttonWidth, buttonHeight),
                "Kaydet ve Geri Dön",
                buttonStyle))
            {
                SaveSettings();
                showSettings = false;
            }
        }

        GUI.color = oldColor;
    }
}