using UnityEngine;
using UnityEngine.AI;

public class EnemyFollow : MonoBehaviour {
    private GameObject player;
    private NavMeshAgent agent;

    void Start() {
        agent = GetComponent<NavMeshAgent>();

        if(agent == null) {
            Debug.LogError(
                "NavMeshAgent component not found on " + gameObject.name
            );

            enabled = false;
            return;
        }

        player = GameObject.FindGameObjectWithTag("Player");

        if(player == null) {
            Debug.LogError(
                "No active GameObject tagged Player was found.", this
            );

            enabled = false;
            return;
        }
    }

    void Update() {
        if(agent == null || !agent.isOnNavMesh || player == null) return;

        NavMeshQueryFilter filter = new NavMeshQueryFilter {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        if(NavMesh.SamplePosition(
            player.transform.position, out NavMeshHit hit, 2f, filter
        )) {
            agent.SetDestination(hit.position);
        }
    }
}