using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    [Flags]
    public enum HudParts { None = 0, Timer = 1, Speed = 2, Distance = 4, Bar = 8, Progress = 16, Objective = 32, Hits = 64 }

    /// <summary>
    /// In-game HUD shared by the three modes: pause button, coins, timer, speed, distance, a status bar
    /// (damage / fuel), centre messages, floating "toasts", a park-progress ring and the pause / result pop-ups.
    /// Built in the editor by the scene builders (see <see cref="Build"/>), so it is visible and editable in the scene.
    /// </summary>
    public sealed class HUD : MonoBehaviour
    {
        public Button pauseButton;
        public Text coinsText, timerText, titleText, objectiveText, speedText, speedUnit, distanceText, hitsText;
        public RectTransform barFill;
        public Image barFillImage, barIcon;
        public GameObject barRoot;
        public Text bigText, subText;
        public Text[] toasts;
        public GameObject progressRoot;
        public Image progressFill;

        public GameObject pausePanel;
        public Button resumeButton, restartButton, menuButton, soundButton;
        public Image soundIcon;

        public GameObject resultPanel;
        public Text resultTitle, resultSub, resultStats, resultReward;
        public Image[] resultStars;
        public Button resultNext, resultRetry, resultMenu;

        public Sprite soundOn, soundOff;

        int lastCoins = int.MinValue, lastTimer = int.MinValue, lastSpeed = int.MinValue;
        bool lastWarn;
        float bigTimer, bigDuration;
        readonly float[] toastAge = new float[4];
        int toastNext;
        Coroutine starsRoutine;
        Image titlePlate, objectivePlate, distancePlate;
        Text barLabelText;
        string barName;
        int barPercent = -1;
        float objectiveAge;
        Button settingsInPause;

        /// <summary>Dark backing so light text stays readable over sky and road.</summary>
        Image Plate(Text t)
        {
            if (t == null || DGAssets.I == null) return null;
            var p = UIKit.Img(t.transform.parent, t.name + "Plate", DGAssets.I.round, new Color(0.04f, 0.06f, 0.10f, 0.72f), true);
            p.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
            return p;
        }

        static void FitPlate(Image plate, Text t)
        {
            if (plate == null) return;
            bool show = !string.IsNullOrEmpty(t.text);
            plate.gameObject.SetActive(show);
            if (!show) return;
            var src = t.rectTransform;
            float w = Mathf.Min(src.sizeDelta.x, t.preferredWidth + 40f);
            float x = src.anchoredPosition.x;
            if (t.alignment == TextAnchor.MiddleRight) x += 20f;
            UIKit.Set(plate.rectTransform, src.anchorMin, src.pivot, new Vector2(x, src.anchoredPosition.y), new Vector2(w, src.sizeDelta.y - 4f));
        }

        /// <summary>Adds the "Settings" button to the pause card (scenes are generated, so this is done at run time).</summary>
        public Button AddPauseSettings()
        {
            if (settingsInPause != null || pausePanel == null || menuButton == null) return settingsInPause;
            var card = (RectTransform)menuButton.transform.parent;
            card.sizeDelta = new Vector2(card.sizeDelta.x, 720f);
            var mrt = (RectTransform)menuButton.transform;
            settingsInPause = UIKit.Btn(card, "Settings", "Settings", UIKit.CardLight, UIKit.TC, mrt.anchoredPosition, new Vector2(440, 100), DGAssets.I.settings, 44);
            mrt.anchoredPosition += new Vector2(0f, -122f);
            return settingsInPause;
        }

        // ------------------------------------------------------------------ runtime API
        public void SetCoins(int coins)
        {
            if (coinsText == null || coins == lastCoins) return;
            lastCoins = coins;
            coinsText.text = coins.ToString("N0");
        }

        public void SetTimer(float seconds, bool warn)
        {
            if (timerText == null) return;
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (s == lastTimer && warn == lastWarn) return;
            lastTimer = s; lastWarn = warn;
            timerText.text = (s / 60) + ":" + (s % 60).ToString("00");
            timerText.color = warn ? UIKit.Red : Color.white;
        }

        public void SetTimerText(string text, Color color)
        {
            if (timerText == null) return;
            lastTimer = int.MinValue;
            timerText.text = text;
            timerText.color = color;
        }

        public void SetSpeed(float kmh)
        {
            if (speedText == null) return;
            bool mph = Save.D.mph;
            int v = Mathf.RoundToInt(mph ? kmh * 0.621371f : kmh);
            if (v == lastSpeed) return;
            lastSpeed = v;
            speedText.text = v.ToString();
            if (speedUnit != null) speedUnit.text = mph ? "mph" : "km/h";
        }

        public void SetDistance(string text)
        {
            if (distanceText == null) return;
            distanceText.text = text;
            if (distancePlate == null) distancePlate = Plate(distanceText);
            FitPlate(distancePlate, distanceText);
        }

        public void SetTitle(string text)
        {
            if (titleText == null) return;
            titleText.text = text;
            titleText.color = Color.white;
            if (titlePlate == null) titlePlate = Plate(titleText);
            FitPlate(titlePlate, titleText);
        }

        /// <summary>The objective is shown for a few seconds after it changes, then fades out of the way.</summary>
        public void SetObjective(string text)
        {
            if (objectiveText == null) return;
            objectiveText.text = text;
            objectiveAge = 0f;
            if (objectivePlate == null) objectivePlate = Plate(objectiveText);
            FitPlate(objectivePlate, objectiveText);
            FadeObjective(1f);
        }

        void FadeObjective(float a)
        {
            objectiveText.canvasRenderer.SetAlpha(a);
            if (objectivePlate != null) objectivePlate.canvasRenderer.SetAlpha(a);
        }
        public void SetHits(string text, Color c) { if (hitsText != null) { hitsText.text = text; hitsText.color = c; } }

        public void SetBar(float value, Color color)
        {
            if (barFill == null) return;
            value = Mathf.Clamp01(value);
            barFill.anchorMax = new Vector2(Mathf.Max(0.02f, value), 1f);
            if (barFillImage != null) barFillImage.color = color;
            if (barLabelText == null && barFill.parent != null)
            {
                var lt = barFill.parent.Find("Label");
                if (lt != null) { barLabelText = lt.GetComponent<Text>(); barName = barLabelText.text == "CAR" ? "HEALTH" : barLabelText.text; }
            }
            int pct = Mathf.CeilToInt(value * 100f);
            if (barLabelText != null && pct != barPercent) { barPercent = pct; barLabelText.text = barName + "  " + pct + "%"; }
        }

        public void SetProgress(float v)
        {
            if (progressRoot == null) return;
            bool show = v >= 0f;
            if (progressRoot.activeSelf != show) progressRoot.SetActive(show);
            if (show && progressFill != null) progressFill.fillAmount = Mathf.Clamp01(v);
        }

        /// <summary>Big centre message. duration &lt;= 0 keeps it until cleared.</summary>
        public void Big(string text, Color color, float duration, string sub = null)
        {
            if (bigText == null) return;
            bigText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            bigText.text = text;
            bigText.color = color;
            bigText.transform.localScale = Vector3.one * 1.35f;
            bigTimer = 0f;
            bigDuration = duration;
            if (subText != null)
            {
                subText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
                subText.text = sub ?? "";
            }
        }

        public void ClearBig()
        {
            if (bigText != null) bigText.gameObject.SetActive(false);
            if (subText != null) subText.gameObject.SetActive(false);
            bigDuration = 0f;
        }

        public void Toast(string text, Color color)
        {
            if (toasts == null || toasts.Length == 0) return;
            int i = toastNext;
            toastNext = (toastNext + 1) % toasts.Length;
            for (int k = 0; k < toasts.Length; k++)
                if (k != i && toasts[k].gameObject.activeSelf) toasts[k].rectTransform.anchoredPosition += new Vector2(0f, 62f);
            var t = toasts[i];
            t.gameObject.SetActive(true);
            t.text = text;
            t.color = color;
            t.rectTransform.anchoredPosition = new Vector2(0f, -330f);
            toastAge[i] = 0f;
        }

        public void ShowPause(bool on)
        {
            if (on && pausePanel != null && pausePanel.transform.childCount > 0) UIAppear.Add(pausePanel.transform.GetChild(pausePanel.transform.childCount - 1).gameObject);
           
            if (pausePanel != null) pausePanel.SetActive(on);
            RefreshSoundIcon();
        }

        public void RefreshSoundIcon()
        {
            if (soundIcon != null) soundIcon.sprite = Save.D.sound ? soundOn : soundOff;
        }

        public void ShowResults(string title, Color titleColor, string sub, int stars, string stats, int reward, bool canNext)
        {
            if (resultPanel == null) return;
            resultPanel.SetActive(true);
            resultTitle.text = title;
            resultTitle.color = titleColor;
            resultSub.text = sub ?? "";
            resultStats.text = stats ?? "";
            resultReward.transform.parent.gameObject.SetActive(reward > 0);
            resultReward.text = "+" + reward.ToString("N0");
            if (resultNext != null) resultNext.gameObject.SetActive(canNext);
            if (resultPanel != null && resultPanel.transform.childCount > 0) UIAppear.Add(resultPanel.transform.GetChild(resultPanel.transform.childCount - 1).gameObject);
            if (stars > 0) Confetti.Burst();
            UIFocus.Clear();
            StartCoroutine(FocusLater(canNext && resultNext != null ? resultNext : resultRetry));
            bool showStars = stars >= 0;
            for (int i = 0; i < resultStars.Length; i++)
            {
                resultStars[i].gameObject.SetActive(showStars);
                resultStars[i].color = new Color(0.25f, 0.28f, 0.34f, 1f);
                resultStars[i].transform.localScale = Vector3.one;
            }
            if (starsRoutine != null) StopCoroutine(starsRoutine);
            if (showStars && stars > 0) starsRoutine = StartCoroutine(StarsIn(stars));
        }

        public void HideResults()
        {
            if (resultPanel != null && resultPanel.activeSelf) { resultPanel.SetActive(false); UIFocus.Clear(); }
        }

        // a short delay, so a key still held from driving cannot press a result button
        IEnumerator FocusLater(Button b)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            if (resultPanel.activeSelf) UIFocus.Select(b);
        }

        IEnumerator StarsIn(int stars)
        {
            for (int i = 0; i < stars && i < resultStars.Length; i++)
            {
                float t0 = Time.unscaledTime;
                while (Time.unscaledTime - t0 < 0.28f) yield return null;
                resultStars[i].color = UIKit.Gold;
                resultStars[i].transform.localScale = Vector3.one * 1.45f;
                DGAudio.PlayUI(DGAudio.Star, 0.8f, 1f + i * 0.12f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (bigText != null && bigText.gameObject.activeSelf)
            {
                bigTimer += dt;
                float s = Mathf.Lerp(bigText.transform.localScale.x, 1f, 1f - Mathf.Exp(-dt * 14f));
                bigText.transform.localScale = new Vector3(s, s, 1f);
                if (bigDuration > 0f && bigTimer > bigDuration) ClearBig();
            }
            if (objectiveText != null && Time.timeScale > 0f)
            {
                objectiveAge += Time.deltaTime;
                if (objectiveAge > 5f) FadeObjective(Mathf.Clamp01(1f - (objectiveAge - 5f)));
            }
            if (toasts != null)
            {
                for (int i = 0; i < toasts.Length; i++)
                {
                    var t = toasts[i];
                    if (!t.gameObject.activeSelf) continue;
                    toastAge[i] += dt;
                    float a = toastAge[i];
                    var p = t.rectTransform.anchoredPosition;
                    p.y += dt * 25f;
                    t.rectTransform.anchoredPosition = p;
                    var c = t.color;
                    c.a = a < 1.0f ? 1f : Mathf.Clamp01(1f - (a - 1.0f) / 0.5f);
                    t.color = c;
                    if (a > 1.5f) t.gameObject.SetActive(false);
                }
            }
            if (resultStars != null)
                for (int i = 0; i < resultStars.Length; i++)
                {
                    var tr = resultStars[i].transform;
                    if (tr.localScale.x > 1.001f)
                    {
                        float s = Mathf.Lerp(tr.localScale.x, 1f, 1f - Mathf.Exp(-dt * 10f));
                        tr.localScale = new Vector3(s, s, 1f);
                    }
                }
        }

        // ------------------------------------------------------------------ builder (used at edit time)
        public static HUD Build(Transform canvas, DGAssets a, HudParts parts, string barLabel, Sprite barSprite)
        {
            UIKit.A = a;
            var root = UIKit.Fill(UIKit.Node(canvas, "HUD"));
            root.gameObject.AddComponent<Canvas>();                       // nested canvas: HUD text changes don't rebuild the rest of the UI
            root.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var hud = root.gameObject.AddComponent<HUD>();
            hud.soundOn = a.sound; hud.soundOff = a.soundOff;

            hud.pauseButton = UIKit.NoFocus(UIKit.IconBtn(root, "PauseButton", a.pause, UIKit.Card, UIKit.TL, new Vector2(28, -28), 104));

            var coins = UIKit.Panel(root, "Coins", UIKit.Card, UIKit.TL, new Vector2(150, -36), new Vector2(250, 88));
            var ci = UIKit.Img(coins.transform, "CoinIcon", a.coin, Color.white);
            UIKit.Set(ci.rectTransform, UIKit.ML, new Vector2(14, 0), new Vector2(60, 60));
            hud.coinsText = UIKit.Txt(coins.transform, "Value", "0", 44, UIKit.Gold, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(86, 0), new Vector2(160, 70));

            if ((parts & HudParts.Bar) != 0)
            {
                var bar = UIKit.Panel(root, "StatusBar", UIKit.Card, UIKit.TL, new Vector2(28, -148), new Vector2(390, 60));
                hud.barRoot = bar.gameObject;
                var ico = UIKit.Img(bar.transform, "Icon", barSprite, Color.white);
                UIKit.Set(ico.rectTransform, UIKit.ML, new Vector2(10, 0), new Vector2(44, 44));
                hud.barIcon = ico;
                var track = UIKit.Img(bar.transform, "Track", a.round, new Color(1, 1, 1, 0.12f), true);
                UIKit.Fill(track.rectTransform);
                track.rectTransform.offsetMin = new Vector2(64, 12); track.rectTransform.offsetMax = new Vector2(-14, -12);
                var fill = UIKit.Img(track.transform, "Fill", a.round, UIKit.Green, true);
                var frt = fill.rectTransform;
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.pivot = new Vector2(0, 0.5f);
                frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                hud.barFill = frt; hud.barFillImage = fill;
                var lbl = UIKit.Txt(track.transform, "Label", barLabel, 24, Color.white, TextAnchor.MiddleCenter);
                UIKit.Fill(lbl.rectTransform);
            }

            hud.titleText = UIKit.Txt(root, "Title", "", 34, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -22), new Vector2(1100, 50));
            if ((parts & HudParts.Objective) != 0)
                hud.objectiveText = UIKit.Txt(root, "Objective", "", 34, UIKit.Gold, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -84), new Vector2(1200, 56));

            if ((parts & HudParts.Speed) != 0)
            {
                var sp = UIKit.Panel(root, "Speed", UIKit.Card, UIKit.TR, new Vector2(-28, -28), new Vector2(250, 124));
                hud.speedText = UIKit.Txt(sp.transform, "Value", "0", 74, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -4), new Vector2(240, 84));
                hud.speedUnit = UIKit.Txt(sp.transform, "Unit", "km/h", 26, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.BC, new Vector2(0, 8), new Vector2(240, 34));
            }
            float ry = (parts & HudParts.Speed) != 0 ? -166f : -36f;
            if ((parts & HudParts.Timer) != 0)
            {
                hud.timerText = UIKit.Txt(root, "Timer", "0:00", 72, Color.white, TextAnchor.MiddleRight, UIKit.TR, new Vector2(-32, ry), new Vector2(420, 82));
                ry -= 86f;
            }
            if ((parts & HudParts.Distance) != 0)
            {
                hud.distanceText = UIKit.Txt(root, "Distance", "", 38, Color.white, TextAnchor.MiddleRight, UIKit.TR, new Vector2(-32, ry), new Vector2(560, 54));
                ry -= 56f;
            }
            if ((parts & HudParts.Hits) != 0)
                hud.hitsText = UIKit.Txt(root, "Hits", "", 34, Color.white, TextAnchor.MiddleRight, UIKit.TR, new Vector2(-32, ry), new Vector2(560, 50));

            if ((parts & HudParts.Progress) != 0)
            {
                var pr = UIKit.Node(root, "ParkProgress");
                UIKit.Set(pr, UIKit.BC, new Vector2(0, 40), new Vector2(150, 150));
                var bgc = UIKit.Img(pr, "Back", a.circle, new Color(0f, 0f, 0f, 0.5f));
                UIKit.Fill(bgc.rectTransform);
                var ring = UIKit.Img(pr, "Fill", a.ring, UIKit.Green);
                UIKit.Fill(ring.rectTransform, 4);
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillClockwise = true;
                ring.fillAmount = 0.3f;
                hud.progressFill = ring;
                UIKit.Fill(UIKit.Txt(pr, "P", "P", 70, Color.white, TextAnchor.MiddleCenter).rectTransform);
                hud.progressRoot = pr.gameObject;
                pr.gameObject.SetActive(false);
            }

            hud.bigText = UIKit.Txt(root, "BigMessage", "", 112, UIKit.Gold, TextAnchor.MiddleCenter, UIKit.MC, new Vector2(0, 190), new Vector2(1700, 170));
            hud.bigText.gameObject.SetActive(false);
            hud.subText = UIKit.Txt(root, "SubMessage", "", 42, Color.white, TextAnchor.MiddleCenter, UIKit.MC, new Vector2(0, 92), new Vector2(1500, 120));
            hud.subText.gameObject.SetActive(false);

            hud.toasts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var t = UIKit.Txt(root, "Toast" + i, "", 46, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -330), new Vector2(1000, 64));
                var edge = t.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(0.03f, 0.05f, 0.09f, 0.85f);
                edge.effectDistance = new Vector2(2.5f, -2.5f);
                t.gameObject.SetActive(false);
                hud.toasts[i] = t;
            }

            BuildPause(hud, root, a);
            BuildResults(hud, root, a);
            return hud;
        }

        static void BuildPause(HUD hud, Transform root, DGAssets a)
        {
            var shade = UIKit.Img(root, "PausePanel", null, UIKit.Shade, false, true);
            UIKit.Fill(shade.rectTransform);
            hud.pausePanel = shade.gameObject;
            var card = UIKit.Panel(shade.transform, "Card", UIKit.Card, UIKit.MC, Vector2.zero, new Vector2(640, 600), true);
            UIKit.Txt(card.transform, "Title", "PAUSED", 72, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -40), new Vector2(600, 90));
            hud.resumeButton = UIKit.Btn(card.transform, "Resume", "Resume", UIKit.Green, UIKit.TC, new Vector2(0, -160), new Vector2(440, 100), a.play, 44);
            hud.restartButton = UIKit.Btn(card.transform, "Restart", "Restart", UIKit.Blue, UIKit.TC, new Vector2(0, -282), new Vector2(440, 100), a.retry, 44);
            hud.menuButton = UIKit.Btn(card.transform, "Menu", "Main Menu", UIKit.CardLight, UIKit.TC, new Vector2(0, -404), new Vector2(440, 100), a.home, 44);
            hud.soundButton = UIKit.IconBtn(card.transform, "Sound", a.sound, UIKit.CardLight, UIKit.TR, new Vector2(-24, -24), 84);
            hud.soundIcon = hud.soundButton.transform.Find("Icon").GetComponent<Image>();
            UIKit.Txt(card.transform, "Keys", "Esc = resume    M = mute    C = camera    R = reset car    Q / E = gears", 24, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.BC, new Vector2(0, 26), new Vector2(600, 40), false);
            shade.gameObject.SetActive(false);
        }

        static void BuildResults(HUD hud, Transform root, DGAssets a)
        {
            var shade = UIKit.Img(root, "ResultPanel", null, UIKit.Shade, false, true);
            UIKit.Fill(shade.rectTransform);
            hud.resultPanel = shade.gameObject;
            var card = UIKit.Panel(shade.transform, "Card", UIKit.Card, UIKit.MC, Vector2.zero, new Vector2(900, 720), true);
            hud.resultTitle = UIKit.Txt(card.transform, "Title", "PARKED!", 84, UIKit.Gold, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -34), new Vector2(860, 110));
            hud.resultSub = UIKit.Txt(card.transform, "Sub", "", 36, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -136), new Vector2(860, 50));
            hud.resultStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var s = UIKit.Img(card.transform, "Star" + i, a.star, new Color(0.25f, 0.28f, 0.34f));
                float size = i == 1 ? 140f : 112f;
                UIKit.Set(s.rectTransform, UIKit.TC, new Vector2((i - 1) * 150f, i == 1 ? -196f : -214f), new Vector2(size, size));
                hud.resultStars[i] = s;
            }
            hud.resultStats = UIKit.Txt(card.transform, "Stats", "", 36, Color.white, TextAnchor.UpperCenter, UIKit.TC, new Vector2(0, -360), new Vector2(820, 170), false);
            hud.resultStats.lineSpacing = 1.1f;
            var rw = UIKit.Panel(card.transform, "Reward", UIKit.CardLight, UIKit.BC, new Vector2(0, 170), new Vector2(330, 80));
            var rci = UIKit.Img(rw.transform, "CoinIcon", a.coin, Color.white);
            UIKit.Set(rci.rectTransform, UIKit.ML, new Vector2(18, 0), new Vector2(56, 56));
            hud.resultReward = UIKit.Txt(rw.transform, "Value", "+0", 46, UIKit.Gold, TextAnchor.MiddleCenter, UIKit.MC, new Vector2(30, 0), new Vector2(240, 70));
            hud.resultMenu = UIKit.Btn(card.transform, "ResultMenu", "Menu", UIKit.CardLight, UIKit.BC, new Vector2(-280, 34), new Vector2(250, 100), a.home, 40);
            hud.resultRetry = UIKit.Btn(card.transform, "ResultRetry", "Retry", UIKit.Blue, UIKit.BC, new Vector2(0, 34), new Vector2(250, 100), a.retry, 40);
            hud.resultNext = UIKit.Btn(card.transform, "ResultNext", "Next", UIKit.Green, UIKit.BC, new Vector2(280, 34), new Vector2(250, 100), a.next, 40);
            shade.gameObject.SetActive(false);
        }
    }
}
