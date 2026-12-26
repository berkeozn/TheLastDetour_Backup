using UnityEngine;

public class NPCVision : MonoBehaviour
{
    [Header("Vision Settings")]
    [SerializeField] private Transform eyePoint;
    [SerializeField] private Transform player;

    [SerializeField] private float viewDistance = 12f;

    [Range(0f, 360f)]
    [SerializeField] private float viewAngle = 100f;

    [SerializeField] private LayerMask obstacleMask;

    public bool CanSeePlayer { get; private set; }
    private void Update()
    {
        bool previousVision = CanSeePlayer;

        CanSeePlayer = CheckVision();

        if (CanSeePlayer != previousVision)
        {
            Debug.Log(CanSeePlayer
                ? "Oyuncu görüldü!"
                : "Oyuncu kaybedildi!");
        }
    }

    private bool CheckVision()
    {
        if (player == null || eyePoint == null)
            return false;

        Vector3 directionToPlayer =
            player.position - eyePoint.position;

        float distanceToPlayer = directionToPlayer.magnitude;

        // 1. Mesafe kontrolü
        if (distanceToPlayer > viewDistance)
            return false;

        // 2. Görüş açısı kontrolü
        float angle = Vector3.Angle(
            eyePoint.forward,
            directionToPlayer
        );

        if (angle > viewAngle / 2f)
            return false;

        // 3. Duvar ve engel kontrolü
        if (Physics.Raycast(
            eyePoint.position,
            directionToPlayer.normalized,
            distanceToPlayer,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }
    public bool HasClearLineToPlayer()
{
    if (player == null || eyePoint == null)
        return false;

    return !Physics.Linecast(
        eyePoint.position,
        player.position,
        obstacleMask,
        QueryTriggerInteraction.Ignore
    );
}
}