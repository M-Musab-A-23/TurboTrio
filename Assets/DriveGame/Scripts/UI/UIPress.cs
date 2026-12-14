using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>Button feedback: shrinks while pressed, plays a click and shows a ring when focused by keyboard or gamepad.</summary>
    public sealed class UIPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerEnterHandler
    {
        public bool silent;
        Vector3 baseScale = Vector3.one;
        bool down, over;
        float hover;
        Image ring;

        void Awake() { baseScale = transform.localScale; }
        public void OnPointerDown(PointerEventData e)
        {
            var b = GetComponent<Selectable>();
            if (b != null && !b.interactable) return;
            down = true;
            transform.localScale = baseScale * 0.93f;
            if (!silent) DGAudio.PlayUI(DGAudio.Click, 0.7f);
        }
        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { over = false; if (down) Release(); }
        public void OnPointerEnter(PointerEventData e) { over = true; }
        void OnDisable() { transform.localScale = baseScale; down = false; over = false; hover = 0f; if (ring != null) ring.enabled = false; }
        void Release() { down = false; transform.localScale = baseScale; }

        void LateUpdate()
        {
            var es = EventSystem.current;
            float to = over || (UIFocus.KeyboardMode && es != null && es.currentSelectedGameObject == gameObject) ? 1f : 0f;
            if (hover != to && !down && GetComponent<UIAppear>() == null)
            {
                hover = Mathf.MoveTowards(hover, to, Time.unscaledDeltaTime * 8f);
                transform.localScale = baseScale * (1f + 0.04f * hover);
            }
            bool focused = UIFocus.KeyboardMode && es != null && es.currentSelectedGameObject == gameObject;
            if (ring == null)
            {
                if (!focused || DGAssets.I == null) return;
                ring = UIKit.Img(transform, "Focus", DGAssets.I.roundOutline, Color.white, true);
                UIKit.Fill(ring.rectTransform, -10f);
            }
            if (ring.enabled != focused) ring.enabled = focused;
        }
    }
}
