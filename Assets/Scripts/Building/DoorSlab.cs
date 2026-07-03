using UnityEngine;

// finds an IInteractable to forward the interact to.
public class DoorSlab : MonoBehaviour, IInteractable
{
    public Door door;
    public string GetPromptText() => door != null ? door.GetPromptText() : "";
    public void   Interact()       { if (door != null) door.Interact(); }
}
