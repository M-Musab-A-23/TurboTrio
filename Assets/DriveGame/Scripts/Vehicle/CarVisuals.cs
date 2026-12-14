using UnityEngine;

namespace DriveGame
{
    /// <summary>Wheel spin + steering, body lean and brake / reverse lights for a <see cref="CarController"/>.</summary>
    public sealed class CarVisuals : MonoBehaviour
    {
        public CarController car;
        public Transform body;               // tilts with acceleration / cornering
        public Transform[] spinWheels;       // all four wheel meshes (rotate around local X)
        public Transform[] steerPivots;      // front wheel pivots (rotate around local Y)
        public float wheelRadius = 0.34f;
        public GameObject brakeLights;
        public GameObject reverseLights;
        public GameObject headlightBeams;
        public float maxRoll = 3.5f, maxPitch = 2.5f;

        float spin, roll, pitch, baseY;

        void Reset() { car = GetComponent<CarController>(); }

        void Start()
        {
            if (body != null) baseY = body.localPosition.y;
            if (car != null && car.GetComponent<CarPlayerInput>() != null && car.GetComponent<CarFx>() == null)
                car.gameObject.AddComponent<CarFx>().car = car;
        }

        void LateUpdate()
        {
            if (car == null) return;
            float dt = Time.deltaTime;
            spin += car.ForwardSpeed / Mathf.Max(0.05f, wheelRadius) * Mathf.Rad2Deg * dt;
            spin = Mathf.Repeat(spin, 360f);
            if (spinWheels != null)
                for (int i = 0; i < spinWheels.Length; i++)
                    if (spinWheels[i] != null) spinWheels[i].localRotation = Quaternion.Euler(spin, 0f, 0f);
            if (steerPivots != null)
                for (int i = 0; i < steerPivots.Length; i++)
                    if (steerPivots[i] != null) steerPivots[i].localRotation = Quaternion.Euler(0f, car.SteerAngle, 0f);

            if (body != null)
            {
                float k = 1f - Mathf.Exp(-dt * 6f);
                roll = Mathf.Lerp(roll, Mathf.Clamp(car.LatAccel * 0.35f, -maxRoll, maxRoll), k);
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(-car.LongAccel * 0.25f, -maxPitch, maxPitch), k);
                body.localRotation = Quaternion.Euler(pitch, 0f, roll);
                // a little engine shake at idle and road buzz at speed
                float buzz = 0.004f + 0.004f * Mathf.Clamp01(Mathf.Abs(car.ForwardSpeed) / 25f);
                body.localPosition = new Vector3(body.localPosition.x, baseY + Mathf.Sin(Time.time * 47f) * buzz, body.localPosition.z);
            }
            if (brakeLights != null)
            {
                bool on = car.IsBraking && (Mathf.Abs(car.ForwardSpeed) > 0.05f || car.brakeInput > 0.1f);
                if (brakeLights.activeSelf != on) brakeLights.SetActive(on);
            }
            if (reverseLights != null)
            {
                bool rev = car.Gear < 0;
                if (reverseLights.activeSelf != rev) reverseLights.SetActive(rev);
            }
        }
    }
}
