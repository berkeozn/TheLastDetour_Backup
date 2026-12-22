using UnityEngine;
using UnityEngine.AI;

public class HunterAI : MonoBehaviour
{
    public enum HunterState
    {
        Patrol,
        Investigate,
        Chase,
        Attack,
        Search,
        Return
    }

    [Header("Current State")]
    [SerializeField]
    private HunterState currentState = HunterState.Patrol;
    private HunterPatrol patrol;
    private NPCVision vision;
    private NavMeshAgent agent;

    [Header("Chase Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private float chaseSpeed = 5.5f;

    private Vector3 lastKnownPosition;
    [Header("Search Settings")]
    [SerializeField] private float searchDuration = 5f;
    [SerializeField] private float searchRotationSpeed = 90f;

    private float searchTimer;
    private bool reachedLastPosition;
    private void Awake()
    {
        patrol = GetComponent<HunterPatrol>();
        vision = GetComponent<NPCVision>();
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (currentState == HunterState.Patrol)
        {
            patrol.StartPatrol();
        }
    }

    private void Update()
    {
        if (!agent.isOnNavMesh)
            return;

        if (vision.CanSeePlayer)
        {
            lastKnownPosition = player.position;
            currentState = HunterState.Chase;

            chaseMemoryTimer = chaseMemoryDuration;
            searchTimer = 0f;
            reachedLastPosition = false;
        }
        else if (currentState == HunterState.Chase)
        {
            chaseMemoryTimer -= Time.deltaTime;

            if (chaseMemoryTimer > 0f)
            {
                lastKnownPosition = player.position;
            }
            else
            {
                currentState = HunterState.Search;

                if (!agent.SetDestination(lastKnownPosition))
                    reachedLastPosition = true;
            }
        }

        switch (currentState)
        {
            case HunterState.Patrol:
                patrol.UpdatePatrol();
                break;

            case HunterState.Chase:
                ChasePlayer();
                break;

            case HunterState.Search:
                SearchPlayer();
                break;
        }
    }
    private void ChasePlayer()
    {
        agent.isStopped = false;
        agent.updateRotation = true;
        agent.autoBraking = false;
        agent.speed = chaseSpeed;
        agent.SetDestination(lastKnownPosition);
    }
    private void SearchPlayer()
    {
        if (!reachedLastPosition)
        {
            if (agent.pathPending)
                return;

            if (!agent.hasPath ||
                agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                agent.remainingDistance <= agent.stoppingDistance + 0.1f)
            {
                reachedLastPosition = true;
            }
            else
            {
                return;
            }
        }

        agent.isStopped = true;
        agent.updateRotation = false;

        transform.Rotate(
            Vector3.up * searchRotationSpeed * Time.deltaTime
        );

        searchTimer += Time.deltaTime;

        if (searchTimer >= searchDuration)
        {
            searchTimer = 0f;
            reachedLastPosition = false;

            agent.isStopped = false;
            agent.updateRotation = true;

            currentState = HunterState.Patrol;
            agent.autoBraking = true;
            patrol.StartPatrol();
        }
    }
    [Header("Chase Memory")]
    [SerializeField] private float chaseMemoryDuration = 5f;

    private float chaseMemoryTimer;
}