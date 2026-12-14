using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>Hold to press. Multi-touch friendly (each pedal tracks its own finger).</summary>
    public sealed class PedalUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool isGas;
        bool pressed;

        public void OnPointerDown(PointerEventData e) { Set(true); }
        public void OnPointerUp(PointerEventData e) { Set(false); }
        void OnDisable() { Set(false); }

        void Set(bool on)
        {
            pressed = on;
            if (isGas) DGInput.TouchGas = on; else DGInput.TouchBrake = on;
            transform.localScale = on ? new Vector3(0.94f, 0.9f, 1f) : Vector3.one;
            var img = GetComponent<Image>();
            if (img != null) img.color = on ? new Color(0.85f, 0.85f, 0.85f, 1f) : Color.white;
        }

        public bool Pressed { get { return pressed; } }
    }
}
