using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(NPCVision))]
public class WitnessAI : MonoBehaviour
{
    public enum WitnessState
    {
        Idle,
        Patrol,
        Suspicious,
        Alert,
        Flee
    }

    [Header("Current State")]
    [SerializeField] private WitnessState currentState =
        WitnessState.Idle;

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private BoxCollider patrolZone;

    [Header("Patrol Settings")]
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float patrolRadius = 16f;
    [SerializeField] private float idleDuration = 3f;

    [Header("Detection Settings")]
    [SerializeField] private float suspicionDuration = 1.5f;
    [SerializeField] private float alertRadius = 40f;
    [SerializeField] private float alertCooldown = 12f;

    [Header("Flee Settings")]
    [SerializeField] private float fleeSpeed = 5f;
    [SerializeField] private float fleeDistance = 8f;
    [SerializeField] private float dangerDistance = 3f;

    private NavMeshAgent agent;
    private NPCVision vision;
    private NavMeshPath path;

    private Vector3 spawnPosition;
    private float stateTimer;
    private float nextAlertTime;
    private float nextFleeAttempt;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<NPCVision>();
        path = new NavMeshPath();
    }

    private void Start()
    {
        if (player == null || patrolZone == null)
        {
            Debug.LogError("Witness referansları eksik!");
            enabled = false;
            return;
        }

        spawnPosition = transform.position;
        agent.speed = patrolSpeed;

        if (agent.isOnNavMesh)
        {
            EnterIdle();
        }
    }

    private void LateUpdate()
    {
        if (!agent.isOnNavMesh)
            return;

        float distanceToPlayer = Vector3.Distance(
            transform.position,
            player.position
        );

        // Oyuncu çok yaklaştığında kaç.
        if (vision.CanSeePlayer &&
            distanceToPlayer <= dangerDistance &&
            currentState != WitnessState.Flee &&
            Time.time >= nextFleeAttempt)
        {
            StartFlee();
        }

        // Oyuncu görüş alanındaysa şüphelen.
        if (vision.CanSeePlayer &&
            Time.time >= nextAlertTime &&
            (currentState == WitnessState.Idle ||
             currentState == WitnessState.Patrol))
        {
            currentState = WitnessState.Suspicious;

            stateTimer = 0f;
            agent.isStopped = true;

            Debug.Log("Witness şüphelendi!");
        }

        switch (currentState)
        {
            case WitnessState.Idle:
                HandleIdle();
                break;

            case WitnessState.Patrol:
                HandlePatrol();
                break;

            case WitnessState.Suspicious:
                HandleSuspicious();
                break;

            case WitnessState.Alert:
                HandleAlert();
                break;

            case WitnessState.Flee:
                HandleFlee();
                break;
        }
    }

    // IDLE
    private void HandleIdle()
    {
        stateTimer += Time.deltaTime;

        if (stateTimer >= idleDuration)
        {
            stateTimer = 0f;
            GoToRandomPoint();
        }
    }

    private void EnterIdle()
    {
        agent.isStopped = true;
        agent.ResetPath();
        agent.speed = patrolSpeed;

        currentState = WitnessState.Idle;
        stateTimer = 0f;
    }

    // PATROL
    private void HandlePatrol()
    {
        if (agent.pathPending)
            return;

        stateTimer += Time.deltaTime;

        if (!agent.hasPath ||
            agent.pathStatus != NavMeshPathStatus.PathComplete ||
            agent.remainingDistance <= agent.stoppingDistance + 0.1f ||
            stateTimer >= 15f)
        {
            EnterIdle();
        }
    }

    private void GoToRandomPoint()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector2 randomPoint =
                Random.insideUnitCircle * patrolRadius;

            Vector3 targetPosition = spawnPosition +
                new Vector3(randomPoint.x, 0f, randomPoint.y);

            if (!TryCalculatePath(targetPosition, out Vector3 target))
                continue;

            float distance = Vector3.Distance(
                transform.position,
                target
            );

            if (distance < 2f)
                continue;

            if (!agent.SetPath(path))
                continue;

            agent.isStopped = false;
            agent.speed = patrolSpeed;

            currentState = WitnessState.Patrol;
            stateTimer = 0f;

            return;
        }

        EnterIdle();
    }

    // SUSPICIOUS
    private void HandleSuspicious()
    {
        if (!vision.CanSeePlayer)
        {
            Debug.Log("Witness oyuncuyu kaybetti!");

            EnterIdle();
            return;
        }

        stateTimer += Time.deltaTime;

        if (stateTimer >= suspicionDuration)
        {
            currentState = WitnessState.Alert;
            stateTimer = 0f;
        }
    }

    // ALERT
    private void HandleAlert()
    {
        if (!vision.CanSeePlayer)
        {
            EnterIdle();
            return;
        }

        NoiseSystem.MakeNoise(
            player.position,
            alertRadius
        );

        Debug.Log("Witness Hunter'ı uyardı!");

        nextAlertTime = Time.time + alertCooldown;
        DetourSoundBus.Play("alert",.23f);

        EnterIdle();
    }

    // FLEE
    private void StartFlee()
    {
        nextFleeAttempt = Time.time + 0.5f;

        Vector3 fleeDirection =
            transform.position - player.position;

        fleeDirection.y = 0f;

        if (fleeDirection.sqrMagnitude < 0.01f)
        {
            fleeDirection = -transform.forward;
        }

        fleeDirection.Normalize();

        float currentDistance = Vector3.Distance(
            transform.position,
            player.position
        );

        for (int i = 0; i < 20; i++)
        {
            float angle = i == 0
                ? 0f
                : Random.Range(-100f, 100f);

            Vector3 direction =
                Quaternion.Euler(0f, angle, 0f)
                * fleeDirection;

            float distance = Random.Range(
                fleeDistance * 0.5f,
                fleeDistance
            );

            Vector3 targetPosition =
                transform.position + direction * distance;

            if (!TryCalculatePath(targetPosition, out Vector3 target))
                continue;

            float newDistance = Vector3.Distance(
                target,
                player.position
            );

            if (newDistance <= currentDistance + 1f)
                continue;

            if (!agent.SetPath(path))
                continue;

            agent.isStopped = false;
            agent.speed = fleeSpeed;

            currentState = WitnessState.Flee;
            stateTimer = 0f;

            Debug.Log("Witness kaçıyor!");

            return;
        }
    }

    private void HandleFlee()
    {
        if (agent.pathPending)
            return;

        stateTimer += Time.deltaTime;

        if (!agent.hasPath ||
            agent.pathStatus != NavMeshPathStatus.PathComplete ||
            agent.remainingDistance <= agent.stoppingDistance + 0.1f ||
            stateTimer >= 5f)
        {
            Debug.Log("Witness kaçışı tamamladı!");

            EnterIdle();
        }
    }

    // NAVMESH VE BÖLGE KONTROLÜ
    private bool TryCalculatePath(
        Vector3 targetPosition,
        out Vector3 target)
    {
        target = Vector3.zero;

        if (!NavMesh.SamplePosition(
            targetPosition,
            out NavMeshHit hit,
            2f,
            agent.areaMask))
            return false;

        if (!patrolZone.bounds.Contains(hit.position))
            return false;

        if (!agent.CalculatePath(hit.position, path))
            return false;

        if (path.status != NavMeshPathStatus.PathComplete)
            return false;

        if (!IsPathInsideZone(path))
            return false;

        target = hit.position;

        return true;
    }

    private bool IsPathInsideZone(NavMeshPath calculatedPath)
    {
        foreach (Vector3 corner in calculatedPath.corners)
        {
            if (!patrolZone.bounds.Contains(corner))
            {
                return false;
            }
        }

        return true;
    }
}