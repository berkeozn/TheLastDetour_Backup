using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class HunterPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float waitTime = 2f;

    private NavMeshAgent agent;
    private int lastPointIndex = -1;
    private float waitTimer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    public void StartPatrol()
    {
        agent.speed = patrolSpeed;
        GoToNextPoint();
    }
    private void GoToNextPoint()
    {
        // Devriye noktalarının varlığını kontrol et.
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;
        // Rastgele bir indeks oluştur.
        int randomIndex = Random.Range(0, patrolPoints.Length);
        // Önceki indeksle aynıysa farklı bir indeks seç.
        if (randomIndex == lastPointIndex)
        {
            randomIndex = (randomIndex + 1) % patrolPoints.Length;
        }
        // Yeni indeksi lastPointIndex içerisine kaydet.
        lastPointIndex = randomIndex;
        // SetDestination ile hedefe gönder.
        agent.SetDestination(patrolPoints[randomIndex].position);
    }
    public void UpdatePatrol()
    {
        if (!agent.isOnNavMesh || agent.pathPending)
            return;

        if (agent.remainingDistance <= agent.stoppingDistance)
        {
            waitTimer += Time.deltaTime;

            if (waitTimer >= waitTime)
            {
                waitTimer = 0f;
                GoToNextPoint();
            }
        }
    }
}