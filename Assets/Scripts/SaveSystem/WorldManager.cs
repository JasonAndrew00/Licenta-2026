using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// has the list of worlds  and which one is active. 
// endantation: world_{index}_slot{n}.json
public static class WorldManager
{
    public static WorldInfo ActiveWorld { get; private set; }
    public static bool      IsNewWorld  { get; private set; }

    private static string ManifestPath =>
        Path.Combine(Application.persistentDataPath, "worlds_manifest.json");

    public static string SlotPath(int worldIndex, int slot) =>
        Path.Combine(Application.persistentDataPath, $"world_{worldIndex}_slot{slot}.json");

    [Serializable] private class Manifest { public List<WorldInfo> worlds = new List<WorldInfo>(); }

    public static List<WorldInfo> LoadAll()
    {
        if (!File.Exists(ManifestPath)) return new List<WorldInfo>();
        try
        {
            var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            return m?.worlds ?? new List<WorldInfo>();
        }
        catch { return new List<WorldInfo>(); }
    }

    private static void SaveManifest(List<WorldInfo> worlds)
    {
        File.WriteAllText(ManifestPath, JsonUtility.ToJson(new Manifest { worlds = worlds }, true));
    }

    public static WorldInfo Create(string worldName, int seed,
        bool trees, bool animals, bool caves, bool rivers,
        float calorieDrainRate = 1f, float hydrationDrainRate = 1f, float starvationDamageRate = 1f)
    {
        var list = LoadAll();

        int idx = 0;
        while (list.Exists(w => w.index == idx)) idx++;

        var info = new WorldInfo
        {
            index                 = idx,
            name                  = string.IsNullOrWhiteSpace(worldName) ? $"World {idx + 1}" : worldName.Trim(),
            seed                  = seed,
            createdAt             = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            lastPlayedAt          = "",
            hasTrees              = trees,
            hasAnimals            = animals,
            hasCaves              = caves,
            hasRivers             = rivers,
            calorieDrainRate      = calorieDrainRate,
            hydrationDrainRate    = hydrationDrainRate,
            starvationDamageRate  = starvationDamageRate,
            spawnSet              = false,
        };

        list.Add(info);
        SaveManifest(list);
        return info;
    }

    public static void Delete(int worldIndex)
    {
        var list = LoadAll();
        list.RemoveAll(w => w.index == worldIndex);
        SaveManifest(list);

        for (int s = 0; s < SaveIO.SlotCount; s++)
        {
            string p = SlotPath(worldIndex, s);
            if (File.Exists(p)) File.Delete(p);
        }
    }

    public static void Persist(WorldInfo info)
    {
        var list = LoadAll();
        int i = list.FindIndex(w => w.index == info.index);
        if (i >= 0) list[i] = info;
        else        list.Add(info);
        SaveManifest(list);
    }

    public static void SetSpawn(Vector3 position)
    {
        if (ActiveWorld == null) return;
        ActiveWorld.spawnX   = position.x;
        ActiveWorld.spawnY   = position.y;
        ActiveWorld.spawnZ   = position.z;
        ActiveWorld.spawnSet = true;
        Persist(ActiveWorld);
    }

    public static void SetActive(WorldInfo world, bool isNew)
    {
        ActiveWorld = world;
        IsNewWorld  = isNew;

        SaveIO.SetWorldIndex(world.index);

        world.lastPlayedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        Persist(world);
    }
}
