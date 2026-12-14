using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// City Traffic mode (Dr. Driving style): an endless boulevard with traffic in both directions.
    /// Missions ask you to cover a distance in time, make near misses, collect coins or drive cleanly.
    /// Collisions damage the car; 100 % damage ends the run.
    /// </summary>
    public sealed class CityGame : GameMode
    {
        public CarController car;
        public CarPlayerInput carInput;
        public CarVisuals carVisuals;
        public FollowCamera3D follow;
        public RoadStreamer road;
        public TrafficSystem traffic;
        public Transform[] coins;
        public Transform checkpointGate, finishGate;
        public Light sun;
        public float[] lanes = { -5.25f, -1.75f, 1.75f, 5.25f };

        [Header("Night look")]
        public Color nightSky = new Color(0.05f, 0.07f, 0.14f);
        public Color nightFog = new Color(0.07f, 0.09f, 0.17f);

        CityMission M;
        int missionIndex;
        enum State { Intro, Play, Won, Lost }
        State state;
        float stateTimer, timeLeft, damage, distance, nextCheckpoint, nextCoinZ, lastHitTime = -10f, speedSum, speedTime;
        int hits, nearMisses, coinsGot, coinsAtStart, checkpoints, countdown;
        readonly List<Transform> liveCoins = new List<Transform>();
        readonly Queue<Transform> freeCoins = new Queue<Transform>();
        System.Random rng;

        protected override string MenuPanel { get { return "city"; } }
        protected override string MenuLabel { get { return "Missions"; } }
        protected override bool RunInProgress { get { return state == State.Play; } }
        float stuckTime;
        protected override bool CanPause { get { return state == State.Play || state == State.Intro; } }

        protected override void Start()
        {
            base.Start();
            missionIndex = Mathf.Clamp(GameFlow.CityMission, 0, GameData.Missions.Length - 1);
            M = GameData.Missions[missionIndex];
            car.Hit += OnHit;
            if (touch != null) touch.car = car;
            if (hud != null) GearPanel.Create(hud.transform, () => car.Gear, carInput.Shift);
            traffic.NearMiss += OnNearMiss;
            if (touch != null)
            {
                if (touch.gearButton != null) touch.gearButton.gameObject.SetActive(false);
                if (touch.cameraButton != null) touch.cameraButton.onClick.AddListener(CycleCamera);
                if (touch.hornButton != null) touch.hornButton.onClick.AddListener(carInput.Honk);
            }
            PlayerPaint.Apply(carVisuals, Save.D.paint);
            follow.SetView(Save.D.cam3D == 2 ? 0 : Save.D.cam3D);
            if (M.night) ApplyNight();
            Begin();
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

        void ApplyNight()
        {
            var a = DGAssets.I;
            if (a != null && a.paletteNight != null)
            {
                var night = new Material(a.paletteNight) { name = "Night (runtime)" };
                night.EnableKeyword("_EMISSION");
                night.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (r.sharedMaterial == a.palette) r.sharedMaterial = night;
                if (a.carGloss != null)
                {
                    var gloss = new Material(a.carGloss) { name = "Night gloss (runtime)" };
                    gloss.SetTexture("_BaseMap", night.GetTexture("_BaseMap"));
                    gloss.SetTexture("_EmissionMap", night.GetTexture("_EmissionMap"));
                    gloss.SetColor("_EmissionColor", night.GetColor("_EmissionColor"));
                    gloss.EnableKeyword("_EMISSION");
                    foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (r.sharedMaterial == a.carGloss) r.sharedMaterial = gloss;
                }
            }
            if (sun != null) { sun.intensity = 0.45f; sun.color = new Color(0.6f, 0.7f, 1f); }
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.28f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.17f, 0.18f, 0.27f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.1f);
            RenderSettings.fogColor = nightFog;
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 190f;
            if (mainCamera != null) mainCamera.backgroundColor = nightSky;
            if (carVisuals != null && carVisuals.headlightBeams != null) carVisuals.headlightBeams.SetActive(true);
            traffic.SetHeadlights(true);
        }

        void Begin()
        {
            StopAllCoroutines();
            rng = new System.Random(System.Environment.TickCount);
            car.ResetTo(new Vector3(lanes[2], 0f, 0f), Quaternion.identity);
            car.controlsEnabled = false;
            road.Restart(-road.chunkLength);
            traffic.Begin(0f, M.traffic, rng.Next());
            foreach (var c in liveCoins) { c.gameObject.SetActive(false); freeCoins.Enqueue(c); }
            liveCoins.Clear();
            if (freeCoins.Count == 0) foreach (var c in coins) { c.gameObject.SetActive(false); freeCoins.Enqueue(c); }
            nextCoinZ = 60f;
            timeLeft = M.startTime;
            damage = 0f; distance = 0f; hits = 0; nearMisses = 0; coinsGot = 0; checkpoints = 0;
            speedSum = 0f; speedTime = 0f;
            coinsAtStart = Save.D.coins;
            nextCheckpoint = M.checkpointEvery > 0f ? M.checkpointEvery : -1f;
            if (checkpointGate != null)
            {
                checkpointGate.gameObject.SetActive(nextCheckpoint > 0f);
                checkpointGate.position = new Vector3(0f, 0f, nextCheckpoint);
            }
            if (finishGate != null)
            {
                finishGate.gameObject.SetActive(M.distance > 0f);
                finishGate.position = new Vector3(0f, 0f, M.distance);
            }
            follow.Snap();
            hud.HideResults();
            hud.SetTitle(M.title);
            hud.SetObjective(M.goal);
            hud.SetTimer(timeLeft, false);
            hud.SetBar(1f, UIKit.Green);
            shownDist = -1;
            UpdateDistance();
            state = State.Intro;
            stateTimer = 0f;
            countdown = 4;
            stuckTime = 0f;
            UIFocus.Clear();
            if (follow != null) StartCoroutine(Sweep());
        }

        protected override void Update()
        {
            base.Update();
            if (Paused) return;
            float dt = Time.deltaTime;
            hud.SetSpeed(car.SpeedKmh);
            hud.SetCoins(Save.D.coins);
            if (DGInput.CameraPressed) CycleCamera();
            stateTimer += dt;
            switch (state)
            {
                case State.Intro: Countdown(); break;
                case State.Play: Play(dt); break;
            }
            UpdateCoins();
        }

        void Countdown()
        {
            int n = 3 - Mathf.FloorToInt(stateTimer / 0.8f);
            if (n != countdown)
            {
                countdown = n;
                if (n > 0) { hud.Big(n.ToString(), Color.white, 0.75f); DGAudio.Play(DGAudio.Beep, 0.7f); }
                else
                {
                    hud.Big("GO!", UIKit.Green, 0.7f);
                    DGAudio.Play(DGAudio.Go, 0.8f);
                    state = State.Play;
                    stateTimer = 0f;
                    car.controlsEnabled = true;
                }
            }
        }

        void Play(float dt)
        {
            timeLeft -= dt;
            float z = car.transform.position.z;
            if (z > distance) distance = z;
            speedSum += Mathf.Abs(car.ForwardSpeed) * dt;
            speedTime += dt;
            hud.SetTimer(timeLeft, timeLeft < 10f);
            hud.SetBar(1f - damage / 100f, damage < 50f ? UIKit.Green : damage < 75f ? UIKit.Accent : UIKit.Red);
            UpdateDistance();
            CheckStuck(dt);

            if (nextCheckpoint > 0f && distance >= nextCheckpoint)
            {
                checkpoints++;
                timeLeft += M.checkpointBonus;
                nextCheckpoint += M.checkpointEvery;
                if (checkpointGate != null) checkpointGate.position = new Vector3(0f, 0f, nextCheckpoint);
                hud.Toast("CHECKPOINT  +" + Mathf.RoundToInt(M.checkpointBonus) + " s", UIKit.Green);
                DGAudio.Play(DGAudio.Checkpoint, 0.8f);
            }

            // goals
            if (M.distance > 0f && distance >= M.distance) { Win(); return; }
            if (M.nearMisses > 0 && nearMisses >= M.nearMisses) { Win(); return; }
            if (M.coins > 0 && coinsGot >= M.coins) { Win(); return; }
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                hud.SetTimer(0f, true);
                if (M.endless) Lose("Out of time!");
                else Lose("Time's up!");
            }
        }

        /// <summary>Puts a car that is jammed or facing the wrong way back into a lane (also on the R key).</summary>
        void CheckStuck(float dt)
        {
            float yawError = Mathf.Abs(Mathf.DeltaAngle(car.transform.eulerAngles.y, 0f));
            bool trying = DGInput.Gas > 0.1f || DGInput.Brake > 0.1f;
            bool stuck = car.SpeedKmh < 3f && (yawError > 55f || trying);
            stuckTime = stuck ? stuckTime + dt : 0f;
            if (stuckTime < 3f && !DGInput.ResetPressed) return;
            stuckTime = 0f;
            Vector3 p = car.transform.position;
            float lane = lanes[2];
            foreach (float l in lanes) if (l > 0f && Mathf.Abs(l - p.x) < Mathf.Abs(lane - p.x)) lane = l;
            car.ResetTo(new Vector3(lane, 0f, p.z), Quaternion.identity);
            lastHitTime = Time.time;
            hud.Toast("CAR RESET", Color.white);
        }

        int shownDist = -1, shownNear = -1, shownCoins = -1, shownHits = -1;

        void UpdateDistance()
        {
            int key = Mathf.FloorToInt(distance / 10f);
            if (key == shownDist && nearMisses == shownNear && coinsGot == shownCoins && hits == shownHits) return;
            shownDist = key; shownNear = nearMisses; shownCoins = coinsGot; shownHits = hits;
            float km = distance / 1000f;
            if (M.distance > 0f) hud.SetDistance(km.ToString("0.00") + " / " + (M.distance / 1000f).ToString("0.0") + " km");
            else if (M.endless) hud.SetDistance(km.ToString("0.00") + " km   best " + (Save.D.cityBestDistance / 1000f).ToString("0.00") + " km");
            else hud.SetDistance(km.ToString("0.00") + " km");
            if (M.nearMisses > 0) hud.SetObjective("Near misses  " + nearMisses + " / " + M.nearMisses);
            else if (M.coins > 0) hud.SetObjective("Coins  " + coinsGot + " / " + M.coins);
            else if (M.maxHits >= 0) hud.SetObjective(M.goal + "   (hits " + hits + "/" + (M.maxHits + 1) + ")");
        }

        // ------------------------------------------------------------------ coins
        void UpdateCoins()
        {
            if (coins == null || coins.Length == 0) return;
            Vector3 p = car.transform.position;
            // spawn rows of coins ahead
            float rate = Mathf.Max(0.2f, M.coinRate);
            int guard = 0;
            while (nextCoinZ < p.z + 260f && guard++ < 4)
            {
                if (!road.IsCrossingAt(nextCoinZ) && freeCoins.Count >= 5)
                {
                    float x = lanes[rng.Next(lanes.Length)];
                    for (int i = 0; i < 5; i++)
                    {
                        var c = freeCoins.Dequeue();
                        c.position = new Vector3(x, 1.0f, nextCoinZ + i * 4f);
                        c.gameObject.SetActive(true);
                        liveCoins.Add(c);
                    }
                }
                nextCoinZ += (70f + (float)rng.NextDouble() * 90f) / rate;
            }
            for (int i = liveCoins.Count - 1; i >= 0; i--)
            {
                var c = liveCoins[i];
                Vector3 cp = c.position;
                if (state == State.Play && Mathf.Abs(cp.z - p.z) < 2.4f && Mathf.Abs(cp.x - p.x) < 1.5f)
                {
                    coinsGot++;
                    Save.D.coins += 5;
                    DGFx.Glitter(car.transform.position + Vector3.up * 1.2f, UIKit.Gold);
                    DGAudio.Play(DGAudio.Coin, 0.55f, 1f + (coinsGot % 5) * 0.05f);
                    Recycle(i);
                }
                else if (cp.z < p.z - 20f) Recycle(i);
            }
        }

        void Recycle(int i)
        {
            var c = liveCoins[i];
            c.gameObject.SetActive(false);
            liveCoins.RemoveAt(i);
            freeCoins.Enqueue(c);
        }

        // ------------------------------------------------------------------ events
        void OnNearMiss(TrafficCar c, bool oncoming)
        {
            if (state != State.Play) return;
            nearMisses++;
            int bonus = oncoming ? 15 : 10;
            Save.D.coins += bonus;
            hud.Toast((oncoming ? "CLOSE CALL!  +" : "NEAR MISS  +") + bonus, oncoming ? UIKit.Accent : UIKit.Gold);
            DGAudio.Play(DGAudio.Whoosh, 0.7f);
        }

        void OnHit(Collision c, float impact)
        {
            if (state != State.Play || impact < 1.2f) return;
            var tc = c.collider.GetComponentInParent<TrafficCar>();
            if (tc != null)
            {
                if (!tc.wasHit || Time.time - lastHitTime > 1.2f)
                {
                    hits++;
                    lastHitTime = Time.time;
                }
                tc.wasHit = true;
                tc.stun = 2.5f;
                tc.hazardTime = 4f;
                float dmg = Mathf.Clamp(impact * 3.4f, 6f, 45f);
                damage += dmg;
                hud.Toast("CRASH!  -" + Mathf.RoundToInt(dmg) + "%", UIKit.Red);
                DGAudio.Play(DGAudio.Crash, Mathf.Clamp01(0.5f + impact * 0.06f));
                follow.Shake(Mathf.Clamp(impact * 0.04f, 0.1f, 0.5f));
            }
            else
            {
                if (impact < 2.5f) { DGAudio.Play(DGAudio.Bump, 0.5f); return; }
                float dmg = Mathf.Clamp(impact * 1.4f, 3f, 20f);
                damage += dmg;
                if (M.maxHits >= 0 && Time.time - lastHitTime > 1.2f) { hits++; lastHitTime = Time.time; UpdateDistance(); }
                hud.Toast("-" + Mathf.RoundToInt(dmg) + "%", UIKit.Red);
                DGAudio.Play(DGAudio.Bump, 0.8f);
                follow.Shake(0.15f);
            }
            if (damage >= 100f) { damage = 100f; hud.SetBar(0f, UIKit.Red); Lose("Your car is wrecked!"); return; }
            if (M.maxHits >= 0 && hits > M.maxHits) Lose("Too many collisions!");
        }

        // ------------------------------------------------------------------ end of run
        void Win()
        {
            state = State.Won;
            car.controlsEnabled = false;
            int stars = damage < 20f && timeLeft > M.startTime * 0.15f ? 3 : damage < 50f ? 2 : 1;
            var d = Save.D;
            if (stars > d.cityStars[missionIndex]) d.cityStars[missionIndex] = stars;
            int runCoins = d.coins - coinsAtStart;
            d.coins += M.reward;
            Save.Flush();
            hud.SetCoins(d.coins);
            DGAudio.Play(DGAudio.Win, 0.8f);
            hud.Big("MISSION COMPLETE", UIKit.Gold, 1.4f);
            StartCoroutine(Results("COMPLETE!", UIKit.Gold, M.title, stars, Stats(), M.reward + runCoins, missionIndex < GameData.Missions.Length - 1));
        }

        void Lose(string why)
        {
            if (state == State.Lost || state == State.Won) return;
            state = State.Lost;
            car.controlsEnabled = false;
            var d = Save.D;
            int runCoins = d.coins - coinsAtStart;
            int bonus = 0;
            if (M.endless)
            {
                bonus = Mathf.RoundToInt(distance / 10f);
                d.coins += bonus;
                bool best = distance > d.cityBestDistance;
                if (best) d.cityBestDistance = distance;
                Save.Flush();
                hud.SetCoins(d.coins);
                DGAudio.Play(best ? DGAudio.Win : DGAudio.Lose, 0.8f);
                hud.Big(best ? "NEW BEST!" : "RUN OVER", best ? UIKit.Gold : UIKit.Red, 1.4f, why);
                StartCoroutine(Results(best ? "NEW BEST!" : "RUN OVER", best ? UIKit.Gold : UIKit.Accent, why, -1, Stats(), runCoins + bonus, false));
                return;
            }
            Save.Flush();
            DGAudio.Play(DGAudio.Lose, 0.8f);
            hud.Big("FAILED", UIKit.Red, 1.4f, why);
            StartCoroutine(Results("FAILED", UIKit.Red, why, -1, Stats(), runCoins, false));
        }

        protected override void BankRun()
        {
            if (M == null || !M.endless || state != State.Play) return;
            state = State.Lost;
            var d = Save.D;
            d.coins += Mathf.RoundToInt(distance / 10f);
            if (distance > d.cityBestDistance) d.cityBestDistance = distance;
            Save.Flush();
        }

        string Stats()
        {
            float avg = speedTime > 0f ? speedSum / speedTime * 3.6f : 0f;
            if (Save.D.mph) avg *= 0.621371f;
            return "Distance  " + (distance / 1000f).ToString("0.00") + " km      Avg speed  " + Mathf.RoundToInt(avg) + (Save.D.mph ? " mph" : " km/h") +
                   "\nNear misses  " + nearMisses + "      Coins  " + coinsGot + "      Damage  " + Mathf.RoundToInt(damage) + "%" +
                   (M.endless ? "" : "\n<size=26>3 stars: damage under 20% with 15% of the time left</size>");
        }

        IEnumerator Results(string title, Color color, string sub, int stars, string stats, int reward, bool canNext)
        {
            yield return new WaitForSeconds(1.6f);
            hud.ClearBig();
            hud.ShowResults(title, color, sub, stars, stats, reward, canNext);
        }

        protected override void Restart() { Begin(); }

        protected override void Next()
        {
            if (missionIndex + 1 < GameData.Missions.Length)
            {
                GameFlow.CityMission = missionIndex + 1;
                GameFlow.Load(GameFlow.CityScene);
            }
            else GoMenu();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Save.Flush();
        }

        public override string DebugStatus()
        {
            return "city mission=" + missionIndex + " state=" + state + " time=" + timeLeft.ToString("F1") + " dist=" + distance.ToString("F0") +
                   " speed=" + car.SpeedKmh.ToString("F0") + " x=" + car.transform.position.x.ToString("F2") + " damage=" + damage.ToString("F0") +
                   " hits=" + hits + " near=" + nearMisses + " coins=" + coinsGot + " traffic=" + traffic.ActiveCount + " liveCoins=" + liveCoins.Count;
        }

        public override string DebugCommand(string cmd)
        {
            var p = cmd.Split(' ');
            switch (p[0])
            {
                case "time": timeLeft = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); return "time " + timeLeft;
                case "win": Win(); return "win";
                case "lose": Lose("debug"); return "lose";
                case "night": ApplyNight(); return "night";
                case "autopilot": autopilot = p.Length < 2 || p[1] != "0"; return "autopilot " + autopilot;
                default: return base.DebugCommand(cmd);
            }
        }

        // simple lane-keeping autopilot for automated tests
        bool autopilot;
        float apLane = 1.75f;

        void FixedUpdate()
        {
            if (!autopilot || state != State.Play) return;
            Vector3 p = car.transform.position;
            // pick a lane with nothing close ahead
            float bestLane = apLane, bestGap = Gap(apLane, p.z);
            foreach (float l in lanes)
            {
                float g = Gap(l, p.z);
                if (g > bestGap + 15f) { bestGap = g; bestLane = l; }
            }
            apLane = bestLane;
            float yawErr = Mathf.DeltaAngle(car.transform.eulerAngles.y, 0f);
            float steer = Mathf.Clamp((apLane - p.x) * 0.35f + yawErr * 0.06f, -1f, 1f);
            float gap = Gap(apLane, p.z);
            DGInput.Inject(gap > 25f ? 1f : 0f, gap < 14f ? 1f : 0f, steer, 0.2f);
        }

        float Gap(float lane, float z)
        {
            float best = 999f;
            foreach (var c in traffic.Active)
            {
                if (Mathf.Abs(c.x - lane) > 2f) continue;
                float d = c.z - z;
                if (d > -3f && d < best) best = d;
            }
            return best;
        }
    }
}
