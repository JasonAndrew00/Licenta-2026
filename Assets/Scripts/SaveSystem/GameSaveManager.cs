using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameSaveManager : MonoBehaviour
{
    public static GameSaveManager Instance { get; private set; }

    [Tooltip("Drag every ItemData asset here so the save system can look items up by name.")]
    public ItemData[] allItems;

    private Dictionary<string, ItemData>          _itemLookup;
    private Dictionary<string, BuildingPieceData> _pieceLookup;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _itemLookup = new Dictionary<string, ItemData>();
        if (allItems != null)
            foreach (var item in allItems)
                if (item != null && !_itemLookup.ContainsKey(item.itemName))
                    _itemLookup[item.itemName] = item;
    }

    private void OnDestroy()
    {
        // clear the singleton when the persistent player is torn down 
        // so the next scene's manager isn't rejected by the Awake duplicate guard
        if (Instance == this) Instance = null;
    }

    public static int LoadOnStartSlot = -1;

    private void Start()
    {
        var world = WorldManager.ActiveWorld;
        if (world != null)
        {
            ApplyWorldSettings(world);

            if (WorldManager.IsNewWorld)
                StartCoroutine(NewWorldRoutine(world));
            else if (LoadOnStartSlot >= 0)
            {
                int s = LoadOnStartSlot; LoadOnStartSlot = -1;
                LoadGame(s);
            }
            else
                StartCoroutine(NewWorldRoutine(world));
        }
        else if (LoadOnStartSlot >= 0)
        {
            int s = LoadOnStartSlot; LoadOnStartSlot = -1;
            LoadGame(s);
        }
    }

    private void ApplyWorldSettings(WorldInfo world)
    {
        var tg = GetComponent<TerrainGenerator>() ?? FindFirstObjectByType<TerrainGenerator>();
        if (tg != null)
        {
            tg.seed = world.seed;
            tg.Generate();
        }

        var water = GetComponent<WaterPlane>() ?? FindFirstObjectByType<WaterPlane>();
        water?.Generate();

        var trees = GetComponent<TreePlacer>() ?? FindFirstObjectByType<TreePlacer>();
        if (trees != null)
        {
            trees.enabled = world.hasTrees;
            if (world.hasTrees)
                trees.Populate();
        }

        var ps = GetComponent<PlayerStats>() ?? FindFirstObjectByType<PlayerStats>();
        ps?.ApplyDifficultyMultipliers(world.calorieDrainRate, world.hydrationDrainRate, world.starvationDamageRate);

        foreach (var placer in FindObjectsByType<WorldDetailPlacer>(FindObjectsSortMode.None))
            if (placer.populateOnWorldStart)
                placer.Populate();
    }

    private System.Collections.IEnumerator NewWorldRoutine(WorldInfo world)
    {
        yield return null;

        Transform playerTf = PlayerInteraction.Instance?.transform;
        if (playerTf == null) yield break;

        bool firstEntry = !world.spawnSet;
        Vector3 spawn;

        if (world.spawnSet)
        {
            spawn = new Vector3(world.spawnX, world.spawnY, world.spawnZ);
        }
        else
        {
            Terrain terrain = Terrain.activeTerrain;
            spawn = terrain != null ? FindSafeSpawn(terrain) : new Vector3(250f, 60f, 250f);
        }

        // CharacterController has to be off while we teleport or it fights the move
        var cc = playerTf.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;

        if (TryFindUnobstructedSpawn(spawn, out Vector3 validated))
            spawn = validated;

        playerTf.position = spawn;
        playerTf.rotation = Quaternion.identity;
        if (cc) cc.enabled = true;

        // only save the spawn the first time in – later loads keep it even if temporarily blocked
        if (firstEntry) WorldManager.SetSpawn(spawn);
    }

    private const float SpawnCheckRadius   = 0.45f;
    private const float SpawnCheckFootRise = 0.5f;
    private const float SpawnCheckHeadRise = 1.7f;

    // caller must disable the player's CharacterController first so it doesnt collide with search
    public static bool TryFindUnobstructedSpawn(Vector3 desired, out Vector3 result)
    {
        if (!IsSpawnObstructed(desired)) { result = desired; return true; }

        Terrain terrain = Terrain.activeTerrain;
        float[] radii = { 1.5f, 3f, 5f, 8f, 12f };
        const int angleSteps = 12;

        foreach (float r in radii)
        {
            for (int a = 0; a < angleSteps; a++)
            {
                float angle = a * (Mathf.PI * 2f / angleSteps);
                Vector3 candidate = desired + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * r;

                if (terrain != null)
                    candidate.y = terrain.transform.position.y + terrain.SampleHeight(candidate) + 2f;

                if (!IsSpawnObstructed(candidate)) { result = candidate; return true; }
            }
        }

        result = desired;
        return false;
    }

    private static bool IsSpawnObstructed(Vector3 spawn)
    {
        Vector3 foot = spawn + Vector3.up * SpawnCheckFootRise;
        Vector3 head = spawn + Vector3.up * SpawnCheckHeadRise;
        return Physics.CheckCapsule(foot, head, SpawnCheckRadius, ~0, QueryTriggerInteraction.Ignore);
    }

    private Vector3 FindSafeSpawn(Terrain terrain)
    {
        TerrainData td     = terrain.terrainData;
        float       origin = terrain.transform.position.y;
        float       tw     = td.size.x, tl = td.size.z;

        float waterH = 0f;
        var tg = GetComponent<TerrainGenerator>();
        if (tg != null) waterH = tg.waterNormalizedLevel * td.size.y;

        float minH = waterH + 4f;
        float maxH = waterH + 55f;

        var rng = new System.Random(WorldManager.ActiveWorld?.seed ?? 0 + 77777);
        float margin = Mathf.Max(50f, tw * 0.08f);

        for (int attempt = 0; attempt < 300; attempt++)
        {
            float wx = (float)(rng.NextDouble() * (tw - 2 * margin) + margin);
            float wz = (float)(rng.NextDouble() * (tl - 2 * margin) + margin);
            Vector3 wp = terrain.transform.position + new Vector3(wx, 0f, wz);
            float h = terrain.SampleHeight(wp);

            if (h < minH || h > maxH) continue;

            float step = 4f;
            float hN = terrain.SampleHeight(wp + new Vector3(0,  0,  step));
            float hS = terrain.SampleHeight(wp + new Vector3(0,  0, -step));
            float hE = terrain.SampleHeight(wp + new Vector3(step,  0, 0));
            float hW = terrain.SampleHeight(wp + new Vector3(-step, 0, 0));
            float maxDelta = Mathf.Max(Mathf.Abs(hN - h), Mathf.Abs(hS - h),
                                       Mathf.Abs(hE - h), Mathf.Abs(hW - h));
            if (maxDelta > step * 0.9f) continue;

            return new Vector3(wp.x, origin + h + 2f, wp.z);
        }

        Vector3 centre = terrain.transform.position + new Vector3(tw / 2f, 0f, tl / 2f);
        return new Vector3(centre.x, origin + terrain.SampleHeight(centre) + 2f, centre.z);
    }

    private Dictionary<string, BuildingPieceData> PieceLookup
    {
        get
        {
            if (_pieceLookup != null && _pieceLookup.Count > 0) return _pieceLookup;
            _pieceLookup = new Dictionary<string, BuildingPieceData>();
            if (BuildingSystem.Instance?.pieces != null)
                foreach (var p in BuildingSystem.Instance.pieces)
                    if (p != null && !_pieceLookup.ContainsKey(p.pieceName))
                        _pieceLookup[p.pieceName] = p;
            return _pieceLookup;
        }
    }

    private ItemData LookupItem(string itemName)
    {
        if (string.IsNullOrEmpty(itemName) || _itemLookup == null) return null;
        return _itemLookup.TryGetValue(itemName, out var it) ? it : null;
    }

    public void SaveGame(int slot)
    {
        var data = new SaveData();

        Transform playerTf = PlayerInteraction.Instance?.transform;
        if (playerTf != null)
        {
            data.playerPosition   = playerTf.position;
            data.playerYRotation  = playerTf.eulerAngles.y;
        }
        data.cameraPitch = PlayerController.Instance != null ? PlayerController.Instance.CameraPitch : 0f;

        if (PlayerStats.Instance != null)
        {
            data.health    = PlayerStats.Instance.Health;
            data.calories  = PlayerStats.Instance.Calories;
            data.hydration = PlayerStats.Instance.Hydration;
        }

        data.currentHour = TimeManager.Instance != null ? TimeManager.Instance.CurrentHour : 8f;

        if (Inventory.Instance != null)
        {
            data.selectedHotbarIndex = Inventory.Instance.SelectedHotbarIndex;
            var slots = Inventory.Instance.Slots;
            data.inventorySlots = new SlotSave[slots.Count];
            for (int i = 0; i < slots.Count; i++)
                data.inventorySlots[i] = new SlotSave
                {
                    itemName = slots[i].IsEmpty ? "" : slots[i].item.itemName,
                    quantity = slots[i].IsEmpty ? 0  : slots[i].quantity
                };
        }

        var pieces = FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        data.buildings = new BuildSave[pieces.Length];
        for (int i = 0; i < pieces.Length; i++)
        {
            var door = pieces[i].GetComponentInChildren<Door>();
            data.buildings[i] = new BuildSave
            {
                pieceName = pieces[i].data != null ? pieces[i].data.pieceName : "",
                position  = pieces[i].transform.position,
                rotation  = pieces[i].transform.rotation,
                health    = pieces[i].Health,
                isOpen    = door != null && door.IsOpen
            };
        }

        if (TreePlacer.Instance != null)
        {
            var timers = TreePlacer.Instance.GetChoppedTimers();
            data.choppedTrees = new ChoppedTree[timers.Count];
            int idx = 0;
            foreach (var kv in timers)
                data.choppedTrees[idx++] = new ChoppedTree { spotIndex = kv.Key, remainingHours = kv.Value };
        }

        var fires = FindObjectsByType<Campfire>(FindObjectsSortMode.None);
        data.campfires = new CampfireSave[fires.Length];
        for (int i = 0; i < fires.Length; i++)
        {
            var f = fires[i];
            data.campfires[i] = new CampfireSave
            {
                position      = f.transform.position,
                fuelItem      = f.FuelItem   != null ? f.FuelItem.itemName   : "",
                fuelCount     = f.FuelCount,
                cookItem      = f.CookItem   != null ? f.CookItem.itemName   : "",
                cookCount     = f.CookCount,
                outputItem    = f.OutputItem != null ? f.OutputItem.itemName : "",
                outputCount   = f.OutputCount,
                fuelRemaining = f.FuelRemaining,
                cookProgress  = f.CookProgress,
            };
        }

        SaveIO.Write(data, slot);
    }

    public void LoadGame(int slot) => StartCoroutine(LoadCoroutine(slot));

    private IEnumerator LoadCoroutine(int slot)
    {
        SaveData data = SaveIO.Read(slot);
        if (data == null) yield break;

        Time.timeScale = 1f;

        // tear down existing buildings without tripping the collapse checks then wait a
        // frame for the destroys to actually happen before rebuilding from the save
        BuildingGraph.SkipChecks = true;
        foreach (var bp in FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None))
            Destroy(bp.gameObject);

        yield return null;
        BuildingGraph.SkipChecks = false;

        Transform playerTf = PlayerInteraction.Instance?.transform;
        if (playerTf != null)
        {
            var cc = playerTf.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerTf.position = data.playerPosition;
            playerTf.rotation = Quaternion.Euler(0f, data.playerYRotation, 0f);
            if (cc != null) cc.enabled = true;
        }
        PlayerController.Instance?.LoadCameraPitch(data.cameraPitch);

        PlayerStats.Instance?.LoadStats(data.health, data.calories, data.hydration);

        if (Inventory.Instance != null)
        {
            Inventory.Instance.LoadSlots(data.inventorySlots, _itemLookup);
            Inventory.Instance.SelectHotbarSlot(data.selectedHotbarIndex);
        }

        if (data.buildings != null)
        {
            foreach (var bs in data.buildings)
            {
                if (string.IsNullOrEmpty(bs.pieceName)) continue;
                if (!PieceLookup.TryGetValue(bs.pieceName, out var pieceData)) continue;
                if (pieceData.prefab == null) continue;

                var go = Instantiate(pieceData.prefab, bs.position, bs.rotation);
                var bp = go.GetComponent<BuildingPiece>();
                if (bp != null)
                {
                    if (bp.data == null) bp.data = pieceData;
                    bp.SetHealth(bs.health);
                    var door = go.GetComponentInChildren<Door>();
                    if (door != null) door.SetOpenImmediate(bs.isOpen);
                }
            }
        }

        // campfires aren't saved with an id, so match each saved state to the nearest
        // campfire in the freshly generated world 
        if (data.campfires != null)
        {
            var fires = FindObjectsByType<Campfire>(FindObjectsSortMode.None);
            foreach (var cs in data.campfires)
            {
                Campfire best = null;
                float    bestSqr = 0.25f;
                foreach (var f in fires)
                {
                    float sqr = (f.transform.position - cs.position).sqrMagnitude;
                    if (sqr <= bestSqr) { bestSqr = sqr; best = f; }
                }
                if (best == null) continue;

                best.ApplyState(
                    LookupItem(cs.fuelItem),   cs.fuelCount,
                    LookupItem(cs.cookItem),   cs.cookCount,
                    LookupItem(cs.outputItem), cs.outputCount,
                    cs.fuelRemaining, cs.cookProgress);
            }
        }

        TimeManager.Instance?.LoadHour(data.currentHour);

        if (TreePlacer.Instance != null && data.choppedTrees != null)
        {
            var dict = new Dictionary<int, float>();
            foreach (var ct in data.choppedTrees)
                dict[ct.spotIndex] = ct.remainingHours;
            TreePlacer.Instance.LoadChoppedTimers(dict);
        }

        SaveMenuUI.Instance?.Close();
    }
}
