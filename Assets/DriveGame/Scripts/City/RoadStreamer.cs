using System.Collections.Generic;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Endless road: a fixed pool of chunks is recycled from behind the player to the front, with random roadside
    /// blocks, so memory and draw calls stay constant no matter how far you drive.
    /// </summary>
    public sealed class RoadStreamer : MonoBehaviour
    {
        public Transform player;
        public float chunkLength = 50f;
        public float ahead = 330f, behind = 60f;
        public RoadChunk[] streets, crossings;
        public Mesh[] sideBlocks;          // street-side blocks (buildings, parks)
        public Mesh[] crossingBlocks;      // blocks with a gap for the cross street
        public int seed = 7;

        readonly List<RoadChunk> active = new List<RoadChunk>();
        float nextZ;
        int sinceCrossing;
        System.Random rng;

        void Start() { Restart(-chunkLength); }

        public void Restart(float fromZ)
        {
            rng = new System.Random(seed + (int)(Time.realtimeSinceStartup * 1000f));
            foreach (var c in streets) Hide(c);
            foreach (var c in crossings) Hide(c);
            active.Clear();
            nextZ = fromZ;
            sinceCrossing = 0;
            Fill();
        }

        static void Hide(RoadChunk c) { c.inUse = false; c.gameObject.SetActive(false); }

        void Update() { Fill(); }

        void Fill()
        {
            if (player == null) return;
            float pz = player.position.z;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i];
                if (c.startZ + chunkLength < pz - behind) { Hide(c); active.RemoveAt(i); }
            }
            int guard = 0;
            while (nextZ < pz + ahead && guard++ < 20) Place();
        }

        RoadChunk Take(RoadChunk[] pool)
        {
            foreach (var c in pool) if (!c.inUse) return c;
            return null;
        }

        void Place()
        {
            RoadChunk c = null;
            bool wantCrossing = nextZ > 60f && sinceCrossing >= 3 && rng.NextDouble() < 0.35;
            if (wantCrossing) c = Take(crossings);
            if (c == null) c = Take(streets);
            if (c == null) c = Take(crossings);
            if (c == null) { nextZ += chunkLength; return; }
            sinceCrossing = c.kind == RoadChunk.Kind.Crossing ? 0 : sinceCrossing + 1;
            c.inUse = true;
            c.startZ = nextZ;
            c.transform.position = new Vector3(0f, 0f, nextZ + chunkLength * 0.5f);
            var blocks = c.kind == RoadChunk.Kind.Crossing ? crossingBlocks : sideBlocks;
            if (blocks != null && blocks.Length > 0)
            {
                if (c.leftSide != null) c.leftSide.sharedMesh = blocks[rng.Next(blocks.Length)];
                if (c.rightSide != null) c.rightSide.sharedMesh = blocks[rng.Next(blocks.Length)];
            }
            c.gameObject.SetActive(true);
            active.Add(c);
            nextZ += chunkLength;
        }

        /// <summary>Is there a cross street at this z (used to keep coins and traffic tidy)?</summary>
        public bool IsCrossingAt(float z)
        {
            foreach (var c in active)
                if (c.kind == RoadChunk.Kind.Crossing && Mathf.Abs(z - (c.startZ + chunkLength * 0.5f)) < 8f) return true;
            return false;
        }
    }
}
