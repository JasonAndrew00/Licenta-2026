using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[Serializable]
public class AnimalSpawnConfig
{
    public string     label         = "Animal";
    public GameObject prefab;

    [Min(1)] public int  minGroupSize    = 2;
    [Min(1)] public int  maxGroupSize    = 5;
    [Tooltip("Maximum of this type alive in the world at once.")]
    [Min(1)] public int  maxPopulation   = 15;
    [Tooltip("Radius within which group members scatter around the group centre.")]
    public float groupSpreadRadius = 8f;

    [Header("Biome Filter")]
    [Tooltip("Tree density range this animal spawns in.\n0 = open field, 1 = dense forest.\nMatch against treeDensityThreshold on TerrainGenerator.")]
    [Range(0f, 1f)] public float minTreeDensity = 0f;
    [Range(0f, 1f)] public float maxTreeDensity = 1f;
}

public class AnimalSpawner : MonoBehaviour
{
    [Header("References")]
    public TerrainGenerator terrainGenerator;

    [Header("Animal Types")]
    public AnimalSpawnConfig[] animalTypes;

    [Header("Spawn Rules")]
    [Tooltip("Disable to skip all spawning during play-testing.")]
    public bool  spawnEnabled      = true;
    [Tooltip("Minimum distance from the player for a respawn point.")]
    public float minDistFromPlayer = 60f;
    [Tooltip("Spawn is rejected if the point is within this range AND the camera has line of sight to it.")]
    public float visibilityRange   = 250f;
    [Tooltip("Seconds between respawn checks.")]
    public float respawnInterval   = 45f;
    [Range(0f, 1f)]
    [Tooltip("Chance per type per interval that a new group spawns when below max population.")]
    public float respawnChance     = 0.4f;

    private readonly Dictionary<int, List<CreatureAI>> _alive = new();
    private float     _timer;
    private Transform _player;
    private Camera    _cam;
    private Terrain   _terrain;

    private void Start()
    {
        _terrain = terrainGenerator != null
            ? terrainGenerator.GetComponent<Terrain>()
            : Terrain.activeTerrain;

        if (PlayerInteraction.Instance != null)
            _player = PlayerInteraction.Instance.transform;
        _cam = Camera.main;

        for (int i = 0; i < animalTypes.Length; i++)
            _alive[i] = new List<CreatureAI>();

        if (spawnEnabled)
            for (int i = 0; i < animalTypes.Length; i++)
                InitialPopulate(i);

        _timer = respawnInterval;
    }

    private void Update()
    {
        if (!spawnEnabled) return;

        PurgeDestroyed();

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = respawnInterval;

        for (int i = 0; i < animalTypes.Length; i++)
        {
            if (_alive[i].Count >= animalTypes[i].maxPopulation) continue;
            if (UnityEngine.Random.value > respawnChance) continue;
            TrySpawnGroup(i, initial: false);
        }
    }

    private void InitialPopulate(int typeIndex)
    {
        var cfg    = animalTypes[typeIndex];
        int budget = cfg.maxPopulation * 20;
        while (_alive[typeIndex].Count < cfg.maxPopulation && budget-- > 0)
            TrySpawnGroup(typeIndex, initial: true);
    }

    private void TrySpawnGroup(int typeIndex, bool initial)
    {
        var cfg = animalTypes[typeIndex];
        if (cfg.prefab == null) return;

        if (!TryGetSpawnCentre(cfg, initial, out Vector3 centre)) return;

        int count   = UnityEngine.Random.Range(cfg.minGroupSize, cfg.maxGroupSize + 1);
        int spawned = 0;

        for (int i = 0; i < count * 6 && spawned < count; i++)
        {
            Vector2 rand2D    = UnityEngine.Random.insideUnitCircle * cfg.groupSpreadRadius;
            Vector3 candidate = centre + new Vector3(rand2D.x, 0f, rand2D.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, cfg.groupSpreadRadius, NavMesh.AllAreas))
                continue;

            float rot = UnityEngine.Random.Range(0f, 360f);
            var go = Instantiate(cfg.prefab, hit.position, Quaternion.Euler(0f, rot, 0f));
            var creature = go.GetComponent<CreatureAI>();
            if (creature != null) _alive[typeIndex].Add(creature);
            spawned++;
        }
    }

    private bool TryGetSpawnCentre(AnimalSpawnConfig cfg, bool initial, out Vector3 result)
    {
        result = Vector3.zero;
        if (_terrain == null || terrainGenerator == null) return false;

        TerrainData td     = _terrain.terrainData;
        Vector3     origin = _terrain.transform.position;
        float tw = td.size.x, tl = td.size.z, th = td.size.y;
        int   hRes = td.heightmapResolution;

        for (int attempt = 0; attempt < 40; attempt++)
        {
            float nx = UnityEngine.Random.value;
            float nz = UnityEngine.Random.value;

            float normH = td.GetHeight(
                Mathf.RoundToInt(nx * (hRes - 1)),
                Mathf.RoundToInt(nz * (hRes - 1))) / th;

            if (normH <= terrainGenerator.waterNormalizedLevel + 0.02f) continue;

            float density = terrainGenerator.GetTreeDensity(nx, nz);
            if (density < cfg.minTreeDensity || density > cfg.maxTreeDensity) continue;

            float   wx  = origin.x + nx * tw;
            float   wz  = origin.z + nz * tl;
            float   wy  = _terrain.SampleHeight(new Vector3(wx, 0f, wz)) + origin.y;
            Vector3 pos = new Vector3(wx, wy, wz);

            if (!NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas)) continue;
            pos = hit.position;

            if (!initial)
            {
                if (_player != null && Vector3.Distance(pos, _player.position) < minDistFromPlayer) continue;
                if (IsVisibleToPlayer(pos)) continue;
            }

            result = pos;
            return true;
        }

        return false;
    }

    private bool IsVisibleToPlayer(Vector3 point)
    {
        if (_cam == null) return false;

        float dist = Vector3.Distance(_cam.transform.position, point);
        if (dist > visibilityRange) return false;

        Vector3 dir   = (point - _cam.transform.position).normalized;
        float   angle = Vector3.Angle(_cam.transform.forward, dir);
        if (angle > _cam.fieldOfView * 0.6f) return false;

        // above terrain
        Vector3 elevated = point + Vector3.up * 1.5f;
        if (Physics.Linecast(_cam.transform.position, elevated)) return false;

        return true;
    }

    private void PurgeDestroyed()
    {
        foreach (var list in _alive.Values)
            list.RemoveAll(a => a == null);
    }
}
