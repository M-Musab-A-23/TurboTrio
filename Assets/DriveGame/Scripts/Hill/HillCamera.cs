using UnityEngine;

namespace DriveGame
{
    /// <summary>Side-on camera for Hill Climb: looks ahead in the direction of travel and zooms out with speed.</summary>
    public sealed class HillCamera : MonoBehaviour
    {
        public Rigidbody2D target;
        public float nearDistance = 13f, farDistance = 21f, height = 1.8f, lookAhead = 4.5f;
        const float Pitch = 9f, Yaw = 9f, Raise = 1.7f;
        public Transform background;   // clouds / stars, follow with parallax
        public float backgroundParallax = 0.85f;

        float ahead, dist;

        // the camera stands a little to the left and looks across, so the cars and hills show their depth
        static float Side(float d) { return d * Mathf.Tan(Yaw * Mathf.Deg2Rad); }

        public void Snap()
        {
            if (target == null) return;
            dist = nearDistance;
            ahead = 2f;
            Vector2 p = target.position;
            transform.position = new Vector3(p.x + ahead - Side(dist), p.y + height + Raise, -dist);
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            if (background != null) background.position = new Vector3(p.x * backgroundParallax, background.position.y, background.position.z);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector2 v = target.linearVelocity;
            Vector2 p = target.position;
            ahead = Mathf.Lerp(ahead, Mathf.Clamp(v.x * 0.35f, -3f, lookAhead + 2f), 1f - Mathf.Exp(-dt * 1.5f));
            dist = Mathf.Lerp(dist, Mathf.Lerp(nearDistance, farDistance, Mathf.Clamp01(v.magnitude / 22f)), 1f - Mathf.Exp(-dt * 1.2f));
            Vector3 want = new Vector3(p.x + ahead - Side(dist), p.y + height + Raise + Mathf.Clamp(v.y * 0.15f, -2f, 2f), -dist);
            Vector3 cur = transform.position;
            cur.x = Mathf.Lerp(cur.x, want.x, 1f - Mathf.Exp(-dt * 6f));
            cur.y = Mathf.Lerp(cur.y, want.y, 1f - Mathf.Exp(-dt * 3.5f));
            cur.z = want.z;
            transform.position = cur;
            if (background != null)
            {
                var b = background.position;
                b.x = cur.x * backgroundParallax;
                b.y = cur.y * 0.6f;
                background.position = b;
            }
        }
    }
}
