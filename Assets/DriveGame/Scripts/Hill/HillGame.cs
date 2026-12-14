using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Hill Climb mode: drive as far as you can over endless hills. Watch the fuel (pick up cans), collect coins,
    /// do flips and air time for bonuses. The run ends when the driver's head hits the ground or the fuel runs out.
    /// </summary>
    public sealed class HillGame : GameMode
    {
        public HillTerrain terrain;
        public HillCamera cam;
        public HillVehicle[] vehicles;
        public Transform[] coins;
        public Transform[] fuelCans;
        public Light sun;
        public GameObject clouds, stars;

        HillVehicle car;
        HillStage S;
        HillVehicleDef V;
        int stageIndex, vehicleIndex;
        enum State { Intro, Play, Over }
        State state;
        float stateTimer, fuel, fuelMax, distance, startX, stillTimer, airTime, airRot, lastAngle, nextMilestone, nextFuelX, lowFuelBeep;
        int coinsGot, coinsAtStart, flips, bonusCoins;
        float dust;
        bool wasGrounded = true;
        AudioSource engine;
        float rpm;
        int shownMeters = -1;

        struct Pickup { public Transform t; public int value; public bool fuel; }
        readonly List<Pickup> live = new List<Pickup>();
        readonly Queue<Transform> freeCoins = new Queue<Transform>();
        readonly Queue<Transform> freeCans = new Queue<Transform>();
        System.Random rng;

        protected override string MenuPanel { get { return "hill"; } }
        protected override string MenuLabel { get { return "Stages"; } }
        protected override bool RunInProgress { get { return state == State.Play; } }
        protected override bool CanPause { get { return state != State.Over; } }

        protected override void Start()
        {
            base.Start();
            var d = Save.D;
            stageIndex = Mathf.Clamp(d.hillStage, 0, GameData.Stages.Length - 1);
            vehicleIndex = Mathf.Clamp(d.hillCar, 0, vehicles.Length - 1);
            S = GameData.Stages[stageIndex];
            V = GameData.Vehicles[vehicleIndex];
            for (int i = 0; i < vehicles.Length; i++) vehicles[i].gameObject.SetActive(i == vehicleIndex);
            car = vehicles[vehicleIndex];
            car.Configure(V, Save.Upgrade(vehicleIndex, 0), Save.Upgrade(vehicleIndex, 1), Save.Upgrade(vehicleIndex, 2), S);
            if (hud != null)
            {
                GearPanel.Create(hud.transform, () => car.Gear, Shift).showStep = false;
                var keys = hud.pausePanel != null ? hud.pausePanel.transform.Find("Card/Keys") : null;
                if (keys != null) keys.GetComponent<UnityEngine.UI.Text>().text = "Esc = resume    M = mute    Q / E = gears";
            }
            cam.target = car.chassis;
            terrain.target = car.chassis.transform;
            terrain.ChunkBuilt += SpawnPickups;
            ApplyStageLook();
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = DGAudio.Engine; engine.loop = true; engine.playOnAwake = false; engine.spatialBlend = 0f; engine.volume = 0f;
            engine.Play();
            Begin();
        }

        void ApplyStageLook()
        {
            if (mainCamera != null) mainCamera.backgroundColor = S.sky;
            RenderSettings.fogColor = S.fog;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 150f;
            if (S.stars)
            {
                RenderSettings.ambientSkyColor = new Color(0.45f, 0.48f, 0.62f);
                RenderSettings.ambientEquatorColor = new Color(0.32f, 0.33f, 0.4f);
                if (sun != null) { sun.intensity = 1.0f; sun.color = new Color(0.92f, 0.94f, 1f); }
            }
            if (clouds != null) clouds.SetActive(!S.stars);
            if (stars != null) stars.SetActive(S.stars);
        }

        void Begin()
        {
            StopAllCoroutines();
            rng = new System.Random(System.Environment.TickCount);
            foreach (var p in live) { p.t.gameObject.SetActive(false); (p.fuel ? freeCans : freeCoins).Enqueue(p.t); }
            live.Clear();
            if (freeCoins.Count == 0) foreach (var c in coins) { c.gameObject.SetActive(false); freeCoins.Enqueue(c); }
            if (freeCans.Count == 0) foreach (var c in fuelCans) { c.gameObject.SetActive(false); freeCans.Enqueue(c); }
            nextFuelX = 150f;
            terrain.Begin(S, (float)(rng.NextDouble() * 1000.0));
            car.ResetTo(new Vector2(4f, terrain.Height(4f) + V.wheelRadius + 0.9f));
            car.controlsEnabled = false;
            startX = car.Position.x;
            fuelMax = 100f * (1f + 0.25f * Save.Upgrade(vehicleIndex, 3));
            fuel = fuelMax;
            distance = 0f; stillTimer = 0f; airTime = 0f; airRot = 0f; flips = 0; coinsGot = 0; bonusCoins = 0;
            nextMilestone = 250f;
            coinsAtStart = Save.D.coins;
            lastAngle = car.chassis.rotation;
            wasGrounded = true;
            cam.Snap();
            hud.HideResults();
            hud.SetTitle(S.name + "  -  " + V.name);
            hud.SetObjective("Best  " + Mathf.RoundToInt(Save.D.hillBest[stageIndex]) + " m");
            hud.SetBar(1f, UIKit.Green);
            hud.SetDistance("0 m");
            shownMeters = 0;
            UIFocus.Clear();
            hud.Big("READY", Color.white, 0.9f, "W = gas     S = brake     Q / E = gear (R N D)");
            state = State.Intro;
            stateTimer = 0f;
        }

        protected override void Update()
        {
            base.Update();
            if (Paused) return;
            float dt = Time.deltaTime;
            stateTimer += dt;
            hud.SetCoins(Save.D.coins);
            hud.SetSpeed(Mathf.Abs(car.Speed) * 3.6f);

            float steer = DGInput.Steer;
            float gas = Mathf.Max(DGInput.Gas, steer > 0f ? steer : 0f);
            float brake = Mathf.Max(DGInput.Brake, steer < 0f ? -steer : 0f);
            if (DGInput.ShiftUpPressed) Shift(1);
            if (DGInput.ShiftDownPressed) Shift(-1);
            car.gas = fuel > 0f ? gas : 0f;
            dust -= Time.deltaTime;
            if (dust <= 0f && car.RearGrounded && car.gas > 0.3f && Mathf.Abs(car.Speed) > 2f)
            {
                dust = 0.06f;
                Vector2 w = car.rearWheel.position;
                Color c = Pal.Day(S.top);
                c = Color.Lerp(c, new Color(0.75f, 0.68f, 0.55f), 0.6f); c.a = 0.55f;
                DGFx.Smoke(new Vector3(w.x - 0.3f, w.y - 0.3f, -0.9f), new Vector3(-1.5f, 0.6f, 0f), c, 0.45f);
                DGFx.Smoke(new Vector3(w.x - 0.3f, w.y - 0.3f, 0.9f), new Vector3(-1.5f, 0.6f, 0f), c, 0.45f);
            }
            car.brake = brake;

            if (state == State.Intro && stateTimer > 0.9f)
            {
                state = State.Play;
                car.controlsEnabled = true;
                hud.Big("GO!", UIKit.Green, 0.6f);
                DGAudio.Play(DGAudio.Go, 0.7f);
            }
            if (state == State.Play) Play(dt, gas);
            Pickups();
            EngineSound(dt);
        }

        void EngineSound(float dt)
        {
            if (engine == null) return;
            float wheel = Mathf.Abs(car.rearWheel.angularVelocity) / Mathf.Max(1f, car.MaxWheelSpeed);
            float target = Mathf.Clamp01(Mathf.Max(wheel, car.gas * 0.35f));
            rpm = Mathf.Lerp(rpm, target, 1f - Mathf.Exp(-dt * 6f));
            engine.pitch = Mathf.Lerp(0.7f, 2.4f, rpm);
            float vol = state == State.Over ? 0f : 0.22f + 0.35f * Mathf.Max(car.gas, rpm * 0.5f);
            engine.volume = Mathf.Lerp(engine.volume, vol, 1f - Mathf.Exp(-dt * 8f));
        }

        void Play(float dt, float gas)
        {
            // fuel
            fuel -= dt * V.fuelUse * (0.3f + 0.7f * car.gas);
            if (fuel < 0f) fuel = 0f;
            float f = fuel / fuelMax;
            hud.SetBar(f, f > 0.5f ? UIKit.Green : f > 0.25f ? UIKit.Accent : UIKit.Red);
            if (f < 0.2f && f > 0f)
            {
                lowFuelBeep -= dt;
                if (lowFuelBeep <= 0f) { DGAudio.Play(DGAudio.Beep, 0.35f, 0.8f); lowFuelBeep = 1.2f; }
            }

            // distance & milestones
            float d = car.Position.x - startX;
            if (d > distance) distance = d;
            int meters = Mathf.RoundToInt(distance);
            if (meters != shownMeters) { shownMeters = meters; hud.SetDistance(meters + " m"); }
            if (distance >= nextMilestone)
            {
                hud.Toast(Mathf.RoundToInt(nextMilestone) + " m!", UIKit.Gold);
                DGAudio.Play(DGAudio.Checkpoint, 0.6f);
                nextMilestone += 250f;
            }

            // air time and flips
            float ang = car.chassis.rotation;
            float dA = Mathf.DeltaAngle(lastAngle, ang);
            lastAngle = ang;
            if (!car.Grounded)
            {
                airTime += dt;
                airRot += dA;
            }
            else
            {
                if (!wasGrounded)
                {
                    int newFlips = Mathf.FloorToInt(Mathf.Abs(airRot) / 330f);
                    if (newFlips > 0)
                    {
                        flips += newFlips;
                        int bonus = 50 * newFlips;
                        Bonus(bonus);
                        hud.Toast((newFlips > 1 ? newFlips + "x FLIP!  +" : "FLIP!  +") + bonus, UIKit.Accent);
                        DGAudio.Play(DGAudio.Star, 0.8f);
                    }
                    else if (airTime > 1.1f)
                    {
                        int bonus = Mathf.RoundToInt(airTime * 10f);
                        Bonus(bonus);
                        hud.Toast("AIR TIME  +" + bonus, UIKit.Gold);
                        DGAudio.Play(DGAudio.Whoosh, 0.6f);
                    }
                }
                airTime = 0f;
                airRot = 0f;
            }
            wasGrounded = car.Grounded;

            // end conditions
            if (car.head != null && car.head.Hit) { GameOver("Driver down!", "Ouch! Don't land on your head."); return; }
            bool slow = Mathf.Abs(car.Speed) < 0.3f && Mathf.Abs(car.chassis.angularVelocity) < 10f;
            bool upsideDown = Mathf.Abs(Mathf.DeltaAngle(0f, car.chassis.rotation)) > 110f;
            stillTimer = slow && (fuel <= 0f || upsideDown) ? stillTimer + dt : 0f;
            if (stillTimer > 2.2f) GameOver(fuel <= 0f ? "Out of fuel!" : "Flipped over!", fuel <= 0f ? "Grab the red fuel cans on the way." : "Use gas / brake in the air to land on your wheels.");
        }

        void Bonus(int coinsValue)
        {
            bonusCoins += coinsValue;
            Save.D.coins += coinsValue;
        }

        protected override void BankRun()
        {
            if (state != State.Play || S == null) return;
            state = State.Over;
            var d = Save.D;
            if (distance > d.hillBest[stageIndex]) d.hillBest[stageIndex] = distance;
            d.coins += Mathf.RoundToInt(distance / 10f);
            Save.Flush();
        }

        void Shift(int dir)
        {
            if (Time.timeScale <= 0f || car == null) return;
            int next = Gearbox.Step(car.Gear, dir);
            if (next == car.Gear) return;
            if (car.SetGear(next)) DGAudio.Play(DGAudio.Shift, 0.6f);
            else { DGAudio.PlayUI(DGAudio.Error, 0.5f); hud.Toast("STOP BEFORE CHANGING DIRECTION", UIKit.Gold); }
        }

        // ------------------------------------------------------------------ pickups
        void SpawnPickups(int chunk, float x0, float x1)
        {
            if (rng == null) return;
            if (x0 < 30f) x0 = 30f;
            // a fuel can when due
            while (nextFuelX < x1)
            {
                if (nextFuelX >= x0 && freeCans.Count > 0)
                {
                    var t = freeCans.Dequeue();
                    t.position = new Vector3(nextFuelX, terrain.Height(nextFuelX) + 1.0f, 0f);
                    t.gameObject.SetActive(true);
                    live.Add(new Pickup { t = t, fuel = true });
                }
                nextFuelX += Mathf.Min(420f, 170f + nextFuelX * 0.06f);
            }
            // coin rows
            float x = x0 + 4f + (float)rng.NextDouble() * 8f;
            while (x < x1 - 6f)
            {
                int count = 5 + rng.Next(4);
                int value = rng.NextDouble() < 0.10 ? 10 : 2;
                if (rng.NextDouble() < 0.02) value = 25;
                for (int i = 0; i < count && freeCoins.Count > 0; i++)
                {
                    float cx = x + i * 1.6f;
                    if (Mathf.Abs(cx - nextFuelX) < 3f) continue;
                    var t = freeCoins.Dequeue();
                    t.position = new Vector3(cx, terrain.Height(cx) + 1.1f, 0f);
                    float s = value >= 25 ? 1.6f : value >= 10 ? 1.25f : 0.9f;
                    t.localScale = new Vector3(s, s, s);
                    t.gameObject.SetActive(true);
                    live.Add(new Pickup { t = t, value = value });
                }
                x += 16f + (float)rng.NextDouble() * 22f;
            }
        }

        void Pickups()
        {
            if (car == null) return;
            Vector2 c = car.Position, fw = car.frontWheel.position, rw = car.rearWheel.position;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                Vector2 pp = p.t.position;
                if (pp.x < c.x - 40f) { Free(i); continue; }
                if (state != State.Play) continue;
                float r = p.fuel ? 1.6f : 1.25f * p.t.localScale.x;
                if ((pp - c).sqrMagnitude < r * r || (pp - fw).sqrMagnitude < r * r || (pp - rw).sqrMagnitude < r * r)
                {
                    if (p.fuel)
                    {
                        fuel = fuelMax;
                        hud.Toast("FUEL!", UIKit.Green);
                        DGAudio.Play(DGAudio.Fuel, 0.8f);
                    }
                    else
                    {
                        coinsGot += p.value;
                        Save.D.coins += p.value;
                        DGFx.Glitter(p.t.position, p.value >= 10 ? UIKit.Green : UIKit.Gold, p.value >= 10 ? 26 : 12);
                        DGAudio.Play(DGAudio.Coin, 0.5f, p.value >= 10 ? 0.85f : 1f);
                        if (p.value >= 10) hud.Toast("+" + p.value, UIKit.Gold);
                    }
                    Free(i);
                }
            }
        }

        void Free(int i)
        {
            var p = live[i];
            p.t.gameObject.SetActive(false);
            (p.fuel ? freeCans : freeCoins).Enqueue(p.t);
            live.RemoveAt(i);
        }

        // ------------------------------------------------------------------ end of run
        void GameOver(string title, string tip)
        {
            if (state == State.Over) return;
            state = State.Over;
            car.controlsEnabled = false;
            var d = Save.D;
            bool best = distance > d.hillBest[stageIndex];
            if (best) d.hillBest[stageIndex] = distance;
            int distanceBonus = Mathf.RoundToInt(distance / 10f);
            d.coins += distanceBonus;
            int total = d.coins - coinsAtStart;
            Save.Flush();
            hud.SetCoins(d.coins);
            DGAudio.Play(best ? DGAudio.Win : DGAudio.Crash, 0.8f);
            hud.Big(best ? "NEW RECORD!" : title, best ? UIKit.Gold : UIKit.Red, 1.4f, best ? title : tip);
            string stats = "Distance  " + Mathf.RoundToInt(distance) + " m      Best  " + Mathf.RoundToInt(d.hillBest[stageIndex]) + " m" +
                           "\nCoins  " + coinsGot + "      Flips  " + flips + "      Distance bonus  " + distanceBonus;
            StartCoroutine(Results(best ? "NEW RECORD!" : title, best ? UIKit.Gold : UIKit.Accent, best ? title : tip, stats, total));
        }

        IEnumerator Results(string title, Color color, string sub, string stats, int reward)
        {
            yield return new WaitForSeconds(1.6f);
            hud.ClearBig();
            hud.ShowResults(title, color, sub, -1, stats, reward, false);
        }

        protected override void Restart() { Begin(); }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Save.Flush();
        }

        public override string DebugStatus()
        {
            return "hill stage=" + S.name + " car=" + V.name + " state=" + state + " x=" + car.Position.x.ToString("F1") + " y=" + car.Position.y.ToString("F1") +
                   " speed=" + car.Speed.ToString("F1") + " rot=" + car.chassis.rotation.ToString("F0") + " grounded=" + car.Grounded + " wheelie=" + car.Wheelie.ToString("F2") +
                   " fuel=" + fuel.ToString("F0") + "/" + fuelMax.ToString("F0") + " dist=" + distance.ToString("F0") + " coins=" + coinsGot + " live=" + live.Count;
        }

        public override string DebugCommand(string cmd)
        {
            var p = cmd.Split(' ');
            switch (p[0])
            {
                case "fuel": fuel = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); return "fuel " + fuel;
                case "over": GameOver("debug", ""); return "over";
                case "sign": car.motorSign = -car.motorSign; return "motorSign " + car.motorSign;
                default: return base.DebugCommand(cmd);
            }
        }
    }
}
