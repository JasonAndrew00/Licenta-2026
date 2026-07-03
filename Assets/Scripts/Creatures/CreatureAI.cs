using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public abstract class CreatureAI : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 20f;

    [Header("Drops")]
    public ItemDrop[] drops;

    public float Health { get; private set; }
    public bool  IsDead { get; private set; }

    protected NavMeshAgent Agent { get; private set; }

    protected virtual void Awake()
    {
        Agent  = GetComponent<NavMeshAgent>();
        Health = maxHealth;
    }

    private void Update()
    {
        if (!IsDead) UpdateBehavior();
    }

    protected abstract void UpdateBehavior();

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        Health = Mathf.Max(0f, Health - amount);
        if (Health <= 0f) Die();
    }

    protected virtual void Die()
    {
        IsDead = true;
        Agent.isStopped = true;

        foreach (var drop in drops)
        {
            if (drop.item == null) continue;
            int qty = Random.Range(drop.minAmount, drop.maxAmount + 1);
            if (qty > 0) PlayerInteraction.Instance?.SpawnDroppedItem(drop.item, qty);
        }

        Destroy(gameObject);
    }
}
