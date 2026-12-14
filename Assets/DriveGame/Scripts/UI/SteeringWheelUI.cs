using UnityEngine;
using UnityEngine.EventSystems;

namespace DriveGame
{
    /// <summary>Drag around the wheel to steer; it springs back to centre when released.</summary>
    public sealed class SteeringWheelUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float maxAngle = 420f;
        public float returnSpeed = 720f;
        float angle, lastPointerAngle;
        bool held;
        int pointerId = int.MinValue;

        float PointerAngle(PointerEventData e)
        {
            Vector2 center = RectTransformUtility.WorldToScreenPoint(e.pressEventCamera, transform.position);
            Vector2 d = e.position - center;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (held) return;
            held = true;
            pointerId = e.pointerId;
            lastPointerAngle = PointerAngle(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!held || e.pointerId != pointerId) return;
            float a = PointerAngle(e);
            angle = Mathf.Clamp(angle + Mathf.DeltaAngle(lastPointerAngle, a), -maxAngle, maxAngle);
            lastPointerAngle = a;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            held = false;
            pointerId = int.MinValue;
        }

        float shown = float.NaN;

        void Update()
        {
            if (!held) angle = Mathf.MoveTowards(angle, 0f, returnSpeed * Time.unscaledDeltaTime);
            if (angle != shown)
            {
                shown = angle;
                transform.localEulerAngles = new Vector3(0f, 0f, angle);
            }
            DGInput.TouchSteer = Mathf.Clamp(-angle / (maxAngle * 0.6f), -1f, 1f);
        }

        void OnDisable() { held = false; angle = 0f; DGInput.TouchSteer = 0f; }
    }
}
