using UnityEngine;

namespace DriveGame
{
    /// <summary>Panels and cards fade, rise and settle into place when they open.</summary>
    [DisallowMultipleComponent]
    public sealed class UIAppear : MonoBehaviour
    {
        const float Time0 = 0.28f;
        CanvasGroup group;
        float t;

        public static void Add(GameObject go)
        {
            if (go != null && go.GetComponent<UIAppear>() == null) go.AddComponent<UIAppear>();
        }

        void OnEnable()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            t = 0f;
            Apply(0f);
        }

        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Mathf.Min(0.05f, Time.unscaledDeltaTime) / Time0);
            Apply(t);
        }

        void Apply(float k)
        {
            float back = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);   // ease out with a little overshoot
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, back);
            group.alpha = Mathf.Clamp01(k * 1.6f);
        }
    }
}
