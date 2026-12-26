using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CheckpointTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CheckpointManager checkpointManager;

    private void OnTriggerEnter(Collider other)
    {
        if (checkpointManager == null)
            return;

        if (!checkpointManager.IsPlayer(other.transform))
            return;

        checkpointManager.SetCheckpoint(transform);
    }
}