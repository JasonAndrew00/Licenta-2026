using UnityEngine;
using UnityEngine.AI;

public class AnimalAI : CreatureAI
{
    public enum AnimalState { Wandering, Attracted, Fleeing, Tamed }

    [Header("Detection Radii")]
    [Tooltip("Player closer than this triggers fleeing (unless tamed).")]
    public float fleeRadius     = 8f;
    [Tooltip("Player within this range while holding an attractant triggers Attracted state.")]
    public float attractRadius  = 15f;
    [Tooltip("Tamed: stops moving when within this distance of the player.")]
    public float followDistance = 4f;

    [Header("Speed")]
    public float walkSpeed = 2f;
    public float fleeSpeed = 6f;

    [Header("Wander")]
    [Tooltip("Max distance from spawn point when picking a wander target.")]
    public float wanderRadius  = 20f;
    public float minWaitTime   = 2f;
    public float maxWaitTime   = 6f;

    [Header("Attractants")]
    [Tooltip("Items that attract this animal when held in the player hotbar.")]
    public ItemData[] attractantItems;

    public AnimalState CurrentState { get; private set; } = AnimalState.Wandering;

    private Vector3   _spawnPoint;
    private float     _wanderWaitTimer;
    private Transform _player;

    protected override void Awake()
    {
        base.Awake();
        _spawnPoint = transform.position;
    }

    private void Start()
    {
        if (PlayerInteraction.Instance != null)
            _player = PlayerInteraction.Instance.transform;

        Agent.speed = walkSpeed;
        PickWanderDestination();
    }

    protected override void UpdateBehavior()
    {
        if (_player == null) return;

        float dist              = Vector3.Distance(transform.position, _player.position);
        bool  holdingAttractant = IsPlayerHoldingAttractant();

        if (CurrentState != AnimalState.Tamed)
        {

            AnimalState next;

            if (dist < fleeRadius)
                next = AnimalState.Fleeing;
            else if (holdingAttractant && dist < attractRadius)
                next = AnimalState.Attracted;
            else
                next = AnimalState.Wandering;

            if (next != CurrentState)
                TransitionTo(next);
        }

        switch (CurrentState)
        {
            case AnimalState.Wandering:  TickWander(dist);    break;
            case AnimalState.Attracted:  TickAttracted();     break;
            case AnimalState.Fleeing:    TickFleeing();       break;
            case AnimalState.Tamed:      TickTamed(dist);     break;
        }
    }

    public void Tame()
    {
        TransitionTo(AnimalState.Tamed);
    }

    private void TickWander(float distToPlayer)
    {
        if (Agent.pathPending) return;
        if (Agent.remainingDistance > 0.5f) return;

        _wanderWaitTimer -= Time.deltaTime;
        if (_wanderWaitTimer <= 0f)
            PickWanderDestination();
    }

    private void TickAttracted()
    {
        Agent.SetDestination(_player.position);
    }

    private void TickFleeing()
    {
        if (!Agent.pathPending && Agent.remainingDistance < 1f)
            PickFleeDestination();
    }

    private void TickTamed(float distToPlayer)
    {
        if (distToPlayer > followDistance + 0.5f)
            Agent.SetDestination(_player.position);
        else
            Agent.ResetPath();
    }

    private void TransitionTo(AnimalState next)
    {
        CurrentState = next;

        switch (next)
        {
            case AnimalState.Wandering:
                Agent.speed = walkSpeed;
                PickWanderDestination();
                break;

            case AnimalState.Attracted:
            case AnimalState.Tamed:
                Agent.speed = walkSpeed;
                break;

            case AnimalState.Fleeing:
                Agent.speed = fleeSpeed;
                PickFleeDestination();
                break;
        }
    }

    private void PickWanderDestination()
    {
        _wanderWaitTimer = Random.Range(minWaitTime, maxWaitTime);
        if (SampleNavMesh(_spawnPoint, wanderRadius, out Vector3 point))
            Agent.SetDestination(point);
    }

    private void PickFleeDestination()
    {
        Vector3 away = (transform.position - _player.position).normalized;
        Vector3 target = transform.position + away * fleeRadius * 2f;
        if (SampleNavMesh(target, fleeRadius, out Vector3 point))
            Agent.SetDestination(point);
    }

    private bool IsPlayerHoldingAttractant()
    {
        if (attractantItems == null || attractantItems.Length == 0) return false;
        var slot = Inventory.Instance?.Slots[Inventory.Instance.SelectedHotbarIndex];
        if (slot == null || slot.IsEmpty) return false;
        foreach (var item in attractantItems)
            if (item != null && slot.item == item) return true;
        return false;
    }

    private static bool SampleNavMesh(Vector3 center, float radius, out Vector3 result)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 candidate = center + Random.insideUnitSphere * radius;
            candidate.y = center.y;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }
        result = center;
        return false;
    }
}
