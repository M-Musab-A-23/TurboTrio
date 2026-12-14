using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>On-screen controls: steering wheel (drag to turn), gas and brake pedals, gear lever, camera and horn.</summary>
    public sealed class TouchControls : MonoBehaviour
    {
        public SteeringWheelUI wheel;
        public PedalUI gas, brake;
        public Button gearButton, cameraButton, hornButton;
        public Text gearText;
        public GameObject[] touchOnly;   // hidden when on-screen controls are switched off

        static bool keyboardPlayer;     // remembered for the session
        bool allowed = true;
        [System.NonSerialized] public CarController car;

        public void SetTouchVisible(bool visible)
        {
            allowed = visible;
            Apply(visible && !keyboardPlayer);
        }

        void Update()
        {
                        if (!allowed) return;
            if (!keyboardPlayer && !DGInput.Injecting && DGInput.KeyboardDriving) { keyboardPlayer = true; Apply(false); }
            else if (keyboardPlayer && DGInput.TouchUsed) { keyboardPlayer = false; Apply(true); }
        }

        void Apply(bool visible)
        {
            if (touchOnly == null) return;
            foreach (var g in touchOnly) if (g != null) g.SetActive(visible && (gearButton == null || g != gearButton.gameObject));
            if (!visible) DGInput.ClearTouch();
        }

        public void SetGear(int gear)
        {
            if (gearText == null) return;
            gearText.text = Gearbox.Name(gear);
            gearText.color = gear > 0 ? UIKit.Green : gear < 0 ? UIKit.Red : UIKit.Gold;
        }

        void OnDisable() { DGInput.ClearTouch(); }

        public static TouchControls Build(Transform canvas, DGAssets a, bool withWheel, bool withGear, bool withCamera, bool withHorn)
        {
            UIKit.A = a;
            var root = UIKit.Fill(UIKit.Node(canvas, "TouchControls"));
            root.gameObject.AddComponent<Canvas>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            var tc = root.gameObject.AddComponent<TouchControls>();
            var only = new System.Collections.Generic.List<GameObject>();

            if (withWheel)
            {
                var holder = UIKit.Node(root, "SteeringWheel");
                UIKit.Set(holder, UIKit.BL, new Vector2(0.5f, 0.5f), new Vector2(250, 240), new Vector2(380, 380));
                var img = holder.gameObject.AddComponent<Image>();
                img.sprite = a.wheel; img.color = new Color(1f, 1f, 1f, 0.9f); img.preserveAspect = true; img.raycastTarget = true;
                tc.wheel = holder.gameObject.AddComponent<SteeringWheelUI>();
                only.Add(holder.gameObject);
            }

            var gasImg = UIKit.Img(root, "GasPedal", a.gasPedal, Color.white, false, true);
            UIKit.Set(gasImg.rectTransform, UIKit.BR, new Vector2(-60, 50), new Vector2(170, 290));
            tc.gas = gasImg.gameObject.AddComponent<PedalUI>();
            tc.gas.isGas = true;
            only.Add(gasImg.gameObject);

            var brakeImg = UIKit.Img(root, "BrakePedal", a.brakePedal, Color.white, false, true);
            UIKit.Set(brakeImg.rectTransform, UIKit.BR, new Vector2(-260, 50), new Vector2(230, 200));
            tc.brake = brakeImg.gameObject.AddComponent<PedalUI>();
            tc.brake.isGas = false;
            only.Add(brakeImg.gameObject);

            if (withGear)
            {
                tc.gearButton = UIKit.NoFocus(UIKit.Btn(root, "GearButton", null, UIKit.Card, UIKit.BR, new Vector2(-290, 280), new Vector2(150, 150)));
                tc.gearText = UIKit.Txt(tc.gearButton.transform, "Gear", "D", 84, UIKit.Green, TextAnchor.MiddleCenter);
                UIKit.Fill(tc.gearText.rectTransform);
                UIKit.Txt(tc.gearButton.transform, "Caption", "GEAR", 22, UIKit.Dim, TextAnchor.LowerCenter, UIKit.BC, new Vector2(0, 6), new Vector2(150, 30), false);
                only.Add(tc.gearButton.gameObject);
            }
            if (withCamera)
                tc.cameraButton = UIKit.NoFocus(UIKit.IconBtn(root, "CameraButton", a.cameraIcon, UIKit.Card, UIKit.TR, new Vector2(-292, -36), 104));
            if (withHorn)
            {
                tc.hornButton = UIKit.NoFocus(UIKit.IconBtn(root, "HornButton", a.horn, UIKit.Card, UIKit.BL, new Vector2(460, 70), 110));
                UIKit.Txt(tc.hornButton.transform, "Caption", "HORN", 20, UIKit.Dim, TextAnchor.LowerCenter, UIKit.BC, new Vector2(0, 2), new Vector2(110, 26), false);
                only.Add(tc.hornButton.gameObject);
            }
            tc.touchOnly = only.ToArray();
            return tc;
        }
    }

}
