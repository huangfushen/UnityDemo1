using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MergeDefense
{
    internal sealed class BattleDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICanvasRaycastFilter
    {
        public Action<PointerEventData> Begin;
        public Action<PointerEventData> Move;
        public Action<PointerEventData> End;
        public Func<Vector2, Camera, bool> HitTest;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) =>
            HitTest == null || HitTest(screenPoint, eventCamera);

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            eventData.eligibleForClick = false;
            Begin?.Invoke(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Move?.Invoke(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                End?.Invoke(eventData);
        }
    }
}

