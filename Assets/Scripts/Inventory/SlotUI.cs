using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class SlotUI : MonoBehaviour,
    IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    private Image           _background;
    private Image           _icon;
    private TextMeshProUGUI _quantityText;
    private CanvasGroup     _canvasGroup;
    private int             _slotIndex;

    private static readonly Color NormalColor            = new Color(0.25f, 0.25f, 0.25f, 1f);
    private static readonly Color HotbarSelectedColor    = new Color(0.55f, 0.55f, 0.15f, 1f);
    private static readonly Color InventorySelectedColor = new Color(0.25f, 0.45f, 0.75f, 1f);

    public Action<int> OnLeftClick;
    public Action<int> OnDoubleClick;

    public void Setup(Image background, Image icon, TextMeshProUGUI quantityText, int slotIndex)
    {
        _background   = background;
        _icon         = icon;
        _quantityText = quantityText;
        _slotIndex    = slotIndex;
        _canvasGroup  = gameObject.AddComponent<CanvasGroup>();
        SetSelected(false);
    }

    public void Refresh(InventorySlot slot)
    {
        bool hasItem = slot != null && !slot.IsEmpty && slot.item.icon != null;
        _icon.enabled = hasItem;

        if (hasItem)
        {
            _icon.sprite       = slot.item.icon;
            _quantityText.text = slot.quantity > 1 ? slot.quantity.ToString() : "";
        }
        else
        {
            _quantityText.text = "";
        }
    }

    public void SetSelected(bool selected)
    {
        if (_background != null)
            _background.color = selected ? HotbarSelectedColor : NormalColor;
    }

    public void SetInventorySelected(bool selected)
    {
        if (_background != null)
            _background.color = selected ? InventorySelectedColor : NormalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (eventData.clickCount >= 2)
            OnDoubleClick?.Invoke(_slotIndex);
        else
            OnLeftClick?.Invoke(_slotIndex);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (DragManager.Instance == null) return;
        var slot = Inventory.Instance.Slots[_slotIndex];
        if (slot.IsEmpty) return;

        bool isSplit = eventData.button == PointerEventData.InputButton.Right;
        int  amount  = isSplit ? Mathf.CeilToInt(slot.quantity / 2f) : slot.quantity;

        DragManager.Instance.BeginDrag(_slotIndex, slot.item.icon, eventData, amount, isSplit);
        _canvasGroup.alpha          = 0.4f;
        _canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        DragManager.Instance?.UpdateDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        DragManager.Instance?.Cancel();
        _canvasGroup.alpha          = 1f;
        _canvasGroup.blocksRaycasts = true;
    }

    public void OnDrop(PointerEventData eventData)
    {
        DragManager.Instance?.DropOnSlot(_slotIndex);
        _canvasGroup.alpha          = 1f;
        _canvasGroup.blocksRaycasts = true;
    }
}
