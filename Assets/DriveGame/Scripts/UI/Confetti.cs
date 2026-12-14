using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>A burst of paper confetti over the screen for wins and new records.</summary>
    public sealed class Confetti : MonoBehaviour
    {
        RectTransform[] bits;
        Vector2[] velocity;
        float[] spin;
        float age;

        public static void Burst()
        {
            var canvas = UIKit.MakeCanvas(null, "Confetti", 400);
            var r = canvas.GetComponent<GraphicRaycaster>();
            if (r != null) r.enabled = false;
            canvas.gameObject.AddComponent<Confetti>().Spawn(canvas.transform, 110);
        }

        void Spawn(Transform root, int count)
        {
            var colors = new[] { UIKit.Gold, UIKit.Green, UIKit.Blue, UIKit.Red, UIKit.Accent, Color.white };
            bits = new RectTransform[count];
            velocity = new Vector2[count];
            spin = new float[count];
            for (int i = 0; i < count; i++)
            {
                var img = UIKit.Img(root, "Bit", null, colors[i % colors.Length]);
                bool left = i % 2 == 0;
                UIKit.Set(img.rectTransform, left ? UIKit.BL : UIKit.BR, Vector2.zero, new Vector2(Random.Range(12f, 22f), Random.Range(18f, 30f)));
                bits[i] = img.rectTransform;
                velocity[i] = new Vector2((left ? 1f : -1f) * Random.Range(150f, 900f), Random.Range(700f, 1600f));
                spin[i] = Random.Range(-540f, 540f);
            }
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            age += dt;
            if (age > 3.2f) { Destroy(gameObject); return; }
            for (int i = 0; i < bits.Length; i++)
            {
                velocity[i].y -= 1500f * dt;
                velocity[i] *= 1f - 0.9f * dt;
                bits[i].anchoredPosition += velocity[i] * dt;
                bits[i].Rotate(0f, 0f, spin[i] * dt);
                bits[i].localScale = new Vector3(Mathf.Abs(Mathf.Cos(age * 6f + i)) * 0.8f + 0.2f, 1f, 1f);
            }
        }
    }
}
