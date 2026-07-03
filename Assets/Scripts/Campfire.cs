using System;
using UnityEngine;

public class Campfire : MonoBehaviour, IInteractable
{
    public ItemData FuelItem   { get; private set; }
    public int      FuelCount  { get; private set; }
    public ItemData CookItem   { get; private set; }
    public int      CookCount  { get; private set; }
    public ItemData OutputItem { get; private set; }
    public int      OutputCount{ get; private set; }

    public float FuelRemaining { get; private set; }
    public float CookProgress  { get; private set; }

    public event Action Changed;

    public bool IsBurning
    {
        get { return FuelRemaining > 0f; }
    }

    public float CookFraction
    {
        get
        {
            var r = CookingRecipes.GetByInput(CookItem);
            return (r != null && r.cookSeconds > 0f) ? Mathf.Clamp01(CookProgress / r.cookSeconds) : 0f;
        }
    }

    public void Interact()
    {
        CampfireUI.Instance?.Open(this);
    }

    public string GetPromptText()
    {
        return "[F]  Use Campfire";
    }

    private void Update()
    {
        // nothing to cook  don't burn fuel 
        var recipe = CookingRecipes.GetByInput(CookItem);
        if (recipe == null || CookCount < recipe.inputQuantity) return;

        if (OutputItem != null &&
            (OutputItem != recipe.output || OutputCount + recipe.outputQuantity > recipe.output.maxStackSize))
            return;

        // light the next unit of fuel once the current one burns out
        if (FuelRemaining <= 0f)
        {
            if (FuelItem == null || FuelCount <= 0) return;
            FuelRemaining += Mathf.Max(0.01f, FuelItem.burnSeconds);
            FuelCount--;
            if (FuelCount <= 0) FuelItem = null;
            Changed?.Invoke();
        }

        float burn = Mathf.Min(Time.deltaTime, FuelRemaining);
        FuelRemaining -= burn;
        CookProgress  += burn;

        if (CookProgress >= recipe.cookSeconds)
        {
            CookProgress = 0f;
            CookCount   -= recipe.inputQuantity;
            if (CookCount <= 0) CookItem = null;

            OutputItem   = recipe.output;
            OutputCount += recipe.outputQuantity;

            Changed?.Invoke();
        }
        else
        {
            Changed?.Invoke();
        }
    }

    public int AddFuel(ItemData item, int qty)
    {
        if (item == null || !item.isFuel || qty <= 0) return 0;
        if (FuelItem != null && FuelItem != item) return 0;

        int space = (FuelItem == item ? item.maxStackSize - FuelCount : item.maxStackSize);
        int add   = Mathf.Min(qty, space);
        if (add <= 0) return 0;

        FuelItem   = item;
        FuelCount += add;
        Changed?.Invoke();
        return add;
    }

    public int AddCookable(ItemData item, int qty)
    {
        if (item == null || qty <= 0 || !CookingRecipes.IsCookable(item)) return 0;
        if (CookItem != null && CookItem != item) return 0;

        int space = (CookItem == item ? item.maxStackSize - CookCount : item.maxStackSize);
        int add   = Mathf.Min(qty, space);
        if (add <= 0) return 0;

        CookItem   = item;
        CookCount += add;
        Changed?.Invoke();
        return add;
    }

    public void WithdrawFuel()
    {
        if (FuelItem == null || FuelCount <= 0 || Inventory.Instance == null) return;
        // bail if it won't all fit, otherwise we'd delete fuel that didn't make it into the bag
        if (!Inventory.Instance.AddItem(FuelItem, FuelCount)) return;
        FuelItem = null; FuelCount = 0;
        Changed?.Invoke();
    }

    public void WithdrawCookable()
    {
        if (CookItem == null || CookCount <= 0 || Inventory.Instance == null) return;
        if (!Inventory.Instance.AddItem(CookItem, CookCount)) return;
        CookItem = null; CookCount = 0; CookProgress = 0f;
        Changed?.Invoke();
    }

    public void CollectOutput()
    {
        if (OutputItem == null || OutputCount <= 0 || Inventory.Instance == null) return;
        if (!Inventory.Instance.AddItem(OutputItem, OutputCount)) return;
        OutputItem = null; OutputCount = 0;
        Changed?.Invoke();
    }

    public void ApplyState(ItemData fuel, int fuelCount, ItemData cook, int cookCount,
                           ItemData output, int outputCount, float fuelRemaining, float cookProgress)
    {
        FuelItem = fuel;     FuelCount   = Mathf.Max(0, fuelCount);
        CookItem = cook;     CookCount   = Mathf.Max(0, cookCount);
        OutputItem = output; OutputCount = Mathf.Max(0, outputCount);
        FuelRemaining = Mathf.Max(0f, fuelRemaining);
        CookProgress  = Mathf.Max(0f, cookProgress);
        Changed?.Invoke();
    }
}
