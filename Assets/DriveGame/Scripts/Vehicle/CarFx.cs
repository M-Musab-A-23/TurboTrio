using UnityEngine;

namespace DriveGame
{
    /// <summary>Tyre smoke, exhaust puffs and crash sparks for the player's car.</summary>
    public sealed class CarFx : MonoBehaviour
    {
        public CarController car;
        float next, puff;

        void Start()
        {
            if (car == null) car = GetComponent<CarController>();
            if (car != null) car.Hit += OnHit;
        }

        void OnDestroy() { if (car != null) car.Hit -= OnHit; }

        void OnHit(Collision c, float impact)
        {
            if (impact < 1.5f || c.contactCount == 0) return;
            DGFx.Sparks(c.GetContact(0).point + Vector3.up * 0.2f, Mathf.Clamp((int)(impact * 4f), 6, 40));
        }

        void Update()
        {
            if (car == null || Time.timeScale <= 0f) return;
            float speed = Mathf.Abs(car.ForwardSpeed);
            next -= Time.deltaTime;
            puff -= Time.deltaTime;
            bool sliding = Mathf.Abs(car.LateralSpeed) > 2f || (car.brakeInput > 0.5f && speed > 9f) || (car.handbrakeInput && speed > 5f);
            var t = transform;
            if (sliding && next <= 0f)
            {
                next = 0.035f;
                Color c = new Color(0.86f, 0.86f, 0.88f, 0.45f);
                DGFx.Smoke(t.TransformPoint(new Vector3(-0.8f, 0.15f, -1.45f)), Vector3.up * 0.5f, c);
                DGFx.Smoke(t.TransformPoint(new Vector3(0.8f, 0.15f, -1.45f)), Vector3.up * 0.5f, c);
            }
            if (car.Throttle > 0.5f && puff <= 0f && speed < 6f && car.Gear != 0)
            {
                puff = 0.22f;
                DGFx.Smoke(t.TransformPoint(new Vector3(0.45f, 0.35f, -2.2f)), -t.forward * 0.8f, new Color(0.55f, 0.57f, 0.62f, 0.14f), 0.14f);
            }
        }
    }
}
