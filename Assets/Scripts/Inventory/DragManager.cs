using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DragManager : MonoBehaviour
{
    public static DragManager Instance { get; private set; }

    private Canvas _canvas;
    private Image  _ghost;
    private int    _sourceIndex = -1;
    private int    _dragAmount  = 0;
    private bool   _isSplit     = false;

    public static void CreateOnCanvas(Canvas canvas)
    {
        if (Instance != null) return;

        GameObject go = new GameObject("DragManager", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        go.AddComponent<DragManager>().Init(canvas);
        go.transform.SetAsLastSibling();
    }

    private void Awake() => Instance = this;

    private void Init(Canvas canvas)
    {
        _canvas = canvas;

        GameObject ghostGO = new GameObject("Ghost", typeof(RectTransform));
        ghostGO.transform.SetParent(transform, false);

        RectTransform rt = ghostGO.GetComponent<RectTransform>();
        rt.sizeDelta     = new Vector2(100f, 100f);
        rt.pivot         = new Vector2(0.5f, 0.5f);

        _ghost                = ghostGO.AddComponent<Image>();
        _ghost.raycastTarget  = false;
        _ghost.preserveAspect = true;

        ghostGO.SetActive(false);
    }

    public void BeginDrag(int slotIndex, Sprite icon, PointerEventData eventData, int amount, bool isSplit)
    {
        _sourceIndex  = slotIndex;
        _dragAmount   = amount;
        _isSplit      = isSplit;
        _ghost.sprite = icon;
        _ghost.gameObject.SetActive(true);
        MoveGhost(eventData);
    }

    public void UpdateDrag(PointerEventData eventData)
    {
        if (_ghost.gameObject.activeSelf)
            MoveGhost(eventData);
    }

    public void DropOnSlot(int targetIndex)
    {
        if (_sourceIndex < 0) { Cancel(); return; }
        if (_sourceIndex == targetIndex) { Cancel(); return; }

        if (_isSplit)
        {
            var source = Inventory.Instance.Slots[_sourceIndex];
            var target = Inventory.Instance.Slots[targetIndex];

            bool targetAccepts = target.IsEmpty || target.item == source.item;
            bool targetHasRoom = target.IsEmpty || target.quantity < source.item.maxStackSize;

            if (targetAccepts && targetHasRoom)
                Inventory.Instance.SplitSlot(_sourceIndex, targetIndex, _dragAmount);

        }
        else 
        {
            Inventory.Instance.SwapSlots(_sourceIndex, targetIndex);
        }

        Cancel();
    }

    public void Cancel()
    {
        _sourceIndex = -1;
        _dragAmount  = 0;
        _isSplit     = false;
        _ghost.gameObject.SetActive(false);
    }

    private void MoveGhost(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas.transform as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 local);
        _ghost.rectTransform.localPosition = local;
    }
}
