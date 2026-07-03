using System;

[Serializable]
public class WorldInfo
{
    public int    index;
    public string name;
    public int    seed;
    public string createdAt;
    public string lastPlayedAt;

    public bool hasTrees   = true;
    public bool hasAnimals = true;
    public bool hasCaves   = false;
    public bool hasRivers  = true;

    public float calorieDrainRate     = 1f;
    public float hydrationDrainRate   = 1f;
    public float starvationDamageRate = 1f;

    public float spawnX;
    public float spawnY;
    public float spawnZ;
    public bool  spawnSet;
}
