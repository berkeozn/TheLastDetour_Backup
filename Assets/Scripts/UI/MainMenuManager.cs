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
        DetourSoundBus.Menu(gameObject);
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
        DetourMenuView.Begin(false,showConfirmation?"EMİN MİSİN?":showSettings?"AYARLAR":null);
        try {
            if(showConfirmation){
                DetourMenuView.Note("Mevcut oyun kaydın silinecek.");
                if(DetourMenuView.Button("Evet, Yeni Oyun Başlat",0)) StartNewGame();
                if(DetourMenuView.Button("Vazgeç",1)) showConfirmation=false;
            }else if(showSettings){
                volume=DetourMenuView.Slider(0,"Ses seviyesi   "+Mathf.RoundToInt(volume*100)+"%",volume,0,1);
                AudioListener.volume=volume;
                sensitivity=DetourMenuView.Slider(1,"Fare hassasiyeti   "+sensitivity.ToString("F2"),sensitivity,.01f,.5f);
                if(DetourMenuView.Button("Kaydet ve Geri Dön",3)){SaveSettings();showSettings=false;}
            }else{
                if(DetourMenuView.Button("Yeni Oyun",0))RequestNewGame();
                if(DetourMenuView.Button("Devam Et",1,hasSave))ContinueGame();
                if(DetourMenuView.Button("Ayarlar",2))showSettings=true;
                if(DetourMenuView.Button("Çıkış",3))QuitGame();
            }
        }finally{DetourMenuView.End();}
    }
}
