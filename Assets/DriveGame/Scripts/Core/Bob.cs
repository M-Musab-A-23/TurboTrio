using UnityEngine;

namespace DriveGame
{
    /// <summary>Gentle bobbing + spinning (floating arrows, coins).</summary>
    public sealed class Bob : MonoBehaviour
    {
        public float amplitude = 0.25f, speed = 2.2f, spin = 90f;
        Vector3 basePos;
        float phase;

        void Awake() { basePos = transform.localPosition; phase = Random.value * 6.28f; }

        void Update()
        {
            float t = Time.time * speed + phase;
            transform.localPosition = basePos + new Vector3(0f, Mathf.Sin(t) * amplitude, 0f);
            if (spin != 0f) transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
        }
    }
}
