using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class TablePieceDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, ISelectHandler, IDeselectHandler
{
    RectTransform Piece => (RectTransform)transform;
    RectTransform Surface => (RectTransform)transform.parent;
    Vector2 home;
    Vector2 offset;
    bool dragging;
    bool selected;

    void Awake() => home = Piece.anchoredPosition;

    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void Nudge(Vector2 delta) => Piece.anchoredPosition =
        ClampToSurface(Piece.anchoredPosition + delta, Surface.rect, Piece.rect.size * transform.localScale.x);

    public void OnSelect(BaseEventData data)
    {
        selected = true;
        if (!dragging) transform.localScale = Vector3.one * 1.04f;
    }

    public void OnDeselect(BaseEventData data)
    {
        selected = false;
        if (!dragging) transform.localScale = Vector3.one;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Surface, data.position,
            data.pressEventCamera, out var point);
        offset = Piece.anchoredPosition - point;
        dragging = true;
        transform.SetAsLastSibling();
        transform.localScale = Vector3.one * 1.06f;
    }

    public void OnDrag(PointerEventData data)
    {
        if (!dragging || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Surface,
                data.position, data.pressEventCamera, out var point)) return;
        Piece.anchoredPosition = ClampToSurface(point + offset, Surface.rect,
            Piece.rect.size * transform.localScale.x);
    }

    public void OnEndDrag(PointerEventData data)
    {
        dragging = false;
        transform.localScale = Vector3.one * (selected ? 1.04f : 1);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (!dragging) transform.localScale = Vector3.one * 1.04f;
    }

    public void OnPointerExit(PointerEventData data)
    {
        if (!dragging && !selected) transform.localScale = Vector3.one;
    }

    public void ResetPosition()
    {
        dragging = false;
        Piece.anchoredPosition = home;
        transform.localScale = Vector3.one * (selected ? 1.04f : 1);
    }

    public static Vector2 ClampToSurface(Vector2 point, Rect bounds, Vector2 size)
    {
        var space = Vector2.Max(Vector2.zero, (bounds.size - size) * .5f);
        return new Vector2(Mathf.Clamp(point.x, bounds.center.x - space.x, bounds.center.x + space.x),
            Mathf.Clamp(point.y, bounds.center.y - space.y, bounds.center.y + space.y));
    }
}
