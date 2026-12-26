using UnityEngine;
using System;
using System.IO;

public static class SaveManager
{
    private static string SavePath =>
        Path.Combine(
            Application.persistentDataPath,
            "savegame.json"
        );

    public static bool HasSave()
    {
        return File.Exists(SavePath);
    }

    public static bool SaveGame(SaveData data)
    {
        if (data == null ||
            string.IsNullOrWhiteSpace(data.checkpointName) ||
            data.currentHealth <= 0)
        {
            Debug.LogError("Geçersiz kayıt verisi!");
            return false;
        }

        try
        {
            data.saveDate = DateTime.Now.ToString(
                "dd.MM.yyyy HH:mm:ss"
            );

            string json = JsonUtility.ToJson(data, true);

            string tempPath = SavePath + ".tmp";

            File.WriteAllText(tempPath, json);

            if (File.Exists(SavePath))
            {
                File.Replace(tempPath, SavePath, null);
            }
            else
            {
                File.Move(tempPath, SavePath);
            }

            Debug.Log("Oyun kaydedildi: " + SavePath);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Kayıt hatası: " + e.Message);
            return false;
        }
    }

    public static SaveData LoadGame()
    {
        if (!HasSave())
            return null;

        try
        {
            string json = File.ReadAllText(SavePath);

            SaveData data =
                JsonUtility.FromJson<SaveData>(json);

            if (data == null ||
                data.saveVersion != 1 ||
                string.IsNullOrWhiteSpace(data.checkpointName) ||
                data.currentHealth <= 0)
            {
                Debug.LogWarning("Kayıt dosyası geçersiz!");
                return null;
            }

            return data;
        }
        catch (Exception e)
        {
            Debug.LogError("Yükleme hatası: " + e.Message);
            return null;
        }
    }

    public static bool DeleteSave()
    {
        try
        {
            if (HasSave())
            {
                File.Delete(SavePath);
                Debug.Log("Kayıt silindi.");
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Kayıt silinemedi: " + e.Message);
            return false;
        }
    }
}