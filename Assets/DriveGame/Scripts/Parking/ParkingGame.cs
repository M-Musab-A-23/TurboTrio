using System.Collections;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Parking mode (Dr. Parking style): drive into the highlighted bay and stop inside it before the timer runs out.
    /// Three hits on cars, walls or cones fail the level. Stars: 3 = no hits and time to spare, 2 = at most one hit.
    /// </summary>
    public sealed class ParkingGame : GameMode
    {
        public ParkingLevel[] levels;
        public CarController car;
        public CarPlayerInput carInput;
        public CarVisuals carVisuals;
        public FollowCamera3D follow;
        public int maxHits = 3;
        public float holdTime = 1.1f;

        enum State { Intro, Play, Won, Lost }
        State state;
        int level, hits;
        float timeLeft, stateTimer, hold, elapsed, lastHitTime = -10f;
        readonly Vector3[] corners = new Vector3[4];

        protected override string MenuPanel { get { return "parking"; } }
        protected override string MenuLabel { get { return "Levels"; } }
        protected override bool RunInProgress { get { return state == State.Play; } }
        readonly System.Collections.Generic.HashSet<Collider> struck = new System.Collections.Generic.HashSet<Collider>();
        UnityEngine.UI.Image bayArrow;
        protected override bool CanPause { get { return state == State.Play || state == State.Intro; } }
        ParkingLevel L { get { return levels[level]; } }
        public int Level { get { return level; } }

        protected override void Start()
        {
            base.Start();
            car.Hit += OnHit;
            if (touch != null) touch.car = car;
            if (hud != null) GearPanel.Create(hud.transform, () => car.Gear, carInput.Shift);
            if (touch != null)
            {
                if (touch.gearButton != null) touch.gearButton.gameObject.SetActive(false);
                if (touch.cameraButton != null) touch.cameraButton.onClick.AddListener(CycleCamera);
                if (touch.hornButton != null) touch.hornButton.onClick.AddListener(carInput.Honk);
            }
            PlayerPaint.Apply(carVisuals, Save.D.paint);
            follow.SetView(Save.D.cam3D);
            LoadLevel(Mathf.Clamp(GameFlow.ParkingLevel, 0, levels.Length - 1));
        }

        System.Collections.IEnumerator Sweep()
        {
            yield return null;   // after the car has been put in place
            follow.Snap();
            follow.PlayIntro();
        }

        void CycleCamera()
        {
            follow.Cycle();
            Save.D.cam3D = (int)follow.view;
            Save.Flush();
        }

        public void LoadLevel(int i)
        {
            StopAllCoroutines();
            level = Mathf.Clamp(i, 0, levels.Length - 1);
            GameFlow.ParkingLevel = level;
            for (int k = 0; k < levels.Length; k++) levels[k].gameObject.SetActive(k == level);
            L.ResetMovables();
            L.bay.ResetVisual();
            car.ResetTo(L.start.position, L.start.rotation);
            car.controlsEnabled = false;
            follow.topYaw = L.topYaw;
            follow.Snap();
            timeLeft = L.timeLimit;
            hits = 0; hold = 0f; elapsed = 0f; stateTimer = 0f;
            state = State.Intro;
            if (follow != null) StartCoroutine(Sweep());
            struck.Clear();
            lastHitTime = -10f;
            UIFocus.Clear();
            hud.HideResults();
            hud.SetTitle("Level " + (level + 1) + "  -  " + L.title);
            hud.SetObjective("Park inside the yellow bay");
            hud.SetTimer(timeLeft, false);
            hud.SetProgress(-1f);
            UpdateHits();
            hud.Big("LEVEL " + (level + 1), Color.white, 1.5f, L.hint + "\n<size=30>Q / E change gear  -  pick R to reverse</size>");
            lastCause = "";
            DGAudio.Play(DGAudio.Beep, 0.6f);
        }

        void UpdateHits()
        {
            string s = "Hits ";
            for (int k = 0; k < maxHits; k++) s += k < hits ? "●" : "○";
            hud.SetHits(s, hits == 0 ? Color.white : hits >= maxHits - 1 ? UIKit.Red : UIKit.Accent);
        }

        protected override void Update()
        {
            base.Update();
            if (Paused) return;
            float dt = Time.deltaTime;
            hud.SetSpeed(car.SpeedKmh);
            if (DGInput.CameraPressed) CycleCamera();
            stateTimer += dt;
            switch (state)
            {
                case State.Intro:
                    if (stateTimer > 1.3f)
                    {
                        state = State.Play;
                        stateTimer = 0f;
                        car.controlsEnabled = true;
                        hud.Big("GO!", UIKit.Green, 0.7f);
                        DGAudio.Play(DGAudio.Go, 0.7f);
                    }
                    break;
                case State.Play:
                    elapsed += dt;
                    timeLeft -= dt;
                    hud.SetTimer(timeLeft, timeLeft < 10f);
                    if (timeLeft <= 0f) { Lose("Time's up!"); break; }
                    car.GetCorners(corners, 0.04f);
                    bool inside = L.bay.Contains(corners);
                    L.bay.SetInside(inside);
                    // the marker is for finding the bay; close up it would hide the car
                    if (L.bay.arrow != null) L.bay.arrow.SetActive((car.transform.position - L.bay.transform.position).sqrMagnitude > 81f);
                    bool stopped = Mathf.Abs(car.ForwardSpeed) < 0.35f;
                    if (inside && stopped)
                    {
                        hold += dt;
                        hud.SetProgress(hold / holdTime);
                        if (hold >= holdTime) Win();
                    }
                    else
                    {
                        hold = Mathf.Max(0f, hold - dt * 2f);
                        hud.SetProgress(inside ? hold / holdTime : -1f);
                    }
                    break;
            }
        }

        string lastCause = "";

        void OnHit(Collision c, float impact)
        {
            if (state != State.Play || impact < 0.7f) return;
            // one mistake = one hit: a short grace period, and a knocked cone never counts twice
            if (Time.time - lastHitTime < 1.5f) return;
            if (c.rigidbody != null && !struck.Add(c.collider)) return;
            lastHitTime = Time.time;
            lastCause = c.rigidbody != null ? "cone" : c.collider.name.ToLowerInvariant().Contains("car") ? "car" : "wall";
            hits++;
            DGAudio.Play(impact > 3.5f ? DGAudio.Crash : DGAudio.Bump, Mathf.Clamp(0.4f + impact * 0.12f, 0.4f, 1f));
            UpdateHits();
            if (hits >= maxHits) Lose("Too many hits!");
            else hud.Toast("HIT!  " + hits + "/" + maxHits, UIKit.Red);
        }

        void Win()
        {
            state = State.Won;
            car.controlsEnabled = false;
            hud.SetProgress(-1f);
            L.bay.SetDone();
            int stars = hits == 0 ? (timeLeft >= L.timeLimit * 0.35f ? 3 : 2) : hits == 1 ? 2 : 1;
            var d = Save.D;
            int old = d.parkStars[level];
            bool better = stars > old;
            // full reward the first time, afterwards only for new stars
            int reward = old == 0 ? 40 + stars * 30 + level * 10 : Mathf.Max(0, stars - old) * 30;
            if (better) d.parkStars[level] = stars;
            if (d.parkBest[level] <= 0f || elapsed < d.parkBest[level]) d.parkBest[level] = elapsed;
            Save.AddCoins(reward);
            hud.SetCoins(d.coins);
            DGAudio.Play(DGAudio.Win, 0.8f);
            hud.Big("PARKED!", UIKit.Gold, 1.2f);
            string stats = "Time  " + elapsed.ToString("F1") + " s      Hits  " + hits + "\nBest  " + d.parkBest[level].ToString("F1") + " s" +
                           "\n<size=26>3 stars: no hits with 35% of the time left" + (reward == 0 ? "  -  coins are paid for new stars only" : "") + "</size>";
            StartCoroutine(Results("PARKED!", UIKit.Gold, "Level " + (level + 1) + " complete", stars, stats, reward, level < levels.Length - 1));
        }

        void Lose(string why)
        {
            state = State.Lost;
            car.controlsEnabled = false;
            hud.SetProgress(-1f);
            DGAudio.Play(DGAudio.Lose, 0.8f);
            hud.Big("FAILED", UIKit.Red, 1.2f, why);
            StartCoroutine(Results("FAILED", UIKit.Red, why, -1, Tip(why), 0, false));
        }

        string Tip(string why)
        {
            if (why.StartsWith("Time")) return "Tip: head straight for the yellow bay first,\nthen straighten up inside it.";
            if (lastCause == "cone") return "Tip: give the cones more room\nand take the turn slowly.";
            if (lastCause == "car") return "Tip: slow down next to parked cars\nand start the turn a little later.";
            return "Tip: brake early near walls.\nPress C for the top view in tight spots.";
        }

        /// <summary>Arrow at the screen edge pointing at the bay when it is out of view.</summary>
        void LateUpdate()
        {
            if (mainCamera == null || hud == null || levels == null || levels.Length == 0) return;
            Vector3 v = mainCamera.WorldToViewportPoint(L.bay.transform.position);
            bool off = state == State.Play && !Paused && (v.z < 0f || v.x < 0.03f || v.x > 0.97f || v.y < 0.03f || v.y > 0.97f);
            if (bayArrow == null)
            {
                if (!off) return;
                bayArrow = UIKit.Img(hud.transform, "BayArrow", DGAssets.I.arrow, UIKit.Gold);
                UIKit.Set(bayArrow.rectTransform, UIKit.MC, Vector2.zero, new Vector2(100, 100));
            }
            bayArrow.gameObject.SetActive(off);
            if (!off) return;
            Vector2 dir = new Vector2(v.x - 0.5f, v.y - 0.5f);
            if (v.z < 0f) dir = -dir;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.down;
            dir.Normalize();
            float k = 1f / Mathf.Max(Mathf.Abs(dir.x) / 0.42f, Mathf.Abs(dir.y) / 0.36f);
            bayArrow.rectTransform.anchorMin = bayArrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f) + dir * k;
            bayArrow.rectTransform.anchoredPosition = Vector2.zero;
            bayArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        }

        IEnumerator Results(string title, Color color, string sub, int stars, string stats, int reward, bool canNext)
        {
            yield return new WaitForSeconds(1.2f);
            hud.ClearBig();
            hud.ShowResults(title, color, sub, stars, stats, reward, canNext);
        }

        protected override void Restart() { LoadLevel(level); }

        protected override void Next()
        {
            if (level + 1 < levels.Length) LoadLevel(level + 1);
            else GoMenu();
        }

        /// <summary>Checks every level: nothing may overlap the car at the start or inside the target bay.</summary>
        string Validate()
        {
            var sb = new System.Text.StringBuilder();
            int keep = level;
            for (int i = 0; i < levels.Length; i++)
            {
                LoadLevel(i);
                Physics.SyncTransforms();
                var lv = levels[i];
                string a = Overlaps(lv.start.position + Vector3.up * 0.85f, new Vector3(car.footprint.x * 0.5f, 0.55f, car.footprint.y * 0.5f), lv.start.rotation);
                var b = lv.bay.transform;
                string c = Overlaps(b.position + Vector3.up * 0.85f, new Vector3(lv.bay.size.x * 0.5f - 0.05f, 0.55f, lv.bay.size.y * 0.5f - 0.05f), b.rotation);
                bool fits = lv.bay.size.x > car.footprint.x + 0.1f && lv.bay.size.y > car.footprint.y + 0.1f;
                sb.Append("L").Append(i + 1).Append(": start ").Append(a.Length == 0 ? "ok" : a).Append(" | bay ").Append(c.Length == 0 ? "ok" : c)
                  .Append(fits ? "" : " | BAY TOO SMALL").Append("; ");
            }
            LoadLevel(keep);
            return sb.ToString();
        }

        string Overlaps(Vector3 center, Vector3 half, Quaternion rot)
        {
            var hits = Physics.OverlapBox(center, half, rot, ~0, QueryTriggerInteraction.Ignore);
            var sb = new System.Text.StringBuilder();
            foreach (var h in hits)
            {
                if (h.attachedRigidbody == car.Body) continue;
                if (h.transform.parent == null && h.GetComponent<BoxCollider>() != null && h.bounds.size.x > 300f) continue; // ground
                sb.Append(h.name).Append(' ');
            }
            return sb.ToString();
        }

        public override string DebugStatus()
        {
            return "parking level=" + (level + 1) + " state=" + state + " time=" + timeLeft.ToString("F1") + " hits=" + hits +
                   " car=" + car.transform.position.ToString("F2") + " yaw=" + car.transform.eulerAngles.y.ToString("F0") +
                   " speed=" + car.ForwardSpeed.ToString("F2") + " gear=" + car.Gear + " inside=" + (levels.Length > 0 && L.bay.Contains(corners)) +
                   " hold=" + hold.ToString("F2") + " cam=" + follow.view;
        }

        public override string DebugCommand(string cmd)
        {
            var p = cmd.Split(' ');
            switch (p[0])
            {
                case "level": LoadLevel(int.Parse(p[1]) - 1); return "level " + (level + 1);
                case "bay":   // teleport into the bay, aligned
                    car.ResetTo(L.bay.transform.position, L.bay.transform.rotation);
                    car.controlsEnabled = true;
                    if (state == State.Intro) { state = State.Play; stateTimer = 0f; }
                    return "car moved into bay";
                case "start": car.ResetTo(L.start.position, L.start.rotation); return "car at start";
                case "validate": return Validate();
                case "cam": follow.SetView(int.Parse(p[1])); return "cam " + follow.view;
                case "time": timeLeft = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); return "time " + timeLeft;
                case "pos":
                    var pos = new Vector3(float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), 0f, float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
                    car.ResetTo(pos, Quaternion.Euler(0f, p.Length > 3 ? float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture) : 0f, 0f));
                    car.controlsEnabled = true;
                    return "car at " + pos;
                default: return base.DebugCommand(cmd);
            }
        }
    }
}
