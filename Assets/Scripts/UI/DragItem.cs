using UnityEngine;
using UnityEngine.EventSystems;

// 끌 수 있는 선수 (목록 줄 또는 자리 칸에 붙인다)
// 끄는 동안 반투명 복사본이 마우스를 따라다니고, DropSlot 위에 놓으면 그 자리에 들어간다.
public class DragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public string cardId;
    [HideInInspector] public DropSlot droppedOn;

    RectTransform ghost;
    CanvasGroup myGroup;

    public void OnBeginDrag(PointerEventData e)
    {
        droppedOn = null;
        var src = (RectTransform)transform;
        var root = GameApp.Instance.Root;

        // 복사본 만들기 (마우스를 가리지 않게 클릭은 통과시킨다)
        var go = Instantiate(gameObject, root);
        ghost = (RectTransform)go.transform;
        ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
        ghost.sizeDelta = src.rect.size;
        ghost.localScale = Vector3.one * 1.05f;
        var cg = go.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.alpha = 0.85f;

        // 원래 것은 흐리게
        myGroup = GetComponent<CanvasGroup>();
        if (myGroup == null) myGroup = gameObject.AddComponent<CanvasGroup>();
        myGroup.alpha = 0.4f;

        Move(e);
    }

    public void OnDrag(PointerEventData e)
    {
        Move(e);
    }

    void Move(PointerEventData e)
    {
        if (ghost == null) return;
        Vector2 local;
        var rootRect = (RectTransform)GameApp.Instance.Root;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, e.position, e.pressEventCamera, out local))
            ghost.anchoredPosition = local;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (ghost != null) Destroy(ghost.gameObject);
        ghost = null;
        if (myGroup != null) myGroup.alpha = 1f;

        var target = droppedOn;
        droppedOn = null;
        if (target != null && target.onDrop != null) target.onDrop(cardId);
    }
}
