using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>One upgrade line (engine, suspension, tyres, fuel) with level pips and a buy button.</summary>
    public sealed class UpgradeRow : MonoBehaviour
    {
        public Text title;
        public Image[] pips;
        public Button buy;
        public Text cost;
    }
}
