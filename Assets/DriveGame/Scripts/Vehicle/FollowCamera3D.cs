using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Chase / far / top-down camera for the 3D modes. The camera position is locked to the car (no lag at speed);
    /// only the heading it looks along is smoothed, which gives a steady, readable view when steering.
    /// </summary>
    public sealed class FollowCamera3D : MonoBehaviour
    {
        public enum View { Chase, Top, Far }

        public Transform target;
        public CarController car;
        public View view = View.Chase;
        public bool allowTop = true;

        [Header("Chase")]
        public float distance = 6.2f, height = 2.7f, lookHeight = 1.0f, lookAhead = 2.5f;
        [Header("Far")]
        public float farDistance = 10f, farHeight = 5.5f;
        [Header("Top-down")]
        public float topHeight = 21f, topYaw;
        [Header("Field of view")]
        public float fov = 58f, fovAtSpeed = 70f, fovSpeed = 33f;
        [Header("Smoothing")]
        public float follow = 6f, rotate = 4.5f;

        Camera cam;
        float shake, yaw;
        Vector3 topPos;
        float intro;

        /// <summary>Sweep in from high beside the car at the start of a run.</summary>
        public void PlayIntro() { intro = 1f; }

        /// <summary>Short camera shake (crashes).</summary>
        public void Shake(float amount) { if (!Save.D.noShake) shake = Mathf.Max(shake, amount); }

        void Awake() { cam = GetComponent<Camera>(); }

        public void Cycle()
        {
            if (view == View.Chase) view = View.Far;
            else if (view == View.Far) view = allowTop ? View.Top : View.Chase;
            else view = View.Chase;
            Snap();
        }

        public void SetView(int v)
        {
            view = (View)Mathf.Clamp(v, 0, 2);
            if (view == View.Top && !allowTop) view = View.Chase;
            Snap();
        }

        float CarYaw() { return target.eulerAngles.y; }

        void Place()
        {
            Vector3 tp = target.position;
            if (view == View.Top)
            {
                transform.SetPositionAndRotation(topPos, Quaternion.Euler(90f, topYaw, 0f));
                return;
            }
            float dist = view == View.Far ? farDistance : distance;
            float h = view == View.Far ? farHeight : height;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 f = q * Vector3.forward;
            Vector3 pos = tp - f * dist + Vector3.up * h;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation((tp + f * lookAhead + Vector3.up * lookHeight) - pos));
        }

        public void Snap()
        {
            if (target == null) return;
            yaw = CarYaw();
            topPos = target.position + new Vector3(0f, topHeight, 0f);
            Place();
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            yaw = Mathf.LerpAngle(yaw, CarYaw(), 1f - Mathf.Exp(-dt * rotate));
            topPos = Vector3.Lerp(topPos, target.position + new Vector3(0f, topHeight, 0f), 1f - Mathf.Exp(-dt * follow));
            Place();
            if (cam != null && car != null && view != View.Top)
            {
                float t = Mathf.Clamp01(Mathf.Abs(car.ForwardSpeed) / fovSpeed);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(fov, fovAtSpeed, t * t), 1f - Mathf.Exp(-dt * 3f));
            }
            else if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, 1f - Mathf.Exp(-dt * 5f));
            if (intro > 0f)
            {
                intro = Mathf.MoveTowards(intro, 0f, Mathf.Min(0.05f, dt) / 1.7f);
                float k = intro * intro * (3f - 2f * intro);
                Vector3 tp = target.position + Vector3.up * lookHeight;
                Vector3 off = transform.position - target.position;
                Vector3 from = target.position + Quaternion.Euler(0f, 75f * k, 0f) * off + Vector3.up * 3.5f * k;
                transform.position = from;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(tp - from), k);
            }
            if (shake > 0f)
            {
                transform.position += Random.insideUnitSphere * shake;
                shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
            }
        }
    }
}
