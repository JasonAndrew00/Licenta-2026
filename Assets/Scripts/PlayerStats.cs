using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Max Values")]
    public float maxHealth    = 100f;
    public float maxCalories  = 100f;
    public float maxHydration = 100f;

    [Header("Starting Values")]
    public float startHealth    = 100f;
    public float startCalories  = 100f;
    public float startHydration = 100f;

    [Header("Calorie Drain (per real second)")]
    [Tooltip("Drained every second while idle.")]
    public float idleCalorieDrain   = 0.05f;
    [Tooltip("Extra drained per second while walking.")]
    public float moveCalorieDrain   = 0.10f;
    [Tooltip("Extra drained per second while sprinting (stacks with move drain).")]
    public float sprintCalorieDrain = 0.30f;

    [Header("Hydration Drain (per real second)")]
    [Tooltip("Drained every second passively.")]
    public float passiveHydrationDrain = 0.04f;
    [Tooltip("Extra drained per second while sprinting.")]
    public float sprintHydrationDrain  = 0.10f;

    [Header("Sprint Gate")]
    [Tooltip("Sprint is disabled when calories fall at or below this fraction.")]
    [Range(0f, 0.5f)] public float sprintCutoffFraction = 0.30f;

    [Header("Health Damage / Regen (per real second)")]
    [Tooltip("Health lost per second when calories OR hydration are at or below the regen threshold.")]
    public float starvationDamage = 1f;
    [Tooltip("Health gained per second when BOTH calories AND hydration are above the regen threshold.")]
    public float healthRegenRate  = 0.5f;
    [Tooltip("Fraction of max value that counts as 'enough'. 0 = only when completely empty triggers damage.")]
    [Range(0f, 0.5f)] public float regenThreshold = 0f;

    public float Health    { get; private set; }
    public float Calories  { get; private set; }
    public float Hydration { get; private set; }
    public bool  IsDead    { get; private set; }

    // inspector values snapshotted at Awake so difficulty multipliers apply to the base
    // rate each time instead of compounding on the already-multiplied value
    private float _baseIdleCalorieDrain;
    private float _baseMoveCalorieDrain;
    private float _baseSprintCalorieDrain;
    private float _basePassiveHydrationDrain;
    private float _baseSprintHydrationDrain;
    private float _baseStarvationDamage;

    public float HealthFraction    => Health    / maxHealth;
    public float CalorieFraction   => Calories  / maxCalories;
    public float HydrationFraction => Hydration / maxHydration;

    public bool CanSprint => CalorieFraction > sprintCutoffFraction;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Health    = startHealth;
        Calories  = startCalories;
        Hydration = startHydration;

        _baseIdleCalorieDrain      = idleCalorieDrain;
        _baseMoveCalorieDrain      = moveCalorieDrain;
        _baseSprintCalorieDrain    = sprintCalorieDrain;
        _basePassiveHydrationDrain = passiveHydrationDrain;
        _baseSprintHydrationDrain  = sprintHydrationDrain;
        _baseStarvationDamage      = starvationDamage;
    }

    public void ApplyDifficultyMultipliers(float calorieRate, float hydrationRate, float starvDamage)
    {
        idleCalorieDrain      = _baseIdleCalorieDrain      * calorieRate;
        moveCalorieDrain      = _baseMoveCalorieDrain      * calorieRate;
        sprintCalorieDrain    = _baseSprintCalorieDrain    * calorieRate;
        passiveHydrationDrain = _basePassiveHydrationDrain * hydrationRate;
        sprintHydrationDrain  = _baseSprintHydrationDrain  * hydrationRate;
        starvationDamage      = _baseStarvationDamage      * starvDamage;
    }

    private void Start()
    {
        if (GetComponent<StatsHUD>() == null)
            gameObject.AddComponent<StatsHUD>();
    }

    private void Update()
    {
        if (IsDead) return;

        float dt = Time.deltaTime;

        Hydration = Mathf.Max(0f, Hydration - passiveHydrationDrain * dt);

        bool starving    = Calories  <= regenThreshold * maxCalories;
        bool dehydrated  = Hydration <= regenThreshold * maxHydration;

        if (starving || dehydrated)
            Health = Mathf.Max(0f, Health - starvationDamage * dt);
        else
            Health = Mathf.Min(maxHealth, Health + healthRegenRate * dt);

        if (Health <= 0f) Die();
    }

    public void DrainMovement(bool moving, bool sprinting)
    {
        if (IsDead) return;

        float calDrain = idleCalorieDrain;
        float hydDrain = 0f;

        if (moving)    calDrain += moveCalorieDrain;
        if (sprinting) { calDrain += sprintCalorieDrain; hydDrain += sprintHydrationDrain; }

        Calories  = Mathf.Max(0f, Calories  - calDrain * Time.deltaTime);
        Hydration = Mathf.Max(0f, Hydration - hydDrain  * Time.deltaTime);
    }

    public void DrainAction(float calories)
    {
        if (IsDead) return;
        Calories = Mathf.Max(0f, Calories - calories);
    }

    public void Consume(float calories, float hydration, float health = 0f)
    {
        Calories  = Mathf.Min(maxCalories,  Calories  + calories);
        Hydration = Mathf.Min(maxHydration, Hydration + hydration);
        Health    = Mathf.Min(maxHealth,    Health    + health);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        Health = Mathf.Max(0f, Health - amount);
        if (Health <= 0f) Die();
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        // dump the whole inventory into a backpack at the player's feet to recover later
        if (Inventory.Instance != null)
        {
            Vector3 dropPos = transform.position;
            var cc = GetComponent<CharacterController>();
            if (cc != null) dropPos.y -= cc.height * 0.5f - 0.05f;

            bool hasItems = false;
            foreach (var s in Inventory.Instance.Slots)
                if (!s.IsEmpty) { hasItems = true; break; }

            if (hasItems)
            {
                Backpack.Spawn(dropPos, Inventory.Instance.Slots);
                for (int i = 0; i < Inventory.Instance.Slots.Count; i++)
                    Inventory.Instance.RemoveAt(i, int.MaxValue);
            }
        }

        DeathScreenUI.Instance?.Open();
    }

    public void Respawn()
    {
        Health    = maxHealth;
        Calories  = maxCalories;
        Hydration = maxHydration;

        var world = WorldManager.ActiveWorld;
        if (world != null && world.spawnSet)
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            Vector3 spawn = new Vector3(world.spawnX, world.spawnY, world.spawnZ);
            if (GameSaveManager.TryFindUnobstructedSpawn(spawn, out Vector3 validated))
                spawn = validated;

            transform.position = spawn;
            transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
        }

        IsDead = false;
        DeathScreenUI.Instance?.Close();
    }

    public void Heal(float amount)
    {
        Health = Mathf.Min(maxHealth, Health + amount);
    }

    public void LoadStats(float health, float calories, float hydration)
    {
        Health    = Mathf.Clamp(health,    0f, maxHealth);
        Calories  = Mathf.Clamp(calories,  0f, maxCalories);
        Hydration = Mathf.Clamp(hydration, 0f, maxHydration);
    }
}
