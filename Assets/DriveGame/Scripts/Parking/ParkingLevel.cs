using UnityEngine;

namespace DriveGame
{
    /// <summary>One parking challenge. Each level is a GameObject in DG_Parking (only the active one is shown).</summary>
    public sealed class ParkingLevel : MonoBehaviour
    {
        public string title = "Level";
        [TextArea] public string hint = "";
        public float timeLimit = 60f;
        public Transform start;
        public ParkingBay bay;
        public float topYaw;
        public Rigidbody[] movables;   // cones / barriers that can be knocked over

        Vector3[] p0;
        Quaternion[] r0;

        void CaptureIfNeeded()
        {
            if (p0 != null || movables == null) return;
            p0 = new Vector3[movables.Length];
            r0 = new Quaternion[movables.Length];
            for (int i = 0; i < movables.Length; i++)
            {
                if (movables[i] == null) continue;
                p0[i] = movables[i].transform.position;
                r0[i] = movables[i].transform.rotation;
            }
        }

        public void ResetMovables()
        {
            CaptureIfNeeded();
            if (movables == null) return;
            for (int i = 0; i < movables.Length; i++)
            {
                var rb = movables[i];
                if (rb == null) continue;
                rb.transform.SetPositionAndRotation(p0[i], r0[i]);
                rb.position = p0[i];
                rb.rotation = r0[i];
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.Sleep();
            }
        }

        void Awake() { CaptureIfNeeded(); }
    }

}
