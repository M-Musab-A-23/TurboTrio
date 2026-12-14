using UnityEngine;

namespace DriveGame
{
    /// <summary>Applies the paint colour chosen in the garage to the player's 3D car (swaps the body mesh).</summary>
    public static class PlayerPaint
    {
        public static void Apply(CarVisuals visuals, int paint)
        {
            if (visuals == null || visuals.body == null) return;
            var assets = DGAssets.I;
            if (assets == null || assets.playerBodies == null || assets.playerBodies.Length == 0) return;
            var mf = visuals.body.GetComponent<MeshFilter>();
            if (mf == null) return;
            paint = Mathf.Clamp(paint, 0, assets.playerBodies.Length - 1);
            if (assets.playerBodies[paint] != null) mf.sharedMesh = assets.playerBodies[paint];
        }
    }
}
