using UnityEngine;

namespace DriveGame
{
    /// <summary>Engine note with simulated gear changes and a tyre-skid loop. Uses two looping AudioSources.</summary>
    public sealed class CarAudio : MonoBehaviour
    {
        public CarController car;
        public int gears = 5;
        public float idlePitch = 0.75f, maxPitch = 2.6f;
        public float volume = 0.55f;

        AudioSource engine, skid;
        float rpm, skidVol;

        void Start()
        {
            if (car == null) car = GetComponent<CarController>();
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = DGAudio.Engine; engine.loop = true; engine.playOnAwake = false; engine.spatialBlend = 0f; engine.volume = 0f;
            engine.Play();
            skid = gameObject.AddComponent<AudioSource>();
            skid.clip = DGAudio.Skid; skid.loop = true; skid.playOnAwake = false; skid.spatialBlend = 0f; skid.volume = 0f;
            skid.Play();
        }

        void Update()
        {
            if (car == null || engine == null) return;
            float dt = Time.deltaTime;
            float s = Mathf.Clamp01(Mathf.Abs(car.ForwardSpeed) / Mathf.Max(1f, car.maxForwardSpeed));
            float target;
            if (car.Gear == 0) target = car.Throttle * 0.85f;
            else if (car.Gear < 0) target = 0.15f + Mathf.Clamp01(Mathf.Abs(car.ForwardSpeed) / Mathf.Max(1f, car.maxReverseSpeed)) * 0.6f;
            else
            {
                int gi = Mathf.Clamp(car.Gear, 1, Gearbox.Count) - 1;
                float lo = gi == 0 ? 0f : Gearbox.Speed[gi - 1] * 0.7f;
                float within = Mathf.Clamp01((s - lo) / (Gearbox.Speed[gi] - lo));
                target = gi == 0 ? within * 0.9f : 0.35f + within * 0.6f;
            }
            target = Mathf.Max(target, car.Throttle * 0.25f);
            rpm = Mathf.Lerp(rpm, target, 1f - Mathf.Exp(-dt * 8f));
            engine.pitch = Mathf.Lerp(idlePitch, maxPitch, rpm);
            engine.volume = volume * (0.45f + 0.55f * Mathf.Max(car.Throttle, rpm * 0.6f));

            float slip = Mathf.Abs(car.LateralSpeed);
            float braking = car.IsBraking ? Mathf.Clamp01(Mathf.Abs(car.ForwardSpeed) / 12f) : 0f;
            float targetSkid = Mathf.Clamp01((slip - 1.5f) / 4f) * 0.6f + (braking > 0.4f && car.brakeInput > 0.8f ? braking * 0.35f : 0f);
            skidVol = Mathf.Lerp(skidVol, targetSkid, 1f - Mathf.Exp(-dt * 10f));
            skid.volume = skidVol;
        }

        public void SetMuted(bool m)
        {
            if (engine != null) engine.mute = m;
            if (skid != null) skid.mute = m;
        }
    }
}
