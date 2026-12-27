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
    [SerializeField] private HunterState currentState = HunterState.Patrol;
    public bool IsChasingPlayer =>
    isActiveAndEnabled &&
    playerHealth != null &&
    !playerHealth.IsDead &&
    (currentState == HunterState.Chase ||
     currentState == HunterState.Attack);

    private HunterPatrol patrol;
    private NPCVision vision;
    private NavMeshAgent agent;
    private PlayerHealth playerHealth;

    [Header("Chase Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private float chaseSpeed = 6.5f;

    private Vector3 lastKnownPosition;

    [Header("Chase Memory")]
    [SerializeField] private float chaseMemoryDuration = 5f;

    private float chaseMemoryTimer;

    [Header("Search Settings")]
    [SerializeField] private float searchDuration = 5f;
    [SerializeField] private float searchRotationSpeed = 90f;

    private float searchTimer;
    private bool reachedLastPosition;

    [Header("Attack Settings")]
    [SerializeField] private float attackRange = 1.3f;
    [SerializeField] private int attackDamage = 50;
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float attackDelay = 0.4f;

    private float nextAttackTime;
    private float attackTimer;
    private bool isAttacking;
    [Header("Investigation Settings")]
    [SerializeField] private float investigateSpeed = 4f;
    private void Awake()
    {
        patrol = GetComponent<HunterPatrol>();
        vision = GetComponent<NPCVision>();
        agent = GetComponent<NavMeshAgent>();

        if (player == null || 
            !player.TryGetComponent(out playerHealth))
        {
            Debug.LogError("Player veya PlayerHealth bulunamadı!");
            enabled = false;
        }
    }
    private void OnEnable()
{
    NoiseSystem.OnNoiseMade += HearNoise;
}

private void OnDisable()
{
    NoiseSystem.OnNoiseMade -= HearNoise;
}

private void HearNoise(Vector3 position, float radius)
{
    if (!agent.isOnNavMesh || playerHealth.IsDead)
        return;

    if (currentState == HunterState.Chase ||
        currentState == HunterState.Attack)
        return;

    float distance = Vector3.Distance(
        transform.position, position
    );

    if (distance > radius)
        return;

    if (!NavMesh.SamplePosition(
        position, out NavMeshHit hit, 2f, agent.areaMask))
        return;

    agent.isStopped = false;
    agent.updateRotation = true;
    agent.autoBraking = true;

    if (!agent.SetDestination(hit.position))
        return;

    currentState = HunterState.Investigate;
    agent.speed = investigateSpeed * dangerMultiplier;

    searchTimer = 0f;
    reachedLastPosition = false;

    Debug.Log("Hunter bir ses duydu!");
}

    private void Start()
    {
        if (currentState == HunterState.Patrol)
        {
            patrol.StartPatrol();
        }
    }

    private void LateUpdate()
    {
        if (!agent.isOnNavMesh)
            return;

        if (playerHealth.IsDead)
        {
            agent.isStopped = true;
            return;
        }

        float distanceToPlayer = Vector3.Distance(
            transform.position,
            player.position
        );

        bool closeToPlayer =
        distanceToPlayer <= attackRange &&
        (currentState == HunterState.Chase ||
         currentState == HunterState.Attack) &&
        vision.HasClearLineToPlayer();

            if (vision.CanSeePlayer || closeToPlayer)
        {
            lastKnownPosition = player.position;
            chaseMemoryTimer = chaseMemoryDuration;

            searchTimer = 0f;
            reachedLastPosition = false;

            if (distanceToPlayer <= attackRange)
            {
                currentState = HunterState.Attack;
            }
            else
            {
                CancelAttack();
                currentState = HunterState.Chase;
            }
        }
        else if (currentState == HunterState.Chase ||
                 currentState == HunterState.Attack)
        {
            CancelAttack();

            chaseMemoryTimer -= Time.deltaTime;

            if (chaseMemoryTimer > 0f)
            {
                currentState = HunterState.Chase;
                lastKnownPosition = player.position;
            }
            else
            {
                currentState = HunterState.Search;

                agent.isStopped = false;
                agent.updateRotation = true;

                if (!agent.SetDestination(lastKnownPosition))
                {
                    reachedLastPosition = true;
                }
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

    case HunterState.Attack:
        AttackPlayer();
        break;

    case HunterState.Search:
        SearchPlayer();
        break;

    case HunterState.Investigate:
        InvestigateNoise();
        break;
}
    }

    private void ChasePlayer()
{
    agent.isStopped = false;
    agent.updateRotation = true;
    agent.autoBraking = true;
    agent.speed = chaseSpeed * dangerMultiplier;

    agent.SetDestination(lastKnownPosition);
}

    private void AttackPlayer()
    {
        agent.isStopped = true;
        agent.updateRotation = false;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                360f * Time.deltaTime
            );
        }

        if (!isAttacking && Time.time >= nextAttackTime)
        {
            isAttacking = true;
            attackTimer = attackDelay;
            DetourSoundBus.Play("swing",.38f);
            nextAttackTime = Time.time + attackCooldown;

            Debug.Log("Hunter saldırıya hazırlanıyor!");
        }

        if (isAttacking)
        {
            attackTimer -= Time.deltaTime;

            if (attackTimer <= 0f)
            {
                float distance = Vector3.Distance(
                    transform.position,
                    player.position
                );

                if (distance <= attackRange &&
                    vision.HasClearLineToPlayer())
                {
                    int previousHealth = playerHealth.CurrentHealth;

                playerHealth.TakeDamage(attackDamage);

                if (playerHealth.CurrentHealth < previousHealth)
                    {
                if (TryGetComponent<HunterCueAudio>(out var cueAudio))
    {
        cueAudio.PlayHit();
    }
}
                    Debug.Log("Hunter oyuncuya vurdu!");
                }

                isAttacking = false;
            }
        }
    }

    private void CancelAttack()
{
    if (isAttacking)
    {
        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        Debug.Log(
            $"Saldırı iptal edildi! Mesafe: {distance:F2} " +
            $"Görüş: {vision.CanSeePlayer}"
        );
    }

    isAttacking = false;
    attackTimer = 0f;
}
    private void InvestigateNoise()
{
    if (agent.pathPending)
        return;

    if (!agent.hasPath ||
        agent.pathStatus == NavMeshPathStatus.PathInvalid ||
        agent.remainingDistance <= agent.stoppingDistance + 0.1f)
    {
        currentState = HunterState.Search;
        reachedLastPosition = true;
        searchTimer = 0f;

        Debug.Log("Hunter sesin geldiği bölgeyi araştırıyor.");
    }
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
            agent.autoBraking = true;

            currentState = HunterState.Patrol;

            patrol.StartPatrol();
        }
    }
    private float dangerMultiplier = 1f;

    public void SetDangerMode(bool active)
{
    dangerMultiplier = active ? 1.2f : 1f;

    if (agent == null || !agent.isOnNavMesh)
        return;

    if (currentState == HunterState.Chase)
    {
        agent.speed = chaseSpeed * dangerMultiplier;
    }
    else if (currentState == HunterState.Investigate)
    {
        agent.speed = investigateSpeed * dangerMultiplier;
    }

    Debug.Log(active
        ? "Hunter tehlike moduna geçti!"
        : "Hunter normal hızına döndü.");
}
public void ResetHunter(Vector3 position, Quaternion rotation)
{
    if (agent == null || !agent.enabled)
        return;

    if (!agent.Warp(position))
    {
        Debug.LogWarning("Hunter başlangıç noktasına dönemedi!");
        return;
    }

    agent.ResetPath();
    agent.isStopped = false;
    agent.updateRotation = true;
    agent.autoBraking = true;

    transform.rotation = rotation;

    chaseMemoryTimer = 0f;
    searchTimer = 0f;
    reachedLastPosition = false;

    isAttacking = false;
    attackTimer = 0f;
    nextAttackTime = 0f;

    lastKnownPosition = Vector3.zero;

    currentState = HunterState.Patrol;

    SetDangerMode(false);

    patrol.StartPatrol();

    Debug.Log("Hunter başlangıç konumuna döndü.");
}
}