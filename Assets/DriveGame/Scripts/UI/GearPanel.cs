using System;
using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>Always-visible gear selector: big current gear, the gate (R N D or R N 1-5) and up / down buttons.</summary>
    public sealed class GearPanel : MonoBehaviour
    {
        Func<int> gear;
        Text big, gate;
        int shown = int.MinValue;
        bool shownManual;
        float pop;

        /// <summary>Show which internal gear the automatic is in (cars only).</summary>
        public bool showStep = true;

        public static GearPanel Create(Transform hudRoot, Func<int> gear, Action<int> shift)
        {
            var bg = UIKit.Panel(hudRoot, "GearPanel", UIKit.Card, UIKit.BR, new Vector2(-270, 360), new Vector2(330, 170), true);
            var p = bg.gameObject.AddComponent<GearPanel>();
            p.gear = gear;
            // sit under the pause and result screens, so they dim and cover the panel
            var hud = hudRoot.GetComponentInParent<HUD>();
            if (hud != null && hud.pausePanel != null)
            {
                var shade = hud.pausePanel.transform;
                bg.transform.SetParent(shade.parent, false);
                bg.transform.SetSiblingIndex(shade.GetSiblingIndex());
            }
            UIKit.Txt(bg.transform, "Caption", "GEAR", 22, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -6), new Vector2(150, 28), false);
            p.big = UIKit.Txt(bg.transform, "Gear", "D", 84, UIKit.Green, TextAnchor.MiddleCenter, UIKit.MC, new Vector2(0, 8), new Vector2(130, 100));
            p.gate = UIKit.Txt(bg.transform, "Gate", "", 24, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.BC, new Vector2(0, 8), new Vector2(320, 34), false);
            var down = UIKit.NoFocus(UIKit.Btn(bg.transform, "Down", "-\n<size=20>Q</size>", UIKit.CardLight, UIKit.ML, new Vector2(12, 8), new Vector2(84, 96), null, 40));
            var up = UIKit.NoFocus(UIKit.Btn(bg.transform, "Up", "+\n<size=20>E</size>", UIKit.CardLight, UIKit.MR, new Vector2(-12, 8), new Vector2(84, 96), null, 40));
            down.onClick.AddListener(() => shift(-1));
            up.onClick.AddListener(() => shift(1));
            return p;
        }

        void Update()
        {
            int g = gear();
            bool manual = Gearbox.Manual;
            if (g != shown || manual != shownManual)
            {
                pop = 1f;
                shown = g; shownManual = manual;
                big.text = Gearbox.Name(g);
                big.color = g > 0 ? UIKit.Green : g < 0 ? UIKit.Red : UIKit.Gold;
                string on = "<color=#FFFFFF><b>", off = "</b></color>";
                var names = manual ? new[] { "R", "N", "1", "2", "3", "4", "5" } : new[] { "R", "N", "D" };
                int sel = manual ? g + 1 : (g > 0 ? 2 : g + 1);
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < names.Length; i++) sb.Append(i == sel ? on + names[i] + off : names[i]).Append(i < names.Length - 1 ? "   " : "");
                if (!manual && g > 0 && showStep) sb.Append("   <size=20>(").Append(g).Append(")</size>");
                gate.text = sb.ToString();
            }
            pop = Mathf.Max(0f, pop - Time.unscaledDeltaTime * 5f);
            big.rectTransform.localScale = Vector3.one * (1f + 0.3f * pop);
        }
    }
}
