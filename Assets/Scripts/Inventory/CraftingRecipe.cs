using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Inventory/Recipe")]
public class CraftingRecipe : ScriptableObject
{
    public ItemData result;
    [Min(1)] public int resultQuantity = 1;
    public Ingredient[] ingredients;

    [Serializable]
    public struct Ingredient
    {
        public ItemData item;
        [Min(1)] public int quantity;
    }

    public bool CanCraft()
    {
        if (result == null || ingredients == null) return false;
        foreach (var ing in ingredients)
            if (ing.item == null || Inventory.Instance.CountItem(ing.item) < ing.quantity)
                return false;
        return true;
    }
}
