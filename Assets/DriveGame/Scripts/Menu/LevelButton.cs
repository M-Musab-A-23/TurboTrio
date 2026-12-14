using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>One tile of the parking level grid.</summary>
    public sealed class LevelButton : MonoBehaviour
    {
        public Button button;
        public Image background, lockIcon;
        public Text number, title;
        public Image[] stars;
    }
}
