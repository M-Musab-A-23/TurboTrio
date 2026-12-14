using UnityEngine;

namespace DriveGame
{
    /// <summary>The target bay: checks that all four corners of the car are inside the painted rectangle.</summary>
    public sealed class ParkingBay : MonoBehaviour
    {
        public Vector2 size = new Vector2(2.8f, 5.4f);   // width (local X), length (local Z)
        public GameObject idleVisual, insideVisual, arrow;
        bool inside;

        public bool Contains(Vector3[] corners)
        {
            float hx = size.x * 0.5f, hz = size.y * 0.5f;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 l = transform.InverseTransformPoint(corners[i]);
                if (Mathf.Abs(l.x) > hx || Mathf.Abs(l.z) > hz) return false;
            }
            return true;
        }

        public void SetInside(bool on)
        {
            if (on == inside) return;
            inside = on;
            if (idleVisual != null) idleVisual.SetActive(!on);
            if (insideVisual != null) insideVisual.SetActive(on);
        }

        public void ResetVisual()
        {
            inside = true;
            SetInside(false);
            if (arrow != null) arrow.SetActive(true);
        }

        public void SetDone()
        {
            SetInside(true);
            if (arrow != null) arrow.SetActive(false);
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(new Vector3(0, 0.05f, 0), new Vector3(size.x, 0.1f, size.y));
        }
    }
}
