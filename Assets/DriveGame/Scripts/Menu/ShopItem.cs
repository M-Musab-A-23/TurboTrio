using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>A selectable / buyable card (hill stage, hill vehicle or paint colour).</summary>
    public sealed class ShopItem : MonoBehaviour
    {
        public Button button;
        public Image background, frame, swatch, lockIcon, coinIcon;
        public Text title, info, price;
    }
}
