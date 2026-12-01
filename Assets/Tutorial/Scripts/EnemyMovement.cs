using UnityEngine;
using UnityEngine.AI;

namespace RollABallTutorial
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyMovement : MonoBehaviour
    {
        public Transform player;
        NavMeshAgent agent;
        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            // The baked NavMeshSurface registers before Start; avoid enabling the agent too early.
            agent.enabled = true;
        }
        void Update()
        {
            if (!agent.isOnNavMesh) return;
            if (player != null) agent.SetDestination(player.position);
            else agent.isStopped = true;
        }
    }
}
