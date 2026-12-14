using UnityEngine;

namespace DriveGame
{
    /// <summary>One 50 m piece of the endless city road. The streamer re-uses chunks and swaps their building meshes.</summary>
    public sealed class RoadChunk : MonoBehaviour
    {
        public enum Kind { Street, Crossing }
        public Kind kind;
        public MeshFilter leftSide, rightSide;   // swappable roadside blocks (buildings / parks)
        [System.NonSerialized] public float startZ;
        [System.NonSerialized] public bool inUse;
    }
}
