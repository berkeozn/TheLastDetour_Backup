using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform startingCheckpoint;
    [SerializeField] private GameSaveController saveController;

    [Header("Current Checkpoint")]
    [SerializeField] private Transform currentCheckpoint;

    public Transform CurrentCheckpoint => currentCheckpoint;

    private void Awake()
    {
        if (player == null || startingCheckpoint == null)
        {
            Debug.LogError("Checkpoint referansları eksik!");
            enabled = false;
            return;
        }

        currentCheckpoint = startingCheckpoint;

        Debug.Log("Başlangıç checkpoint: " +
            currentCheckpoint.name);
    }

    public bool IsPlayer(Transform target)
    {
        return target == player || target.IsChildOf(player);
    }

    public void SetCheckpoint(Transform checkpoint)
    {
        if (checkpoint == null ||
            checkpoint == currentCheckpoint)
            return;

        currentCheckpoint = checkpoint;

        Debug.Log("Checkpoint kaydedildi: " +
            currentCheckpoint.name);

        // Otomatik kayıt
        if (saveController != null)
        {
            saveController.SaveProgress(currentCheckpoint);
        }
        else
        {
            Debug.LogWarning("Save Controller atanmamış!");
        }
    }

    public void RespawnPlayer()
    {
        if (currentCheckpoint == null || player == null)
            return;

        CharacterController controller =
            player.GetComponent<CharacterController>();

        bool wasEnabled =
            controller != null && controller.enabled;

        if (wasEnabled)
            controller.enabled = false;

        player.SetPositionAndRotation(
            currentCheckpoint.position,
            currentCheckpoint.rotation
        );

        if (wasEnabled)
            controller.enabled = true;

        Debug.Log("Checkpoint'e dönüldü: " +
            currentCheckpoint.name);
    }

    [ContextMenu("TEST - Checkpoint'e Dön")]
    private void TestRespawn()
    {
        if (Application.isPlaying)
            RespawnPlayer();
    }
    public bool LoadCheckpoint(string checkpointName)
{
    CheckpointTrigger[] checkpoints =
        FindObjectsByType<CheckpointTrigger>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

    foreach (CheckpointTrigger checkpoint in checkpoints)
    {
        if (checkpoint.gameObject.name == checkpointName)
        {
            currentCheckpoint = checkpoint.transform;
            RespawnPlayer();
            return true;
        }
    }

    Debug.LogWarning("Checkpoint bulunamadı: " + checkpointName);
    return false;
}
}