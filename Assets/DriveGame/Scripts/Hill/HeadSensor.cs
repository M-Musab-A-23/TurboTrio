using UnityEngine;

namespace DriveGame
{
    /// <summary>Trigger on the driver's head: touching the ground ends the run (like the classic hill-climb games).</summary>
    public sealed class HeadSensor : MonoBehaviour
    {
        [System.NonSerialized] public bool Hit;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.isTrigger) return;
            if (other.GetComponent<HillGround>() != null) Hit = true;
        }
    }
}
