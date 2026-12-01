using UnityEngine;
using UnityEngine.AI;

namespace RollABall
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyMovement : MonoBehaviour
    {
        public Transform player;
        NavMeshAgent agent;
        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.enabled = true;
        }
        void Update()
        {
            if (!agent.isOnNavMesh) return;
            if (player != null && GameManager.Instance.IsPlaying) agent.SetDestination(player.position);
            else agent.isStopped = true;
        }
    }
}
