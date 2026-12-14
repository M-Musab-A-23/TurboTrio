using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// 2D physics vehicle for Hill Climb: a chassis and two wheels on WheelJoint2D suspension with motors.
    /// Gas drives the wheels (and tilts the car back in the air), brake stops / reverses (and tilts it forward).
    /// </summary>
    public sealed class HillVehicle : MonoBehaviour
    {
        public Rigidbody2D chassis, frontWheel, rearWheel;
        public WheelJoint2D frontJoint, rearJoint;
        public CircleCollider2D frontCollider, rearCollider;
        public Collider2D bodyCollider;
        public HeadSensor head;
        public int vehicleIndex;
        [Tooltip("Sign that makes positive throttle drive the car to the right.")]
        public float motorSign = -1f;

        [System.NonSerialized] public float gas, brake;
        [System.NonSerialized] public bool controlsEnabled;

        /// <summary>-1 reverse, 0 neutral, 1..5 forward (automatic mode uses 1 as "D").</summary>
        public int Gear { get; private set; } = 1;
        public bool SetGear(int g)
        {
            g = Mathf.Clamp(g, -1, Gearbox.Count);
            if (g < 0 && Speed > 1.2f) return false;
            if (g > 0 && Speed < -1.2f) return false;
            Gear = g;
            return true;
        }

        public float Torque { get; private set; }
        public float MaxWheelSpeed { get; private set; }
        public float AirTorque { get; private set; }
        public float FuelUse { get; private set; }
        public bool AllWheelDrive { get; private set; }
        public bool Grounded { get; private set; }
        public bool FrontGrounded { get; private set; }
        public bool RearGrounded { get; private set; }
        /// <summary>0..1, how strongly wheelie control is easing the motor right now (debug / HUD).</summary>
        public float Wheelie { get; private set; }
        public float Speed { get { return chassis.linearVelocity.x; } }
        public Vector2 Position { get { return chassis.position; } }

        /// <summary>How much faster than the car (m/s) the driven wheels may turn: a little wheel-spin, never a free spin-up.</summary>
        const float SlipSpeed = 2.6f;

        static readonly ContactPoint2D[] contacts = new ContactPoint2D[4];
        float wheelRadius = 0.4f;
        ContactFilter2D filter;
        PhysicsMaterial2D tyreMaterial;

        void Awake()
        {
            filter = new ContactFilter2D();
            filter.useTriggers = false;
        }

        /// <summary>Applies the vehicle definition, the bought upgrades and the stage (gravity, grip).</summary>
        public void Configure(HillVehicleDef def, int engine, int suspension, int tyres, HillStage stage)
        {
            // less torque in low gravity, otherwise the car just wheelies over
            Torque = def.torque * (1f + 0.16f * engine) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(stage.gravityScale));
            MaxWheelSpeed = def.maxWheelSpeed * (1f + 0.07f * engine);
            wheelRadius = Mathf.Max(0.1f, rearCollider.radius * Mathf.Abs(rearCollider.transform.lossyScale.x));
            AirTorque = def.airTorque;
            FuelUse = def.fuelUse;
            AllWheelDrive = def.awd;
            chassis.mass = def.chassisMass;
            frontWheel.mass = def.wheelMass;
            rearWheel.mass = def.wheelMass;
            foreach (var rb in new[] { chassis, frontWheel, rearWheel })
            {
                rb.gravityScale = stage.gravityScale;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
            chassis.angularDamping = 0.6f;
            chassis.centerOfMass = new Vector2(0.1f, -0.42f);
            frontWheel.angularDamping = 0.05f;
            rearWheel.angularDamping = 0.05f;
            foreach (var j in new[] { frontJoint, rearJoint })
            {
                var s = j.suspension;
                s.frequency = def.suspFreq + 0.35f * suspension;
                s.dampingRatio = Mathf.Min(0.95f, def.suspDamping + 0.04f * suspension);
                s.angle = 90f;
                j.suspension = s;
                j.useMotor = false;
            }
            if (tyreMaterial == null) tyreMaterial = new PhysicsMaterial2D("Tyre");
            tyreMaterial.friction = 1.05f * (1f + 0.12f * tyres);
            tyreMaterial.bounciness = 0.02f;
            frontCollider.sharedMaterial = tyreMaterial;
            rearCollider.sharedMaterial = tyreMaterial;
        }

        public void ResetTo(Vector2 pos)
        {
            Vector2 fOff = frontWheel.position - chassis.position, rOff = rearWheel.position - chassis.position;
            float a = chassis.rotation * Mathf.Deg2Rad;
            // rotate offsets back to an upright car
            fOff = Rotate(fOff, -a); rOff = Rotate(rOff, -a);
            foreach (var rb in new[] { chassis, frontWheel, rearWheel })
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.rotation = 0f;
            }
            chassis.position = pos;
            frontWheel.position = pos + fOff;
            rearWheel.position = pos + rOff;
            chassis.transform.position = new Vector3(pos.x, pos.y, 0f);
            chassis.transform.rotation = Quaternion.identity;
            frontWheel.transform.position = new Vector3(pos.x + fOff.x, pos.y + fOff.y, 0f);
            rearWheel.transform.position = new Vector3(pos.x + rOff.x, pos.y + rOff.y, 0f);
            Physics2D.SyncTransforms();
            gas = 0f; brake = 0f;
            Gear = 1;
            if (head != null) head.Hit = false;
        }

        static Vector2 Rotate(Vector2 v, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>True when the wheel touches the ground; <paramref name="normal"/> is the ground's "up" under it.</summary>
        bool Touching(Collider2D c, out Vector2 normal)
        {
            normal = Vector2.up;
            int n = c.GetContacts(filter, contacts);
            if (n <= 0) return false;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < n; i++) sum += contacts[i].normal;
            if (sum.y < 0f) sum = -sum;   // whichever way round the contact reports it, keep the ground's up side
            if (sum.sqrMagnitude > 1e-6f) normal = sum.normalized;
            return true;
        }

        void FixedUpdate()
        {
            Vector2 rearNormal;
            FrontGrounded = Touching(frontCollider, out _);
            RearGrounded = Touching(rearCollider, out rearNormal);
            Grounded = FrontGrounded || RearGrounded;
            float g = controlsEnabled ? gas : 0f, b = controlsEnabled ? brake : 0f;

            // Wheelie control: with only the rear wheel down and the nose far above the slope under it, ease the
            // motor off and lean the nose back down, so holding gas doesn't stand the car on its tail (the Moon!).
            float wheelie = 0f;
            if (RearGrounded && !FrontGrounded)
            {
                float slope = Mathf.Atan2(-rearNormal.x, rearNormal.y) * Mathf.Rad2Deg;
                float rel = Mathf.DeltaAngle(slope, chassis.rotation);
                rel += Mathf.Max(0f, chassis.angularVelocity) * 0.2f;   // look ahead: react before the nose is already up
                if (rel < 115f) wheelie = Mathf.InverseLerp(26f, 50f, rel);
            }
            Wheelie = wheelie;
            float drive = 1f - 0.85f * wheelie;

            if (b > 0.01f)
            {
                // the brake only brakes
                SetMotor(rearJoint, true, 0f, Torque * 2.2f);
                SetMotor(frontJoint, true, 0f, Torque * 2.2f);
            }
            else if (g > 0.01f && Gear < 0)
            {
                SetMotor(rearJoint, true, -motorSign * MaxWheelSpeed * 0.45f * g, Torque * 0.8f);
                SetMotor(frontJoint, AllWheelDrive, -motorSign * MaxWheelSpeed * 0.45f * g, Torque * 0.6f);
            }
            else if (g > 0.01f && Gear > 0)
            {
                float gearSpeed = 1f, gearPull = 1f;
                if (Gearbox.Manual) { gearSpeed = Gearbox.Speed[Gear - 1] * 0.75f + 0.25f; gearPull = Gearbox.Pull[Gear - 1]; }
                // Traction control: the driven wheels may only turn a little faster than the car is moving. Letting
                // them spin up freely kicks the chassis nose-up (that is what flipped the trucks onto their tails).
                float forward = Mathf.Max(0f, Vector2.Dot(chassis.linearVelocity, (Vector2)chassis.transform.right));
                float wheelSpeed = Mathf.Min(MaxWheelSpeed * gearSpeed * g, (forward + SlipSpeed) / wheelRadius * Mathf.Rad2Deg);
                SetMotor(rearJoint, true, motorSign * wheelSpeed, Torque * gearPull * drive);
                SetMotor(frontJoint, AllWheelDrive, motorSign * wheelSpeed, Torque * gearPull * (FrontGrounded ? 0.8f : 0.25f) * drive);
            }
            else
            {
                SetMotor(rearJoint, false, 0f, 0f);
                SetMotor(frontJoint, false, 0f, 0f);
            }

            // tilt: strong in the air, gentle on the ground (lets you balance like in the classic hill games)
            float gravityFeel = Mathf.Lerp(0.6f, 1f, chassis.gravityScale);
            float tilt = (g - b) * AirTorque * (Grounded ? 0.18f : 1f) * gravityFeel;
            if (tilt > 0f) tilt *= 1f - wheelie;
            float spin = chassis.angularVelocity;   // deg/s, + = nose up when driving right
            if ((tilt > 0f && spin > 200f) || (tilt < 0f && spin < -200f)) tilt = 0f;   // cap air spin so flips stay controllable
            if (g > 0.01f && wheelie > 0f) tilt -= AirTorque * 0.55f * wheelie * gravityFeel;
            if (tilt != 0f) chassis.AddTorque(tilt);
        }

        static void SetMotor(WheelJoint2D j, bool on, float speed, float torque)
        {
            if (!on) { if (j.useMotor) j.useMotor = false; return; }
            var m = j.motor;
            m.motorSpeed = speed;
            m.maxMotorTorque = torque;
            j.motor = m;
            if (!j.useMotor) j.useMotor = true;
        }
    }
}
