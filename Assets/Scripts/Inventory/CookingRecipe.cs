using UnityEngine;

[CreateAssetMenu(fileName = "NewCookingRecipe", menuName = "Inventory/Cooking Recipe")]
public class CookingRecipe : ScriptableObject
{
    public ItemData input;
    [Min(1)] public int inputQuantity = 1;

    public ItemData output;
    [Min(1)] public int outputQuantity = 1;

    [Tooltip("Seconds of burning needed to cook one batch.")]
    [Min(0.1f)] public float cookSeconds = 10f;
}
