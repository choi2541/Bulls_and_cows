using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 선수를 놓을 수 있는 자리
public class DropSlot : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Action<string> onDrop;   // 놓인 선수의 id를 받는다

    public void OnDrop(PointerEventData e)
    {
        transform.localScale = Vector3.one;
        if (e.pointerDrag == null) return;
        var item = e.pointerDrag.GetComponent<DragItem>();
        if (item != null && item.gameObject != gameObject) item.droppedOn = this;
    }

    // 끌고 있는 선수가 위에 오면 살짝 커져서 "여기 놓을 수 있다"를 보여준다
    public void OnPointerEnter(PointerEventData e)
    {
        if (e.dragging && e.pointerDrag != null && e.pointerDrag.GetComponent<DragItem>() != null)
            transform.localScale = Vector3.one * 1.06f;
    }

    public void OnPointerExit(PointerEventData e)
    {
        transform.localScale = Vector3.one;
    }
}
