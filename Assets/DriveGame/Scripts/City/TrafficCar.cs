using UnityEngine;

namespace DriveGame
{
    /// <summary>A traffic car. Moved by <see cref="TrafficSystem"/> as a kinematic body (no physics cost when idle).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficCar : MonoBehaviour
    {
        public float length = 4.3f, width = 1.8f, wheelRadius = 0.33f;
        public float minSpeed = 9f, maxSpeed = 16f;
        public Transform[] wheels;
        public GameObject brakeLights, indicatorLeft, indicatorRight, headlightBeams;

        [System.NonSerialized] public int dir = 1;          // +1 = same direction as the player, -1 = oncoming
        [System.NonSerialized] public float x, z, targetX, speed, cruise;
        [System.NonSerialized] public bool inUse, wasHit, nearMissDone;
        [System.NonSerialized] public float lastRelZ, blockedTime, laneChangeCooldown, stun, hazardTime;
        [System.NonSerialized] public Rigidbody body;

        float spin, blink;
        bool braking;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void Place(float px, float pz, int direction, float cruiseSpeed)
        {
            x = targetX = px; z = pz; dir = direction; cruise = cruiseSpeed; speed = cruiseSpeed;
            wasHit = false; nearMissDone = false; blockedTime = 0f; laneChangeCooldown = 2f; stun = 0f; hazardTime = 0f;
            lastRelZ = 0f;
            var pos = new Vector3(x, 0f, z);
            var rot = Quaternion.Euler(0f, dir > 0 ? 0f : 180f, 0f);
            transform.SetPositionAndRotation(pos, rot);
            body.position = pos;
            body.rotation = rot;
            inUse = true;
            gameObject.SetActive(true);
            SetBrake(false);
            if (indicatorLeft != null) indicatorLeft.SetActive(false);
            if (indicatorRight != null) indicatorRight.SetActive(false);
        }

        public void Park()
        {
            inUse = false;
            gameObject.SetActive(false);
        }

        public void SetBrake(bool on)
        {
            if (on == braking || brakeLights == null) { braking = on; return; }
            braking = on;
            brakeLights.SetActive(on);
        }

        public void Move(float dt)
        {
            var pos = new Vector3(x, 0f, z);
            float steer = Mathf.Clamp((targetX - x) * 6f, -12f, 12f) * (dir > 0 ? 1f : -1f);
            var rot = Quaternion.Euler(0f, (dir > 0 ? 0f : 180f) + (Mathf.Abs(targetX - x) > 0.05f ? steer : 0f), 0f);
            body.MovePosition(pos);
            body.MoveRotation(rot);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            spin += speed / Mathf.Max(0.1f, wheelRadius) * Mathf.Rad2Deg * dt;
            if (wheels != null)
                for (int i = 0; i < wheels.Length; i++)
                    if (wheels[i] != null) wheels[i].localRotation = Quaternion.Euler(spin, 0f, 0f);
            // indicators: lane change or hazard lights after a crash
            bool hazard = hazardTime > 0f;
            if (hazard) hazardTime -= dt;
            float dx = targetX - x;
            bool left = hazard || (dir > 0 ? dx < -0.05f : dx > 0.05f);
            bool right = hazard || (dir > 0 ? dx > 0.05f : dx < -0.05f);
            blink += dt;
            bool on = (blink % 0.7f) < 0.38f;
            if (indicatorLeft != null) { bool v = left && on; if (indicatorLeft.activeSelf != v) indicatorLeft.SetActive(v); }
            if (indicatorRight != null) { bool v = right && on; if (indicatorRight.activeSelf != v) indicatorRight.SetActive(v); }
        }
    }
}
