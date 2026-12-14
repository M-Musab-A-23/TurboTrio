using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>
    /// Main menu: pick a mode, a parking level / city mission / hill stage, buy hill-climb upgrades, vehicles and
    /// paint, and change settings. The UI is built in the editor (see <see cref="MenuUI"/>); this wires and refreshes it.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject homePanel, parkingPanel, cityPanel, hillPanel, garagePanel, settingsPanel;
        [Header("Home")]
        public Text coinsText;
        public Button parkingCard, cityCard, hillCard, garageButton, settingsButton, quitButton;
        public Text parkingInfo, cityInfo, hillInfo;
        [Header("Lists")]
        public LevelButton[] levels;
        public MissionCard[] missions;
        public ShopItem[] stages, hillCars, paints;
        public UpgradeRow[] upgrades;
        public Button hillStart, moreButton;
        public Text hillSummary, parkingStars, upgradeTitle;
        public Button[] backButtons;
        [Header("Settings")]
        public Button soundToggle, touchToggle, unitsToggle, resetButton, fpsToggle;
        public Button[] qualityButtons;
        [Header("Showroom")]
        public Transform turntable;
        public CarVisuals showroomCar;

        GameObject current;
        float spin, intro;
        int capturing = -1;
        Vector3 camHome;
        Quaternion camRot;
        Camera cam;

        void Awake()
        {
            DGRuntime.Ensure();
            UIKit.EnsureEventSystem();
            Time.timeScale = 1f;
        }

        void Start()
        {
            parkingCard.onClick.AddListener(() => Show(parkingPanel));
            cityCard.onClick.AddListener(() => Show(cityPanel));
            hillCard.onClick.AddListener(() => Show(hillPanel));
            garageButton.onClick.AddListener(() => Show(garagePanel));
            settingsButton.onClick.AddListener(() => Show(settingsPanel));
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
#if UNITY_WEBGL
                quitButton.gameObject.SetActive(false);
#endif
            }
            foreach (var b in backButtons) b.onClick.AddListener(() => Show(homePanel));

            for (int i = 0; i < levels.Length; i++) { int k = i; levels[i].button.onClick.AddListener(() => PlayParking(k)); }
            for (int i = 0; i < missions.Length; i++) { int k = i; missions[i].play.onClick.AddListener(() => PlayCity(k)); }
            for (int i = 0; i < stages.Length; i++) { int k = i; stages[i].button.onClick.AddListener(() => PickStage(k)); }
            for (int i = 0; i < hillCars.Length; i++) { int k = i; hillCars[i].button.onClick.AddListener(() => PickVehicle(k)); }
            for (int i = 0; i < paints.Length; i++) { int k = i; paints[i].button.onClick.AddListener(() => PickPaint(k)); }
            for (int i = 0; i < upgrades.Length; i++) { int k = i; upgrades[i].buy.onClick.AddListener(() => BuyUpgrade(k)); }
            hillStart.onClick.AddListener(() => GameFlow.Load(GameFlow.HillScene));

            soundToggle.onClick.AddListener(() => { Save.D.sound = !Save.D.sound; Save.Flush(); DGAudio.ApplyMute(); RefreshSettings(); });
            touchToggle.onClick.AddListener(() => { Save.D.touch = !Save.D.touch; Save.Flush(); RefreshSettings(); });
            unitsToggle.onClick.AddListener(() => { Save.D.mph = !Save.D.mph; Save.Flush(); RefreshSettings(); });
            if (fpsToggle != null) fpsToggle.onClick.AddListener(() => { Save.D.showFps = !Save.D.showFps; Save.Flush(); RefreshSettings(); });
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                int k = i;
                qualityButtons[i].onClick.AddListener(() => { Save.D.quality = k; Save.Flush(); DGRuntime.I.ApplyQuality(); DGRuntime.SetupCamera(Camera.main); RefreshSettings(); });
            }
            resetButton.onClick.AddListener(ResetProgress);

            Save.Changed += RefreshCoins;
            PlayerPaint.Apply(showroomCar, Save.D.paint);
            DGRuntime.SetupCamera(Camera.main);

            GameObject first = homePanel;
            switch (GameFlow.MenuPanel)
            {
                case "parking": first = parkingPanel; break;
                case "city": first = cityPanel; break;
                case "hill": first = hillPanel; break;
            }
            GameFlow.MenuPanel = "";
            Show(first, false);
            DGRuntime.ApplyUIScale();
            if (moreButton != null) moreButton.onClick.AddListener(OpenMore);
            cam = Camera.main;
            if (cam != null) { camHome = cam.transform.position; camRot = cam.transform.rotation; intro = 1f; }
        }

        void OnDestroy() { Save.Changed -= RefreshCoins; }

        void Update()
        {
            if (turntable != null)
            {
                spin += Time.deltaTime * 14f;
                turntable.localRotation = Quaternion.Euler(0f, spin, 0f);
            }
            if (intro > 0f && cam != null)
            {
                intro = Mathf.MoveTowards(intro, 0f, Mathf.Min(0.05f, Time.deltaTime) / 2.2f);
                float k = intro * intro * (3f - 2f * intro);
                cam.transform.position = camHome + new Vector3(-3.5f * k, 2.4f * k, -3.5f * k);
                cam.transform.rotation = Quaternion.Slerp(camRot, Quaternion.LookRotation(new Vector3(-1.6f, -0.5f, 0f) - cam.transform.position), k);
            }
            if (capturing >= 0) { Capture(); return; }
            if (DGInput.PausePressed && !UIDialog.IsOpen && current != homePanel) Show(homePanel);
        }

        // ------------------------------------------------------------------ navigation
        void Show(GameObject panel) { Show(panel, true); }

        void Show(GameObject panel, bool sound)
        {
            foreach (var p in new[] { homePanel, parkingPanel, cityPanel, hillPanel, garagePanel, settingsPanel })
                if (p != null) p.SetActive(p == panel);
            current = panel;
            if (settingsButton != null) settingsButton.gameObject.SetActive(panel != settingsPanel);
            UIAppear.Add(panel);
            RefreshAll();
            UIFocus.Select(DefaultButton(panel));
            if (sound && panel != homePanel) DGAudio.PlayUI(DGAudio.Click, 0.4f, 1.2f);
        }

        Button DefaultButton(GameObject panel)
        {
            if (panel == homePanel) return parkingCard;
            if (panel == parkingPanel) return levels[Mathf.Clamp(GameFlow.ParkingLevel, 0, levels.Length - 1)].button;
            if (panel == cityPanel) return missions[0].play;
            if (panel == hillPanel) return hillStart;
            if (panel == garagePanel) return paints[Save.D.paint].button;
            return soundToggle;
        }

        void Quit()
        {
            UIDialog.Confirm("Quit the game?", "Your progress is saved.", "Quit", UIKit.Red, DoQuit);
        }

        void DoQuit()
        {
            Save.Flush();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void PlayParking(int level)
        {
            if (!Save.ParkingUnlocked(level)) { DGAudio.PlayUI(DGAudio.Error, 0.6f); return; }
            GameFlow.ParkingLevel = level;
            GameFlow.Load(GameFlow.ParkingScene);
        }

        void PlayCity(int mission)
        {
            if (!Save.MissionUnlocked(mission)) { DGAudio.PlayUI(DGAudio.Error, 0.6f); return; }
            GameFlow.CityMission = mission;
            GameFlow.Load(GameFlow.CityScene);
        }

        // ------------------------------------------------------------------ shop actions
        /// <summary>Every purchase is confirmed first; a shortfall is explained.</summary>
        void Buy(string item, int price, System.Action bought)
        {
            if (Save.D.coins < price)
            {
                DGAudio.PlayUI(DGAudio.Error, 0.6f);
                UIDialog.Confirm("Not enough coins", item + " costs " + price.ToString("N0") + ". You need " + (price - Save.D.coins).ToString("N0") + " more.\nEarn coins by playing any mode.",
                    "OK", UIKit.Blue, null);
                return;
            }
            UIDialog.Confirm("Buy " + item + "?", "Price: " + price.ToString("N0") + " coins   (you have " + Save.D.coins.ToString("N0") + ")", "Buy", UIKit.Green, () =>
            {
                if (!Save.Spend(price)) return;
                DGAudio.PlayUI(DGAudio.Buy, 0.7f);
                bought();
                Save.Flush();
                RefreshAll();
                Confetti.Burst();
            });
        }

        void PickStage(int i)
        {
            var d = Save.D;
            if (!d.hillStages[i])
            {
                Buy(GameData.Stages[i].name, GameData.Stages[i].price, () => { Save.D.hillStages[i] = true; Save.D.hillStage = i; });
                return;
            }
            d.hillStage = i;
            Save.Flush();
            RefreshHill();
        }

        void PickVehicle(int i)
        {
            var d = Save.D;
            if (!d.hillCars[i])
            {
                Buy(GameData.Vehicles[i].name, GameData.Vehicles[i].price, () => { Save.D.hillCars[i] = true; Save.D.hillCar = i; });
                return;
            }
            d.hillCar = i;
            Save.Flush();
            RefreshHill();
        }

        void BuyUpgrade(int type)
        {
            int v = Save.D.hillCar;
            int lvl = Save.D.hillUpgrades[v * 4 + type];
            int cost = GameData.UpgradeCost(lvl);
            if (cost < 0) return;
            Buy(GameData.UpgradeNames[type] + " upgrade", cost, () => Save.D.hillUpgrades[v * 4 + type] = lvl + 1);
        }

        void PickPaint(int i)
        {
            var d = Save.D;
            if (!d.paints[i])
            {
                Buy(GameData.PaintNames[i] + " paint", GameData.PaintPrices[i], () => { Save.D.paints[i] = true; Save.D.paint = i; PlayerPaint.Apply(showroomCar, i); });
                return;
            }
            d.paint = i;
            Save.Flush();
            PlayerPaint.Apply(showroomCar, i);
            RefreshGarage();
        }

        void ResetProgress()
        {
            UIDialog.Confirm("Reset all progress?", "Coins, unlocks, stars and records will be deleted. This cannot be undone.", "Delete", UIKit.Red, () =>
            {
                Save.ResetAll();
                PlayerPaint.Apply(showroomCar, 0);
                RefreshAll();
                DGAudio.PlayUI(DGAudio.Lose, 0.5f);
            });
        }

        // ------------------------------------------------------------------ extra settings
        void OpenMore()
        {
            UIDialog.Menu("MORE SETTINGS", null, new System.Collections.Generic.List<UIDialog.Option>
            {
                new UIDialog.Option(() => "Gearbox:  " + (Save.D.manualGears ? "MANUAL (R N 1-5)" : "AUTOMATIC (R N D)"), () => { Save.D.manualGears = !Save.D.manualGears; Save.Flush(); }),
                new UIDialog.Option(() => "Music:  " + (Save.D.noMusic ? "OFF" : "ON"), () => { Save.D.noMusic = !Save.D.noMusic; Save.Flush(); }),
                new UIDialog.Option(() => "Volume:  " + Mathf.RoundToInt(Save.D.volume * 100f) + "%", () => { Save.D.volume = Save.D.volume <= 0.26f ? 1f : Save.D.volume - 0.25f; Save.Flush(); DGAudio.ApplyMute(); }),
                new UIDialog.Option(() => "Screen shake:  " + (Save.D.noShake ? "OFF" : "ON"), () => { Save.D.noShake = !Save.D.noShake; Save.Flush(); }),
                new UIDialog.Option(() => "Text size:  " + (Save.D.largeUI ? "LARGE" : "NORMAL"), () => { Save.D.largeUI = !Save.D.largeUI; Save.Flush(); DGRuntime.ApplyUIScale(); }),
                new UIDialog.Option(() => "Key bindings...", OpenKeys),
            });
        }

        void OpenKeys()
        {
            var list = new System.Collections.Generic.List<UIDialog.Option>();
            for (int i = 0; i < DGInput.ActionNames.Length; i++)
            {
                int k = i;
                list.Add(new UIDialog.Option(() => DGInput.ActionNames[k] + ":   " + DGInput.KeyName(k), () => StartCoroutine(BeginCapture(k))));
            }
            UIDialog.Menu("KEY BINDINGS", "Click an action, then press its new key. Arrows always drive.", list);
        }

        System.Collections.IEnumerator BeginCapture(int action)
        {
            yield return null;   // the click or Enter that opened this must not be taken as the new key
            capturing = action;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.sendNavigationEvents = false;   // the new key must not also move the focus
            UIDialog.Capturing = true;
            UIDialog.SetLabel(action, DGInput.ActionNames[action] + ":   press a key  (Esc cancels)");
        }

        void Capture()
        {
            if (!DGInput.TryRebind(capturing)) return;
            int n = DGInput.ActionNames.Length;
            for (int i = 0; i < n; i++) UIDialog.SetLabel(i, DGInput.ActionNames[i] + ":   " + DGInput.KeyName(i));
            capturing = -1;
            StartCoroutine(EndCapture());
        }

        System.Collections.IEnumerator EndCapture()
        {
            yield return null;
            UIDialog.Capturing = false;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.sendNavigationEvents = true;
            RefreshSettings();
        }

        // ------------------------------------------------------------------ refresh
        void RefreshCoins() { if (coinsText != null) coinsText.text = Save.D.coins.ToString("N0"); }

        void RefreshAll()
        {
            RefreshCoins();
            RefreshHome();
            RefreshParking();
            RefreshCity();
            RefreshHill();
            RefreshGarage();
            RefreshSettings();
        }

        void RefreshHome()
        {
            var d = Save.D;
            parkingInfo.text = "12 levels   ★ " + Save.TotalParkingStars() + " / " + (GameData.ParkingLevels * 3);
            int done = 0;
            int total = 0;
            for (int i = 0; i < GameData.Missions.Length; i++)
            {
                if (GameData.Missions[i].endless) continue;
                total++;
                if (d.cityStars[i] > 0) done++;
            }
            cityInfo.text = done + " / " + total + " missions   best " + (d.cityBestDistance / 1000f).ToString("0.0") + " km";
            float best = 0f;
            foreach (var b in d.hillBest) best = Mathf.Max(best, b);
            hillInfo.text = "4 stages  3 vehicles   best " + Mathf.RoundToInt(best) + " m";
        }

        static void Stars(Image[] stars, int n)
        {
            for (int i = 0; i < stars.Length; i++) stars[i].color = i < n ? UIKit.Gold : new Color(1f, 1f, 1f, 0.16f);
        }

        void RefreshParking()
        {
            if (parkingStars != null) parkingStars.text = "★ " + Save.TotalParkingStars() + " / " + (GameData.ParkingLevels * 3);
            for (int i = 0; i < levels.Length; i++)
            {
                var l = levels[i];
                bool open = Save.ParkingUnlocked(i);
                l.lockIcon.gameObject.SetActive(!open);
                l.number.gameObject.SetActive(open);
                l.background.color = open ? (Save.D.parkStars[i] > 0 ? new Color(0.13f, 0.36f, 0.26f, 0.96f) : UIKit.Blue) : UIKit.Locked;
                Stars(l.stars, Save.D.parkStars[i]);
                l.title.color = open ? Color.white : UIKit.Dim;
            }
        }

        void RefreshCity()
        {
            for (int i = 0; i < missions.Length; i++)
            {
                var m = missions[i];
                var def = GameData.Missions[i];
                bool open = Save.MissionUnlocked(i);
                m.lockIcon.gameObject.SetActive(!open);
                m.play.gameObject.SetActive(open);
                m.background.color = open ? UIKit.Card : UIKit.Locked;
                Stars(m.stars, Save.D.cityStars[i]);
                foreach (var s in m.stars) s.gameObject.SetActive(!def.endless);
                if (def.endless) m.info.text = "Best  " + (Save.D.cityBestDistance / 1000f).ToString("0.00") + " km";
                else m.info.text = open ? "Reward  " + def.reward : "Finish the previous mission";
            }
        }

        void RefreshHill()
        {
            var d = Save.D;
            for (int i = 0; i < stages.Length; i++)
            {
                var s = stages[i];
                var st = GameData.Stages[i];
                bool owned = d.hillStages[i];
                s.frame.gameObject.SetActive(d.hillStage == i);
                s.info.text = owned ? "Best  " + Mathf.RoundToInt(d.hillBest[i]) + " m" : st.blurb;
                s.price.gameObject.SetActive(!owned);
                s.coinIcon.gameObject.SetActive(!owned);
                s.price.text = st.price.ToString("N0");
                s.lockIcon.gameObject.SetActive(!owned);
                s.price.color = d.coins >= st.price ? UIKit.Gold : UIKit.Red;
            }
            for (int i = 0; i < hillCars.Length; i++)
            {
                var c = hillCars[i];
                var v = GameData.Vehicles[i];
                bool owned = d.hillCars[i];
                c.frame.gameObject.SetActive(d.hillCar == i);
                c.info.text = v.blurb;
                c.price.gameObject.SetActive(!owned);
                c.coinIcon.gameObject.SetActive(!owned);
                c.price.text = v.price.ToString("N0");
                c.lockIcon.gameObject.SetActive(!owned);
                c.price.color = d.coins >= v.price ? UIKit.Gold : UIKit.Red;
            }
            int car = d.hillCar;
            if (upgradeTitle != null) upgradeTitle.text = "UPGRADES  -  " + GameData.Vehicles[car].name.ToUpper();
            for (int t = 0; t < upgrades.Length; t++)
            {
                var u = upgrades[t];
                int lvl = d.hillUpgrades[car * 4 + t];
                for (int p = 0; p < u.pips.Length; p++) u.pips[p].color = p < lvl ? UIKit.Green : new Color(1f, 1f, 1f, 0.15f);
                int cost = GameData.UpgradeCost(lvl);
                u.buy.interactable = cost >= 0;
                u.cost.text = cost >= 0 ? cost.ToString("N0") : "MAX";
                u.cost.color = cost < 0 ? Color.white : d.coins >= cost ? UIKit.Gold : UIKit.Red;
            }
            if (hillSummary != null)
                hillSummary.text = GameData.Stages[d.hillStage].name + "  •  " + GameData.Vehicles[car].name;
        }

        void RefreshGarage()
        {
            var d = Save.D;
            for (int i = 0; i < paints.Length; i++)
            {
                var p = paints[i];
                bool owned = d.paints[i];
                p.frame.gameObject.SetActive(d.paint == i);
                p.price.gameObject.SetActive(!owned);
                p.coinIcon.gameObject.SetActive(!owned);
                p.price.text = GameData.PaintPrices[i].ToString("N0");
                p.price.color = d.coins >= GameData.PaintPrices[i] ? UIKit.Gold : UIKit.Red;
                p.info.text = owned ? (d.paint == i ? "Selected" : "Owned") : "";
            }
        }

        void RefreshControls()
        {
            var help = settingsPanel != null ? settingsPanel.transform.Find("Controls/Text") : null;
            if (help == null) return;
            System.Func<int, string> k = DGInput.KeyName;
            help.GetComponent<Text>().text =
                "<b>Parking & City</b>\n" + k(0) + " / Up  -  gas\n" + k(1) + " / Down  -  brake\n" + k(9) + " / " + k(8) + "  -  gear down / up (R, N, D)\n" +
                k(2) + " " + k(3) + " / Left Right  -  steer\n" + k(4) + "  -  handbrake\n" + k(5) + "  -  change camera     " + k(6) + "  -  horn\n\n" +
                "<b>Hill Climb</b>\n" + k(0) + " / Right  -  gas (tilts back in the air)\n" + k(1) + " / Left  -  brake (tilts forward)\n\n" +
                "<b>Anywhere</b>\nEsc  -  pause / back     M  -  mute     " + k(7) + "  -  reset car\nF11  -  fullscreen     F3  -  FPS\nGamepads and touch screens work too.";
        }

        void RefreshSettings()
        {
            var d = Save.D;
            UIKit.SetLabel(soundToggle, d.sound ? "ON" : "OFF");
            soundToggle.GetComponent<Image>().color = d.sound ? UIKit.Green : UIKit.CardLight;
            UIKit.SetLabel(touchToggle, d.touch ? "ON" : "OFF");
            touchToggle.GetComponent<Image>().color = d.touch ? UIKit.Green : UIKit.CardLight;
            UIKit.SetLabel(unitsToggle, d.mph ? "MPH" : "KM/H");
            if (fpsToggle != null)
            {
                UIKit.SetLabel(fpsToggle, d.showFps ? "ON" : "OFF");
                fpsToggle.GetComponent<Image>().color = d.showFps ? UIKit.Green : UIKit.CardLight;
            }
            for (int i = 0; i < qualityButtons.Length; i++)
                qualityButtons[i].GetComponent<Image>().color = d.quality == i ? UIKit.Accent : UIKit.CardLight;
            UIKit.SetLabel(resetButton, "Reset progress");
            RefreshControls();
        }
    }
}
