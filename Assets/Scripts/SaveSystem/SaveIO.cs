using System;
using System.IO;
using UnityEngine;

public static class SaveIO
{
    public const int SlotCount = 3;

    // setted by WorldManager before entering the game scene
    private static int _worldIndex = 0;
    public static void SetWorldIndex(int idx) => _worldIndex = idx;

    private static string SlotPath(int slot) =>
        Path.Combine(Application.persistentDataPath, $"world_{_worldIndex}_slot{slot}.json");

    public static void Write(SaveData data, int slot)
    {
        data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        File.WriteAllText(SlotPath(slot), JsonUtility.ToJson(data, prettyPrint: true));
        Debug.Log($"[SaveIO] World {_worldIndex} slot {slot} saved.");
    }

    public static SaveData Read(int slot)
    {
        string path = SlotPath(slot);
        if (!File.Exists(path)) return null;
        return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
    }

    public static bool   Exists(int slot) => File.Exists(SlotPath(slot));

    public static void Delete(int slot)
    {
        string path = SlotPath(slot);
        if (File.Exists(path)) File.Delete(path);
    }

    public static string GetTimestamp(int slot)
    {
        string path = SlotPath(slot);
        if (!File.Exists(path)) return null;
        var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        return string.IsNullOrEmpty(d?.savedAt) ? "Unknown date" : d.savedAt;
    }
}
