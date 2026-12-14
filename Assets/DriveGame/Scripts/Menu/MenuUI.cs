using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>Builds the main-menu UI hierarchy (used by the scene builder at edit time).</summary>
    public static class MenuUI
    {
        static readonly Color ParkingColor = new Color(0.20f, 0.50f, 0.96f);
        static readonly Color CityColor = new Color(0.98f, 0.55f, 0.12f);
        static readonly Color HillColor = new Color(0.20f, 0.72f, 0.36f);

        public static MainMenu Build(Transform canvas, DGAssets a, GameObject host)
        {
            UIKit.A = a;
            var root = UIKit.Fill(UIKit.Node(canvas, "Menu"));
            var mm = host.AddComponent<MainMenu>();
            var backs = new List<Button>();

            mm.homePanel = Home(root, a, mm);
            mm.parkingPanel = Parking(root, a, mm, backs);
            mm.cityPanel = City(root, a, mm, backs);
            mm.hillPanel = Hill(root, a, mm, backs);
            mm.garagePanel = Garage(root, a, mm, backs);
            mm.settingsPanel = Settings(root, a, mm, backs);
            mm.backButtons = backs.ToArray();

            // always-visible top-right: coins + settings
            var coins = UIKit.Panel(root, "Coins", UIKit.Card, UIKit.TR, new Vector2(-150, -36), new Vector2(270, 92));
            var ci = UIKit.Img(coins.transform, "Icon", a.coin, Color.white);
            UIKit.Set(ci.rectTransform, UIKit.ML, new Vector2(14, 0), new Vector2(62, 62));
            mm.coinsText = UIKit.Txt(coins.transform, "Value", "0", 46, UIKit.Gold, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(88, 0), new Vector2(170, 70));
            mm.settingsButton = UIKit.IconBtn(root, "SettingsButton", a.settings, UIKit.Card, UIKit.TR, new Vector2(-34, -36), 96);

            mm.parkingPanel.SetActive(false); mm.cityPanel.SetActive(false); mm.hillPanel.SetActive(false);
            mm.garagePanel.SetActive(false); mm.settingsPanel.SetActive(false);
            return mm;
        }

        static RectTransform NewPanel(Transform root, string name)
        {
            return UIKit.Fill(UIKit.Node(root, name));
        }

        static void Header(Transform panel, string title, DGAssets a, List<Button> backs)
        {
            var b = UIKit.IconBtn(panel, "Back", a.back, UIKit.Card, UIKit.TL, new Vector2(34, -36), 96);
            backs.Add(b);
            UIKit.Txt(panel, "Title", title, 78, Color.white, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(156, -30), new Vector2(1000, 110));
        }

        // ------------------------------------------------------------------ home
        static GameObject Home(Transform root, DGAssets a, MainMenu mm)
        {
            var p = NewPanel(root, "Home");
            UIKit.Txt(p, "GameTitle", GameData.Title.ToUpper(), 130, UIKit.Gold, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(70, -26), new Vector2(1100, 160));
            UIKit.Txt(p, "Subtitle", GameData.Subtitle, 38, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(78, -176), new Vector2(1100, 54));
            mm.garageButton = UIKit.Btn(p, "GarageButton", "Garage", UIKit.Card, UIKit.TL, new Vector2(74, -258), new Vector2(330, 100), a.car, 44);
            mm.quitButton = UIKit.Btn(p, "QuitButton", "Quit", new Color(0.42f, 0.12f, 0.14f, 1f), UIKit.TL, new Vector2(424, -258), new Vector2(230, 100), null, 44);

            mm.parkingCard = ModeCard(p, "ParkingCard", "PARKING", "Park perfectly in 12 tricky levels", ParkingColor, null, "P", new Vector2(-590, 64), out mm.parkingInfo);
            mm.cityCard = ModeCard(p, "CityCard", "CITY TRAFFIC", "Missions through busy streets", CityColor, a.wheel, null, new Vector2(0, 64), out mm.cityInfo);
            mm.hillCard = ModeCard(p, "HillCard", "HILL CLIMB", "Endless hills, fuel and flips", HillColor, a.flag, null, new Vector2(590, 64), out mm.hillInfo);
            UIKit.Txt(p, "Keys", "Keyboard: W gas  •  S brake  •  A D steer  •  Q / E gears  •  Space handbrake  •  C camera  •  Esc pause", 26, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.BC, new Vector2(0, 14), new Vector2(1800, 40), false);
            return p.gameObject;
        }

        static Button ModeCard(Transform parent, string name, string title, string blurb, Color color, Sprite icon, string letter, Vector2 pos, out Text info)
        {
            var card = UIKit.Btn(parent, name, null, UIKit.Card, UIKit.BC, pos, new Vector2(550, 420));
            var t = card.transform;
            var header = UIKit.Img(t, "Header", UIKit.A.round, color, true);
            UIKit.Set(header.rectTransform, UIKit.TC, new Vector2(0, -14), new Vector2(522, 170));
            if (icon != null)
            {
                var ic = UIKit.Img(header.transform, "Icon", icon, Color.white);
                UIKit.Set(ic.rectTransform, UIKit.ML, new Vector2(22, 0), new Vector2(124, 124));
            }
            else
            {
                var sq = UIKit.Img(header.transform, "Sign", UIKit.A.round, Color.white, true);
                UIKit.Set(sq.rectTransform, UIKit.ML, new Vector2(28, 0), new Vector2(116, 116));
                var lt = UIKit.Txt(sq.transform, "Letter", letter, 92, color, TextAnchor.MiddleCenter, false);
                UIKit.Fill(lt.rectTransform);
            }
            UIKit.Txt(header.transform, "Title", title, 52, Color.white, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(168, 0), new Vector2(350, 120));
            UIKit.Txt(t, "Blurb", blurb, 30, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -200), new Vector2(500, 50), false);
            info = UIKit.Txt(t, "Info", "", 28, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -250), new Vector2(510, 44), false);
            var play = UIKit.Img(t, "Play", UIKit.A.round, color, true);
            UIKit.Set(play.rectTransform, UIKit.BC, new Vector2(0, 26), new Vector2(300, 92));
            var pi = UIKit.Img(play.transform, "Icon", UIKit.A.play, Color.white);
            UIKit.Set(pi.rectTransform, UIKit.ML, new Vector2(40, 0), new Vector2(56, 56));
            UIKit.Txt(play.transform, "Label", "PLAY", 48, Color.white, TextAnchor.MiddleCenter, UIKit.MC, new Vector2(28, 0), new Vector2(200, 80));
            return card;
        }

        // ------------------------------------------------------------------ parking
        static GameObject Parking(Transform root, DGAssets a, MainMenu mm, List<Button> backs)
        {
            var p = NewPanel(root, "ParkingPanel");
            Header(p, "PARKING", a, backs);
            mm.parkingStars = UIKit.Txt(p, "Stars", "", 44, UIKit.Gold, TextAnchor.MiddleRight, UIKit.TR, new Vector2(-460, -40), new Vector2(400, 80));
            var list = new List<LevelButton>();
            for (int i = 0; i < GameData.ParkingLevels; i++)
            {
                int col = i % 6, row = i / 6;
                var b = UIKit.Btn(p, "Level" + (i + 1), null, UIKit.Blue, UIKit.MC, new Vector2((col - 2.5f) * 292f, 120f - row * 290f), new Vector2(268, 262));
                var lb = b.gameObject.AddComponent<LevelButton>();
                lb.button = b;
                lb.background = b.GetComponent<Image>();
                lb.number = UIKit.Txt(b.transform, "Number", (i + 1).ToString(), 96, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -18), new Vector2(240, 110));
                lb.title = UIKit.Txt(b.transform, "Name", GameData.ParkingTitles[i], 28, Color.white, TextAnchor.MiddleCenter, UIKit.TC, new Vector2(0, -132), new Vector2(256, 40), false);
                lb.lockIcon = UIKit.Img(b.transform, "Lock", a.lockIcon, new Color(1, 1, 1, 0.7f));
                UIKit.Set(lb.lockIcon.rectTransform, UIKit.TC, new Vector2(0, -24), new Vector2(96, 96));
                lb.stars = new Image[3];
                for (int s = 0; s < 3; s++)
                {
                    var st = UIKit.Img(b.transform, "Star" + s, a.star, UIKit.Gold);
                    UIKit.Set(st.rectTransform, UIKit.BC, new Vector2((s - 1) * 56f, 22), new Vector2(50, 50));
                    lb.stars[s] = st;
                }
                list.Add(lb);
            }
            mm.levels = list.ToArray();
            UIKit.Txt(p, "Hint", "Earn at least one star to unlock the next level. Press C in game for the top-down camera.", 28, UIKit.Dim, TextAnchor.MiddleCenter, UIKit.BC, new Vector2(0, 60), new Vector2(1700, 44), false);
            return p.gameObject;
        }

        // ------------------------------------------------------------------ city
        static GameObject City(Transform root, DGAssets a, MainMenu mm, List<Button> backs)
        {
            var p = NewPanel(root, "CityPanel");
            Header(p, "CITY TRAFFIC", a, backs);
            var list = new List<MissionCard>();
            for (int i = 0; i < GameData.Missions.Length; i++)
            {
                var def = GameData.Missions[i];
                int col = i % 2, row = i / 2;
                var bg = UIKit.Panel(p, "Mission" + (i + 1), UIKit.Card, UIKit.MC, new Vector2(col == 0 ? -450f : 450f, 300f - row * 196f), new Vector2(870, 176), true);
                var mc = bg.gameObject.AddComponent<MissionCard>();
                mc.background = bg;
                var num = UIKit.Img(bg.transform, "Num", a.circle, CityColor);
                UIKit.Set(num.rectTransform, UIKit.ML, new Vector2(20, 0), new Vector2(92, 92));
                UIKit.Fill(UIKit.Txt(num.transform, "N", def.endless ? "∞" : (i + 1).ToString(), 48, Color.white, TextAnchor.MiddleCenter, false).rectTransform);
                mc.title = UIKit.Txt(bg.transform, "Title", def.title, 40, Color.white, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(134, -16), new Vector2(480, 54));
                mc.goal = UIKit.Txt(bg.transform, "Goal", def.goal, 26, UIKit.Dim, TextAnchor.UpperLeft, UIKit.TL, new Vector2(136, -72), new Vector2(470, 64), false);
                mc.info = UIKit.Txt(bg.transform, "Info", "", 24, UIKit.Gold, TextAnchor.MiddleLeft, UIKit.BL, new Vector2(136, 10), new Vector2(470, 36), false);
                mc.stars = new Image[3];
                for (int s = 0; s < 3; s++)
                {
                    var st = UIKit.Img(bg.transform, "Star" + s, a.star, UIKit.Gold);
                    UIKit.Set(st.rectTransform, UIKit.TR, new Vector2(-250 - (2 - s) * 46f, -22), new Vector2(42, 42));
                    mc.stars[s] = st;
                }
                mc.play = UIKit.Btn(bg.transform, "Play", "GO", UIKit.Green, UIKit.MR, new Vector2(-22, -6), new Vector2(200, 110), a.play, 44);
                mc.lockIcon = UIKit.Img(bg.transform, "Lock", a.lockIcon, new Color(1, 1, 1, 0.6f));
                UIKit.Set(mc.lockIcon.rectTransform, UIKit.MR, new Vector2(-70, 0), new Vector2(80, 80));
                list.Add(mc);
            }
            mm.missions = list.ToArray();
            return p.gameObject;
        }

        // ------------------------------------------------------------------ hill climb
        static ShopItem Item(Transform parent, string name, string title, Vector2 anchor, Vector2 pos, Vector2 size, DGAssets a)
        {
            var bg = UIKit.Btn(parent, name, null, UIKit.Card, anchor, pos, size);
            var it = bg.gameObject.AddComponent<ShopItem>();
            it.button = bg;
            it.background = bg.GetComponent<Image>();
            it.frame = UIKit.Img(bg.transform, "Selected", a.roundOutline, UIKit.Accent, true);
            UIKit.Fill(it.frame.rectTransform, -6);
            it.title = UIKit.Txt(bg.transform, "Title", title, 38, Color.white, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(26, -10), new Vector2(size.x - 90, 48));
            it.info = UIKit.Txt(bg.transform, "Info", "", 24, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(28, -58), new Vector2(size.x - 56, 34), false);
            it.lockIcon = UIKit.Img(bg.transform, "Lock", a.lockIcon, new Color(1, 1, 1, 0.55f));
            UIKit.Set(it.lockIcon.rectTransform, UIKit.TR, new Vector2(-16, -16), new Vector2(42, 42));
            it.coinIcon = UIKit.Img(bg.transform, "CoinIcon", a.coin, Color.white);
            UIKit.Set(it.coinIcon.rectTransform, UIKit.BR, new Vector2(-150, 10), new Vector2(34, 34));
            it.price = UIKit.Txt(bg.transform, "Price", "", 30, UIKit.Gold, TextAnchor.MiddleRight, UIKit.BR, new Vector2(-18, 6), new Vector2(126, 42));
            return it;
        }

        static GameObject Hill(Transform root, DGAssets a, MainMenu mm, List<Button> backs)
        {
            var p = NewPanel(root, "HillPanel");
            Header(p, "HILL CLIMB", a, backs);
            UIKit.Txt(p, "StageLabel", "STAGE", 34, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(60, -170), new Vector2(400, 50));
            UIKit.Txt(p, "VehicleLabel", "VEHICLE", 34, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(520, -170), new Vector2(400, 50));
            mm.upgradeTitle = UIKit.Txt(p, "UpgradeLabel", "UPGRADES", 34, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(980, -170), new Vector2(880, 50));

            var st = new List<ShopItem>();
            for (int i = 0; i < GameData.Stages.Length; i++)
                st.Add(Item(p, "Stage" + i, GameData.Stages[i].name, UIKit.TL, new Vector2(56, -228 - i * 166f), new Vector2(430, 152), a));
            mm.stages = st.ToArray();
            var cars = new List<ShopItem>();
            for (int i = 0; i < GameData.Vehicles.Length; i++)
                cars.Add(Item(p, "Vehicle" + i, GameData.Vehicles[i].name, UIKit.TL, new Vector2(516, -228 - i * 166f), new Vector2(430, 152), a));
            mm.hillCars = cars.ToArray();

            var ups = new List<UpgradeRow>();
            for (int t = 0; t < GameData.UpgradeNames.Length; t++)
            {
                var bg = UIKit.Panel(p, "Upgrade" + t, UIKit.Card, UIKit.TL, new Vector2(976, -228 - t * 136f), new Vector2(880, 120), true);
                var row = bg.gameObject.AddComponent<UpgradeRow>();
                row.title = UIKit.Txt(bg.transform, "Title", GameData.UpgradeNames[t], 36, Color.white, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(26, 0), new Vector2(260, 60));
                row.pips = new Image[GameData.MaxUpgrade];
                for (int k = 0; k < row.pips.Length; k++)
                {
                    var pip = UIKit.Img(bg.transform, "Pip" + k, a.round, UIKit.Green, true);
                    UIKit.Set(pip.rectTransform, UIKit.ML, new Vector2(290 + k * 58f, 0), new Vector2(46, 46));
                    row.pips[k] = pip;
                }
                row.buy = UIKit.Btn(bg.transform, "Buy", null, UIKit.Accent, UIKit.MR, new Vector2(-16, 0), new Vector2(250, 88));
                var bi = UIKit.Img(row.buy.transform, "Coin", a.coin, Color.white);
                UIKit.Set(bi.rectTransform, UIKit.ML, new Vector2(16, 0), new Vector2(52, 52));
                row.cost = UIKit.Txt(row.buy.transform, "Cost", "0", 38, UIKit.Gold, TextAnchor.MiddleCenter, UIKit.MC, new Vector2(28, 0), new Vector2(170, 70));
                ups.Add(row);
            }
            mm.upgrades = ups.ToArray();
            UIKit.Txt(p, "UpgradeHelp", "Engine = power & top speed   Suspension = softer landings   Tires = grip   Fuel Tank = drive longer", 24, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(980, -786), new Vector2(880, 40), false);
            mm.hillSummary = UIKit.Txt(p, "Summary", "", 36, Color.white, TextAnchor.MiddleRight, UIKit.BR, new Vector2(-520, 70), new Vector2(900, 60));
            mm.hillStart = UIKit.Btn(p, "DriveButton", "DRIVE!", UIKit.Green, UIKit.BR, new Vector2(-60, 40), new Vector2(430, 130), a.play, 60);
            return p.gameObject;
        }

        // ------------------------------------------------------------------ garage
        static GameObject Garage(Transform root, DGAssets a, MainMenu mm, List<Button> backs)
        {
            var p = NewPanel(root, "GaragePanel");
            Header(p, "GARAGE", a, backs);
            UIKit.Txt(p, "Note", "Paint for your car in Parking and City Traffic", 32, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(160, -130), new Vector2(1200, 50), false);
            var list = new List<ShopItem>();
            for (int i = 0; i < GameData.Paints.Length; i++)
            {
                int col = i % 4, row = i / 4;
                var it = Item(p, "Paint" + i, GameData.PaintNames[i], UIKit.BL, new Vector2(60 + col * 250f, 330 - row * 250f), new Vector2(230, 230), a);
                it.title.alignment = TextAnchor.MiddleCenter;
                UIKit.Set(it.title.rectTransform, UIKit.TC, new Vector2(0, -8), new Vector2(220, 46));
                it.title.fontSize = 32;
                var ring = UIKit.Img(it.transform, "SwatchRing", a.circle, new Color(1f, 1f, 1f, 0.85f));
                UIKit.Set(ring.rectTransform, UIKit.MC, new Vector2(0, 4), new Vector2(116, 116));
                it.swatch = UIKit.Img(it.transform, "Swatch", a.circle, Pal.Day(GameData.Paints[i]));
                UIKit.Set(it.swatch.rectTransform, UIKit.MC, new Vector2(0, 4), new Vector2(104, 104));
                it.info.alignment = TextAnchor.MiddleCenter;
                UIKit.Set(it.info.rectTransform, UIKit.BC, new Vector2(0, 10), new Vector2(220, 40));
                UIKit.Set(it.lockIcon.rectTransform, UIKit.TR, new Vector2(-10, -10), new Vector2(34, 34));
                it.lockIcon.gameObject.SetActive(false);
                UIKit.Set(it.coinIcon.rectTransform, UIKit.BC, new Vector2(-52, 14), new Vector2(36, 36));
                UIKit.Set(it.price.rectTransform, UIKit.BC, new Vector2(22, 10), new Vector2(110, 44));
                it.price.alignment = TextAnchor.MiddleCenter;
                list.Add(it);
            }
            mm.paints = list.ToArray();
            return p.gameObject;
        }

        // ------------------------------------------------------------------ settings
        static Button Row(Transform p, string label, int index, Vector2 btnSize, string btn)
        {
            var bg = UIKit.Panel(p, "Row_" + label, UIKit.Card, UIKit.TL, new Vector2(60, -160 - index * 108f), new Vector2(980, 98), true);
            UIKit.Txt(bg.transform, "Label", label, 38, Color.white, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(28, 0), new Vector2(500, 70));
            return UIKit.Btn(bg.transform, "Toggle", btn, UIKit.CardLight, UIKit.MR, new Vector2(-16, 0), btnSize, null, 36);
        }

        static GameObject Settings(Transform root, DGAssets a, MainMenu mm, List<Button> backs)
        {
            var p = NewPanel(root, "SettingsPanel");
            Header(p, "SETTINGS", a, backs);
            mm.soundToggle = Row(p, "Sound", 0, new Vector2(220, 82), "ON");
            mm.touchToggle = Row(p, "On-screen controls", 1, new Vector2(220, 82), "ON");
            mm.unitsToggle = Row(p, "Speed units", 2, new Vector2(220, 82), "KM/H");
            mm.fpsToggle = Row(p, "FPS counter", 3, new Vector2(220, 82), "OFF");
            var q = UIKit.Panel(p, "Row_Graphics", UIKit.Card, UIKit.TL, new Vector2(60, -160 - 4 * 108f), new Vector2(980, 98), true);
            UIKit.Txt(q.transform, "Label", "Graphics", 38, Color.white, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(28, 0), new Vector2(300, 70));
            string[] names = { "Low", "Balanced", "High" };
            mm.qualityButtons = new Button[3];
            for (int i = 0; i < 3; i++)
                mm.qualityButtons[i] = UIKit.Btn(q.transform, "Quality" + i, names[i], UIKit.CardLight, UIKit.MR, new Vector2(-16 - (2 - i) * 206f, 0), new Vector2(196, 82), null, 32);
            mm.moreButton = Row(p, "Gearbox, sound, keys and more", 5, new Vector2(300, 82), "MORE...");
            var r = UIKit.Panel(p, "Row_Reset", UIKit.Card, UIKit.TL, new Vector2(60, -160 - 6 * 108f), new Vector2(980, 98), true);
            UIKit.Txt(r.transform, "Label", "Progress", 38, Color.white, TextAnchor.MiddleLeft, UIKit.ML, new Vector2(28, 0), new Vector2(300, 70));
            mm.resetButton = UIKit.Btn(r.transform, "Reset", "Reset progress", UIKit.Red, UIKit.MR, new Vector2(-16, 0), new Vector2(420, 82), null, 34);

            var help = UIKit.Panel(p, "Controls", UIKit.Card, UIKit.TR, new Vector2(-60, -170), new Vector2(760, 740), false);
            UIKit.Txt(help.transform, "Title", "CONTROLS", 44, UIKit.Gold, TextAnchor.MiddleLeft, UIKit.TL, new Vector2(34, -24), new Vector2(600, 60));
            var t = UIKit.Txt(help.transform, "Text",
                "<b>Parking & City</b>\nW / Up  -  gas\nS / Down  -  brake\nQ / E  -  gear down / up (R, N, D)\nA D / Left Right  -  steer\nSpace  -  handbrake\nC  -  change camera     H  -  horn\n\n" +
                "<b>Hill Climb</b>\nW / Right  -  gas (tilts back in the air)\nS / Left  -  brake (tilts forward)\n\n" +
                "<b>Anywhere</b>\nEsc  -  pause / back     M  -  mute     R  -  reset car\nF11  -  fullscreen     F3  -  FPS\nGamepads and touch screens work too.",
                28, Color.white, TextAnchor.UpperLeft, UIKit.TL, new Vector2(36, -96), new Vector2(690, 620), false);
            t.lineSpacing = 1.05f;
            UIKit.Txt(p, "Version", GameData.Title + "  v2.0  -  made with Unity", 24, UIKit.Dim, TextAnchor.MiddleLeft, UIKit.BL, new Vector2(64, 30), new Vector2(800, 40), false);
            return p.gameObject;
        }
    }
}
