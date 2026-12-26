using UnityEngine;
using System.Collections.Generic;

public class GameSaveController : MonoBehaviour
{
    public static event System.Action OnGameSaved;
    [Header("Player References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerInventory inventory;

    [Header("Puzzle References")]
    [SerializeField] private SwitchPuzzleManager mazePuzzle;
    [SerializeField] private ChildRoomDoor childRoomDoor;
    [SerializeField] private SafeInteraction restaurantSafe;
    [SerializeField] private ParkingGate parkingGate;
    [SerializeField] private ParkingEscapeController parkingEscape;

    private ReadableNote[] notes;

    private void Awake()
    {
        notes = FindObjectsByType<ReadableNote>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
    }

    public void SaveProgress(Transform checkpoint)
    {
        if (checkpoint == null ||
            playerHealth == null ||
            inventory == null ||
            mazePuzzle == null ||
            childRoomDoor == null ||
            restaurantSafe == null ||
            parkingGate == null ||
            parkingEscape == null)
        {
            Debug.LogError(
                "GameSaveController referansları eksik!"
            );

            return;
        }

        if (playerHealth.IsDead)
            return;

        SaveData data = new SaveData();

        // Checkpoint
        data.checkpointName = checkpoint.name;

        // Oyuncu
        data.currentHealth = playerHealth.CurrentHealth;

        // Envanter
        data.hasTeddyBear = inventory.HasTeddyBear;
        data.hasWeddingRing = inventory.HasWeddingRing;
        data.hasCarKey = inventory.HasCarKey;

        // Labirent
        data.mazePuzzleCompleted = mazePuzzle.IsCompleted;
        data.childRoomDoorOpen = childRoomDoor.IsOpen;

        // Restoran
        data.safeUnlocked = restaurantSafe.IsUnlocked;

        List<string> readNotes = new List<string>();

        foreach (ReadableNote note in notes)
        {
            if (note != null && note.HasBeenRead)
            {
                readNotes.Add(note.gameObject.name);
            }
        }

        data.readNotes = readNotes.ToArray();

        // Otopark
        data.parkingGateOpen = parkingGate.IsOpen;
        data.escapeStarted = parkingEscape.EscapeStarted;

        // Dosyaya kaydet
        if (SaveManager.SaveGame(data))
        {
            OnGameSaved?.Invoke();
            Debug.Log(
                "Otomatik kayıt tamamlandı: " +
                checkpoint.name
            );
        }
    }
    public bool LoadProgress()
{
    SaveData data = SaveManager.LoadGame();

    if (data == null)
    {
        Debug.LogWarning("Geçerli kayıt bulunamadı!");
        return false;
    }

    CheckpointManager checkpointManager =
        FindFirstObjectByType<CheckpointManager>();

    if (checkpointManager == null ||
        playerHealth == null ||
        inventory == null ||
        mazePuzzle == null ||
        childRoomDoor == null ||
        restaurantSafe == null ||
        parkingGate == null ||
        parkingEscape == null)
    {
        Debug.LogError("Yükleme referansları eksik!");
        return false;
    }

    // Checkpoint
    if (!checkpointManager.LoadCheckpoint(data.checkpointName))
        return false;

    // Oyuncu canı
    playerHealth.LoadHealth(data.currentHealth);

    // Envanter
    inventory.LoadInventory(
        data.hasTeddyBear,
        data.hasWeddingRing,
        data.hasCarKey
    );

    // Labirent bulmacası
    mazePuzzle.LoadPuzzle(data.mazePuzzleCompleted);

    SwitchInteraction[] switches =
        FindObjectsByType<SwitchInteraction>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

    foreach (SwitchInteraction currentSwitch in switches)
    {
        currentSwitch.LoadSwitch(data.mazePuzzleCompleted);
    }

    // Çocuk odası
    childRoomDoor.LoadDoor(data.childRoomDoorOpen);

    // Restoran kasası
    restaurantSafe.LoadSafe(
        data.safeUnlocked,
        data.hasWeddingRing
    );

    // Okunmuş notlar
    foreach (ReadableNote note in notes)
    {
        if (note == null)
            continue;

        bool wasRead = data.readNotes != null &&
            System.Array.Exists(
                data.readNotes,
                name => name == note.gameObject.name
            );

        note.LoadNote(wasRead);
    }

    // Otopark kapısı
    parkingGate.LoadGate(data.parkingGateOpen);

    // Toplanmış eşyalar
    CollectibleItem[] items =
        FindObjectsByType<CollectibleItem>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

    foreach (CollectibleItem item in items)
    {
        item.LoadItem(inventory);
    }

    // Otopark kaçışı
    parkingEscape.LoadEscape(
        data.escapeStarted && data.hasCarKey
    );

    Debug.Log("Oyun başarıyla yüklendi!");
    Debug.Log("Checkpoint: " + data.checkpointName);
    Debug.Log("Kayıt tarihi: " + data.saveDate);

    return true;
}

[ContextMenu("TEST - Kaydı Yükle")]
private void TestLoadGame()
{
    if (Application.isPlaying)
        LoadProgress();
}
public static bool ShouldLoadGame = false;

private void Start()
{
    if (ShouldLoadGame)
    {
        ShouldLoadGame = false;

        if (!LoadProgress())
        {
            Debug.LogError("Kayıt yüklenemedi!");
        }
    }
}
}