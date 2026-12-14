using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>One city mission in the mission list.</summary>
    public sealed class MissionCard : MonoBehaviour
    {
        public Button play;
        public Image background, lockIcon;
        public Text title, goal, info;
        public Image[] stars;
    }
}
