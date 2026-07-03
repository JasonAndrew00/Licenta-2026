using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WorldItem : MonoBehaviour
{
    [Tooltip("The ItemData asset from Resources/Items this world object represents.")]
    public ItemData itemData;
    [Min(1)] public int quantity = 1;

    [Header("Physics")]
    [Tooltip("Whether EnableFallPhysics() is allowed to add gravity to this item. Off = it always stays put.")]
    public bool applyGravity = true;

    //changed to stop details from causing lag with gravity
    public void EnableFallPhysics()
    {
        if (!applyGravity) return;

        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();

        rb.isKinematic            = false;
        rb.useGravity             = true;
        rb.constraints            = RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    public void Pickup()
    {
        if (itemData == null) return;

        bool fullyAdded = Inventory.Instance.AddItem(itemData, quantity);
        // if inventory  full= returns false – leave the item in the world
        if (fullyAdded)
            Destroy(gameObject);
    }
}
