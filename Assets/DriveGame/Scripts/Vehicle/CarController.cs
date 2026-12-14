using System;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Light-weight arcade car for flat worlds (parking + city). Kinematic bicycle model on a Rigidbody that is
    /// locked to the ground plane: no wheel colliders, no suspension maths, just a few lines per physics step.
    /// Collisions are still fully physical (walls, cones, traffic push the car around).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarController : MonoBehaviour
    {
        [Header("Engine & brakes (m/s, m/s²)")]
        public float maxForwardSpeed = 30f;
        public float maxReverseSpeed = 6f;
        public float acceleration = 7f;
        public float reverseAcceleration = 4f;
        public float brakeDeceleration = 16f;
        public float coastDeceleration = 1.4f;
        public float drag = 0.0004f;

        [Header("Steering")]
        public float wheelBase = 2.6f;
        public float maxSteerAngle = 38f;
        public float highSpeedSteerAngle = 8f;
        public float steerRate = 3.2f;
        public float steerReturnRate = 4.5f;
        public float lateralGrip = 22f;
        public float handbrakeGrip = 4.5f;
        public float yawResponse = 14f;

        [Header("Footprint used for parking checks (width, length)")]
        public Vector2 footprint = new Vector2(1.8f, 4.2f);

        [NonSerialized] public float driveInput, brakeInput, steerInput;
        [NonSerialized] public bool handbrakeInput;
        [NonSerialized] public bool controlsEnabled = true;

        public int Gear { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float LateralSpeed { get; private set; }
        public float Steer { get; private set; }
        public float SteerAngle { get; private set; }
        public float LongAccel { get; private set; }
        public float LatAccel { get; private set; }
        public bool IsBraking { get; private set; }
        public float Throttle { get; private set; }
        public float SpeedKmh { get { return Mathf.Abs(ForwardSpeed) * 3.6f; } }
        public Rigidbody Body { get; private set; }

        /// <summary>Raised on every new contact: (collision, impact speed along the contact normal in m/s).</summary>
        public event Action<Collision, float> Hit;
        public event Action<int> GearChanged;

        void Awake()
        {
            Gear = 1;
            Body = GetComponent<Rigidbody>();
            Body.useGravity = false;
            Body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearDamping = 0f;
            Body.angularDamping = 0f;
            Body.maxAngularVelocity = 12f;
        }

        float shiftTimer;

        /// <summary>-1 reverse, 0 neutral, 1..5 forward. Refused when it would wreck a real gearbox.</summary>
        public bool SetGear(int g)
        {
            g = Mathf.Clamp(g, -1, Gearbox.Count);
            if (g == Gear) return true;
            if (g < 0 && ForwardSpeed > 1.2f) return false;
            if (g > 0 && ForwardSpeed < -1.2f) return false;
            // downshifting far too fast would over-rev the engine
            if (g > 0 && g < Gear && ForwardSpeed > maxForwardSpeed * Gearbox.Speed[g - 1] * 1.2f) return false;
            shiftTimer = 0.16f;
            Gear = g;
            if (GearChanged != null) GearChanged(Gear);
            return true;
        }

        public void ResetTo(Vector3 position, Quaternion rotation)
        {
            if (Body == null) Body = GetComponent<Rigidbody>();
            position.y = transform.position.y;
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            ForwardSpeed = 0f; LateralSpeed = 0f; Steer = 0f; SteerAngle = 0f; LongAccel = 0f; LatAccel = 0f;
            driveInput = 0f; brakeInput = 0f; steerInput = 0f; handbrakeInput = false;
            if (Gear != 1) { Gear = 1; if (GearChanged != null) GearChanged(Gear); }
            Physics.SyncTransforms();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Quaternion rot = Body.rotation;
            Vector3 fwd = rot * Vector3.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 v = Body.linearVelocity; v.y = 0f;
            float vF = Vector3.Dot(v, fwd), vR = Vector3.Dot(v, right);

            float drive = controlsEnabled ? Mathf.Clamp01(driveInput) : 0f;
            float brake = controlsEnabled ? Mathf.Clamp01(brakeInput) : 0f;
            float steerIn = controlsEnabled ? Mathf.Clamp(steerInput, -1f, 1f) : 0f;
            bool hb = controlsEnabled && handbrakeInput;
            if (!controlsEnabled) brake = 1f;
            Throttle = drive;

            // steering (smoothed so keyboard steering feels analog)
            bool returning = Mathf.Abs(steerIn) < 0.01f || (Steer != 0f && Mathf.Sign(steerIn) != Mathf.Sign(Steer));
            Steer = Mathf.MoveTowards(Steer, steerIn, (returning ? steerReturnRate : steerRate) * dt);
            float speedT = Mathf.Clamp01(Mathf.Abs(vF) / Mathf.Max(1f, maxForwardSpeed));
            SteerAngle = Steer * Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, Mathf.Sqrt(speedT));

            // longitudinal
            float driveA = 0f, resist = 0f;
            int dir = Gear > 0 ? 1 : Gear < 0 ? -1 : 0;
            bool movingAgainstGear = vF * dir < -0.3f;
            if (Gear > 0 && !Gearbox.Manual)
            {
                int auto = Gearbox.Auto(Gear, Mathf.Clamp01(vF / Mathf.Max(1f, maxForwardSpeed)));
                if (auto != Gear) { Gear = auto; shiftTimer = 0.16f; if (GearChanged != null) GearChanged(Gear); }
            }
            shiftTimer = Mathf.Max(0f, shiftTimer - dt);
            if (drive > 0.001f && dir != 0)
            {
                if (movingAgainstGear) resist += brakeDeceleration * drive;
                else
                {
                    float top = dir > 0 ? maxForwardSpeed : maxReverseSpeed;
                    float accel = dir > 0 ? acceleration : reverseAcceleration;
                    if (Gear > 0 && Gearbox.Manual)
                    {
                        top *= Gearbox.Speed[Gear - 1];
                        accel *= Gearbox.Pull[Gear - 1];
                        // too high a gear for the speed: the engine labours
                        if (Gear > 1 && vF < maxForwardSpeed * Gearbox.Speed[Gear - 2] * 0.5f) accel *= 0.4f;
                    }
                    float headroom = Mathf.Clamp01(1f - (vF * dir) / top);
                    driveA = dir * accel * drive * Mathf.Sqrt(headroom);
                    if (shiftTimer > 0f) driveA *= 0.3f;
                }
            }
            if (brake > 0.001f) resist += brakeDeceleration * brake;
            if (hb) resist += brakeDeceleration * 0.75f;
            if (drive <= 0.001f && brake <= 0.001f) resist += coastDeceleration;
            resist += drag * vF * vF;
            IsBraking = brake > 0.05f || hb || (drive > 0.05f && movingAgainstGear);

            float newVF = vF + driveA * dt;
            float dec = resist * dt;
            if (newVF > 0f) newVF = Mathf.Max(0f, newVF - dec);
            else if (newVF < 0f) newVF = Mathf.Min(0f, newVF + dec);
            if (Mathf.Abs(newVF) < 0.02f && drive <= 0.001f) newVF = 0f;

            // sideways grip (lower with the handbrake => drifts)
            float grip = hb ? handbrakeGrip : lateralGrip;
            float newVR = Mathf.MoveTowards(vR, 0f, grip * dt);

            // yaw from the bicycle model
            float desiredYaw = newVF * Mathf.Tan(SteerAngle * Mathf.Deg2Rad) / wheelBase;
            if (hb) desiredYaw *= 1.4f;
            else
            {
                // never ask for more cornering than the tyres can give: keeps fast lane changes stable
                float maxYaw = lateralGrip * 1.15f / Mathf.Max(1f, Mathf.Abs(newVF));
                desiredYaw = Mathf.Clamp(desiredYaw, -maxYaw, maxYaw);
            }
            float yaw = Mathf.MoveTowards(Body.angularVelocity.y, desiredYaw, yawResponse * dt);

            Body.linearVelocity = fwd * newVF + right * newVR;
            Body.angularVelocity = new Vector3(0f, yaw, 0f);

            LongAccel = Mathf.Lerp(LongAccel, (newVF - ForwardSpeed) / dt, 0.2f);
            LatAccel = Mathf.Lerp(LatAccel, newVF * yaw, 0.2f);
            ForwardSpeed = newVF;
            LateralSpeed = newVR;
        }

        void OnCollisionEnter(Collision c)
        {
            float impact;
            if (c.contactCount > 0)
            {
                var cp = c.GetContact(0);
                impact = Mathf.Abs(Vector3.Dot(c.relativeVelocity, cp.normal));
            }
            else impact = c.relativeVelocity.magnitude;
            if (Hit != null) Hit(c, impact);
        }

        /// <summary>World-space corners of the footprint (for parking checks).</summary>
        public void GetCorners(Vector3[] corners, float inset = 0.05f)
        {
            float hw = footprint.x * 0.5f - inset, hl = footprint.y * 0.5f - inset;
            var t = transform;
            corners[0] = t.TransformPoint(new Vector3(-hw, 0f, -hl));
            corners[1] = t.TransformPoint(new Vector3(hw, 0f, -hl));
            corners[2] = t.TransformPoint(new Vector3(hw, 0f, hl));
            corners[3] = t.TransformPoint(new Vector3(-hw, 0f, hl));
        }
    }
}
