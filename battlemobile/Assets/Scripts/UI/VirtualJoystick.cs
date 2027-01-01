using UnityEngine;
using UnityEngine.EventSystems;

namespace BR
{
    /// <summary>移动端虚拟摇杆：写入 PlayerInput.move。</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 95f;

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            var rt = (RectTransform)transform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out local))
                return;

            Vector2 v = local / radius;
            if (v.magnitude > 1f) v = v.normalized;
            if (knob != null) knob.anchoredPosition = v * radius;
            if (PlayerInput.Instance != null) PlayerInput.Instance.SetMove(v);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (PlayerInput.Instance != null) PlayerInput.Instance.SetMove(Vector2.zero);
        }
    }

    /// <summary>视角滑动区域：全屏铺底，拖动改变朝向。</summary>
    public class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public float sensitivity = GameConfig.TouchSensitivity;

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (PlayerInput.Instance == null) return;
            PlayerInput.Instance.AddLook(eventData.delta.x * sensitivity, eventData.delta.y * sensitivity);
        }
    }
}
