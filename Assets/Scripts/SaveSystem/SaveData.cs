using System;

[Serializable]
public class SaveData
{
    public int saveVersion = 1;

    // Checkpoint
    public string checkpointName;

    // Oyuncu
    public int currentHealth;

    // Envanter
    public bool hasTeddyBear;
    public bool hasWeddingRing;
    public bool hasCarKey;

    // Labirent
    public bool mazePuzzleCompleted;
    public bool childRoomDoorOpen;

    // Restoran
    public bool safeUnlocked;
    public string[] readNotes = Array.Empty<string>();

    // Otopark
    public bool parkingGateOpen;
    public bool escapeStarted;

    // Kayıt tarihi
    public string saveDate;
}