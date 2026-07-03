using UnityEngine;
using UnityEngine.AI;

public class NavMeshTest : MonoBehaviour
{
    public Transform target;

    private NavMeshAgent _agent;

    private void Start()
    {
        _agent = GetComponent<NavMeshAgent>();
        Debug.Log($"[NavTest] IsOnNavMesh: {_agent.isOnNavMesh}");

        if (target != null && _agent.isOnNavMesh)
            _agent.SetDestination(target.position);
    }
}
