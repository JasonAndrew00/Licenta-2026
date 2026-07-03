using System;
using UnityEngine;

[Serializable]
public class SaveData
{
    public Vector3    playerPosition;
    public float      playerYRotation;
    public float      cameraPitch;

    public float health;
    public float calories;
    public float hydration;

    public float currentHour;

    public int        selectedHotbarIndex;
    public SlotSave[] inventorySlots;

    public BuildSave[]    buildings;
    public ChoppedTree[]  choppedTrees;
    public CampfireSave[] campfires;

    public string savedAt;
}

[Serializable]
public class CampfireSave
{
    public Vector3 position;
    public string  fuelItem;
    public int     fuelCount;
    public string  cookItem;
    public int     cookCount;
    public string  outputItem;
    public int     outputCount;
    public float   fuelRemaining;
    public float   cookProgress;
}

[Serializable]
public class SlotSave
{
    public string itemName;
    public int    quantity;
}

[Serializable]
public class BuildSave
{
    public string     pieceName;
    public Vector3    position;
    public Quaternion rotation;
    public float      health;
    public bool       isOpen;
}

[Serializable]
public class ChoppedTree
{
    public int   spotIndex;
    public float remainingHours;
}
