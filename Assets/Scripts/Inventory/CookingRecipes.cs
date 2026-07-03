using System.Collections.Generic;
using UnityEngine;

public static class CookingRecipes
{
    private static Dictionary<ItemData, CookingRecipe> _byInput;


    private static void EnsureLoaded()
    {
        if (_byInput != null) return;
        _byInput = new Dictionary<ItemData, CookingRecipe>();

        foreach (var recipe in Resources.LoadAll<CookingRecipe>(""))
        {
            if (recipe == null || recipe.input == null || recipe.output == null) continue;
            _byInput[recipe.input] = recipe;
        }
    }

    public static CookingRecipe GetByInput(ItemData item)
    {
        if (item == null) return null;
        EnsureLoaded();
        return _byInput.TryGetValue(item, out var r) ? r : null;
    }

    public static bool IsCookable(ItemData item) => GetByInput(item) != null;

    public static void Invalidate() => _byInput = null;
}
