using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>
    /// Run-time pop-ups: confirmations and small option lists. Created on demand, fully usable with mouse, touch,
    /// keyboard and gamepad. Only one is open at a time and Esc closes it.
    /// </summary>
    public sealed class UIDialog : MonoBehaviour
    {
        static UIDialog open;
        static int closedFrame = -1;
        GameObject previousSelection;
        Action onCancel;
        readonly List<Button> buttons = new List<Button>();

        /// <summary>True while a dialog is up (and on the frame it closed, so Esc is not handled twice).</summary>
        public static bool IsOpen { get { return open != null || closedFrame == Time.frameCount; } }

        public struct Option
        {
            public Func<string> label;
            public Action click;
            public Option(Func<string> label, Action click) { this.label = label; this.click = click; }
        }

        static UIDialog Make(string title, string message, float height, float width, out Transform card)
        {
            Close();
            var canvas = UIKit.MakeCanvas(null, "Dialog", 500);
            var d = canvas.gameObject.AddComponent<UIDialog>();
            var es = EventSystem.current;
            d.previousSelection = es != null ? es.currentSelectedGameObject : null;
            var shade = UIKit.Img(canvas.transform, "Shade", null, new Color(0.01f, 0.02f, 0.04f, 0.78f), false, true);
            UIKit.Fill(shade.rectTransform);
            var panel = UIKit.Panel(shade.transform, "Card", new Color(0.09f, 0.11f, 0.17f, 1f), UIKit.MC, Vector2.zero, new Vector2(width, height), true);
            card = panel.transform;
            UIKit.Txt(card, "Title", title, 56, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -28), new Vector2(width - 60, 76));
            if (!string.IsNullOrEmpty(message))
                UIKit.Txt(card, "Message", message, 32, UIKit.Dim, TextAnchor.UpperCenter, UIKit.TC, new Vector2(0, -122), new Vector2(width - 90, 130), false);
            open = d;
            return d;
        }

        /// <summary>Two-button confirmation. The safe choice ("Cancel") has the initial focus.</summary>
        public static void Confirm(string title, string message, string yes, Color yesColor, Action onYes, Action onNo = null)
        {
            Transform card;
            var d = Make(title, message, 430f, 860f, out card);
            d.onCancel = onNo;
            var no = UIKit.Btn(card, "Cancel", "Cancel", UIKit.CardLight, UIKit.BC, new Vector2(-200, 40), new Vector2(360, 100), null, 40);
            var ok = UIKit.Btn(card, "Ok", yes, yesColor, UIKit.BC, new Vector2(200, 40), new Vector2(360, 100), null, 40);
            no.onClick.AddListener(() => { Close(); if (onNo != null) onNo(); });
            ok.onClick.AddListener(() => { Close(); if (onYes != null) onYes(); });
            Link(no, null, null, null, ok);
            Link(ok, null, null, no, null);
            UIFocus.Select(no);
        }

        /// <summary>A vertical list of buttons whose labels refresh after every click (settings, key bindings).</summary>
        public static void Menu(string title, string message, IList<Option> options, Action onClose = null)
        {
            Transform card;
            float top = string.IsNullOrEmpty(message) ? 130f : 230f;
            float step = options.Count > 8 ? 68f : 78f;
            var d = Make(title, message, top + options.Count * step + 130f, 760f, out card);
            d.onCancel = onClose;
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                var b = UIKit.Btn(card, "Option" + i, o.label(), UIKit.CardLight, UIKit.TC, new Vector2(0, -top - i * step), new Vector2(660, step - 8f), null, 32);
                d.buttons.Add(b);
                b.onClick.AddListener(() =>
                {
                    o.click();
                    if (open != d) return;
                    for (int k = 0; k < options.Count; k++) UIKit.SetLabel(d.buttons[k], options[k].label());
                });
            }
            var done = UIKit.Btn(card, "Done", "Done", UIKit.Green, UIKit.BC, new Vector2(0, 30), new Vector2(360, 90), null, 40);
            done.onClick.AddListener(() => { Close(); if (onClose != null) onClose(); });
            d.buttons.Add(done);
            int n = d.buttons.Count;
            for (int i = 0; i < n; i++) Link(d.buttons[i], d.buttons[(i + n - 1) % n], d.buttons[(i + 1) % n], null, null);
            UIFocus.Select(d.buttons[0]);
        }

        public static void SetLabel(int index, string text)
        {
            if (open != null && index >= 0 && index < open.buttons.Count) UIKit.SetLabel(open.buttons[index], text);
        }

        /// <summary>Keyboard focus stays inside the dialog.</summary>
        static void Link(Button b, Button up, Button down, Button left, Button right)
        {
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
            b.navigation = nav;
        }

        public static void Close()
        {
            if (open == null) return;
            var d = open;
            open = null;
            closedFrame = Time.frameCount;
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(d.previousSelection);
            Destroy(d.gameObject);
        }

        /// <summary>Set while a dialog is waiting for a key press, so Esc goes to that instead.</summary>
        public static bool Capturing;

        void Update()
        {
            if (open != this || Capturing || !DGInput.PausePressed) return;
            var cancel = onCancel;
            Close();
            if (cancel != null) cancel();
        }

        void OnDestroy() { if (open == this) open = null; }
    }

    /// <summary>Keyboard / gamepad focus for menus: remembers the screen's default button and restores it.</summary>
    public static class UIFocus
    {
        static Selectable fallback;

        /// <summary>True after keyboard or gamepad navigation, false after the mouse is used (hides the focus ring).</summary>
        public static bool KeyboardMode;

        public static void Select(Selectable s)
        {
            fallback = s;
            var es = EventSystem.current;
            if (es == null || s == null) return;
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(s.gameObject);
        }

        /// <summary>Drop focus so driving keys (Space, arrows) can never press a button.</summary>
        public static void Clear()
        {
            fallback = null;
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
        }

        public static void Tick()
        {
            if (DGInput.PointerUsed) KeyboardMode = false;
            if (!DGInput.NavigatePressed) return;
            KeyboardMode = true;
            var es = EventSystem.current;
            if (es == null || fallback == null || !fallback.isActiveAndEnabled) return;
            var cur = es.currentSelectedGameObject;
            if (cur == null || !cur.activeInHierarchy) es.SetSelectedGameObject(fallback.gameObject);
        }
    }
}
