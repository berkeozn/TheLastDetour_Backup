using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform startingCheckpoint;

    [Header("Current Checkpoint")]
    [SerializeField] private Transform currentCheckpoint;

    public Transform CurrentCheckpoint => currentCheckpoint;

    private void Awake()
    {
        if (player == null || startingCheckpoint == null)
        {
            Debug.LogError("Checkpoint referansları eksik!", this);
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
}