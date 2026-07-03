using System.Collections.Generic;
using UnityEngine;

public class Backpack : MonoBehaviour
{
    public List<InventorySlot> Contents { get; private set; } = new List<InventorySlot>();

    private static readonly Color Brown = new Color(0.42f, 0.24f, 0.12f, 1f);
    private static readonly Color Strap = new Color(0.20f, 0.12f, 0.06f, 1f);

    public bool IsEmpty
    {
        get
        {
            foreach (var s in Contents) if (!s.IsEmpty) return false;
            return true;
        }
    }

    public static Backpack Spawn(Vector3 position, IEnumerable<InventorySlot> source)
    {
        var go = new GameObject("Backpack");
        go.transform.position = position;
        var bp = go.AddComponent<Backpack>();
        bp.BuildVisual();
        bp.AddCollider();

        foreach (var s in source)
        {
            if (s == null || s.IsEmpty) continue;
            bp.Contents.Add(new InventorySlot { item = s.item, quantity = s.quantity });
        }

        return bp;
    }

    public void Loot()
    {
        if (Inventory.Instance == null) return;

        for (int i = Contents.Count - 1; i >= 0; i--)
        {
            var s = Contents[i];
            if (s.IsEmpty) { Contents.RemoveAt(i); continue; }

            int before    = Inventory.Instance.CountItem(s.item);
            bool allAdded = Inventory.Instance.AddItem(s.item, s.quantity);
            int after     = Inventory.Instance.CountItem(s.item);
            int moved     = after - before;

            if (allAdded || moved >= s.quantity) Contents.RemoveAt(i);
            else                                 s.quantity -= moved;
        }

        if (IsEmpty) Destroy(gameObject);
    }

    private void BuildVisual()
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(transform, false);
        body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        body.transform.localScale    = new Vector3(0.6f, 0.7f, 0.4f);
        Destroy(body.GetComponent<BoxCollider>());
        var bodyRend = body.GetComponent<Renderer>();
        bodyRend.material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        bodyRend.material.color = Brown;

        var flap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        flap.name = "Flap";
        flap.transform.SetParent(transform, false);
        flap.transform.localPosition = new Vector3(0f, 0.62f, 0.05f);
        flap.transform.localScale    = new Vector3(0.62f, 0.18f, 0.34f);
        Destroy(flap.GetComponent<BoxCollider>());
        var flapRend = flap.GetComponent<Renderer>();
        flapRend.material = new Material(bodyRend.material);
        flapRend.material.color = Strap;
    }

    private void AddCollider()
    {
        var sc = gameObject.AddComponent<SphereCollider>();
        sc.radius    = 0.6f;
        sc.center    = new Vector3(0f, 0.4f, 0f);
        sc.isTrigger = true;
    }
}
