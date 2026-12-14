using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>Shared behaviour of the three game modes: pause menu, HUD wiring, camera setup and debug hooks.</summary>
    public abstract class GameMode : MonoBehaviour
    {
        public HUD hud;
        public TouchControls touch;
        public Camera mainCamera;

        public bool Paused { get; private set; }
        protected virtual bool CanPause { get { return true; } }
        protected virtual string MenuPanel { get { return ""; } }
        /// <summary>Label of the button that leaves the run for this mode's selection screen.</summary>
        protected virtual string MenuLabel { get { return "Menu"; } }
        /// <summary>True while a run is in progress (restarting or leaving would lose something).</summary>
        protected virtual bool RunInProgress { get { return false; } }
        /// <summary>Saves what an abandoned run has earned (distance bonus, records).</summary>
        protected virtual void BankRun() { }

        public static GameMode Current { get; private set; }

        Coroutine resumeRoutine;
        Button pauseSettings;

        protected virtual void Awake()
        {
            DGRuntime.Ensure();
            Current = this;
            UIKit.EnsureEventSystem();
        }

        protected virtual void OnDestroy()
        {
            if (Current == this) Current = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        protected virtual void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            DGRuntime.SetupCamera(mainCamera);
            if (hud != null)
            {
                if (hud.pauseButton != null) hud.pauseButton.onClick.AddListener(TogglePause);
                if (hud.resumeButton != null) hud.resumeButton.onClick.AddListener(TogglePause);
                if (hud.restartButton != null) hud.restartButton.onClick.AddListener(AskRestart);
                if (hud.menuButton != null) { hud.menuButton.onClick.AddListener(GoMenu); UIKit.SetLabel(hud.menuButton, MenuLabel); }
                if (hud.soundButton != null) hud.soundButton.onClick.AddListener(() =>
                {
                    Save.D.sound = !Save.D.sound; Save.Flush(); DGAudio.ApplyMute(); hud.RefreshSoundIcon();
                });
                if (hud.resultMenu != null) { hud.resultMenu.onClick.AddListener(GoMenu); UIKit.SetLabel(hud.resultMenu, MenuLabel); }
                if (hud.resultRetry != null) hud.resultRetry.onClick.AddListener(() => { hud.HideResults(); Restart(); });
                if (hud.resultNext != null) hud.resultNext.onClick.AddListener(() => { hud.HideResults(); Next(); });
                pauseSettings = hud.AddPauseSettings();
                if (pauseSettings != null) pauseSettings.onClick.AddListener(OpenSettings);
                hud.ShowPause(false);
                hud.HideResults();
                hud.SetCoins(Save.D.coins);
            }
            if (touch != null) touch.SetTouchVisible(Save.D.touch);
            DGRuntime.ApplyUIScale();
        }

        void OpenSettings()
        {
            UIDialog.Menu("SETTINGS", null, new List<UIDialog.Option>
            {
                new UIDialog.Option(() => "Sound:  " + (Save.D.sound ? "ON" : "OFF"), () => { Save.D.sound = !Save.D.sound; Save.Flush(); DGAudio.ApplyMute(); hud.RefreshSoundIcon(); }),
                new UIDialog.Option(() => "Volume:  " + Mathf.RoundToInt(Save.D.volume * 100f) + "%", () => { Save.D.volume = Save.D.volume <= 0.26f ? 1f : Save.D.volume - 0.25f; Save.Flush(); DGAudio.ApplyMute(); }),
                new UIDialog.Option(() => "Screen shake:  " + (Save.D.noShake ? "OFF" : "ON"), () => { Save.D.noShake = !Save.D.noShake; Save.Flush(); }),
                new UIDialog.Option(() => "Text size:  " + (Save.D.largeUI ? "LARGE" : "NORMAL"), () => { Save.D.largeUI = !Save.D.largeUI; Save.Flush(); DGRuntime.ApplyUIScale(); }),
                new UIDialog.Option(() => "On-screen controls:  " + (Save.D.touch ? "AUTO" : "OFF"), () => { Save.D.touch = !Save.D.touch; Save.Flush(); if (touch != null) touch.SetTouchVisible(Save.D.touch); }),
                new UIDialog.Option(() => "Gearbox:  " + (Save.D.manualGears ? "MANUAL" : "AUTOMATIC"), () => { Save.D.manualGears = !Save.D.manualGears; Save.Flush(); }),
                new UIDialog.Option(() => "Music:  " + (Save.D.noMusic ? "OFF" : "ON"), () => { Save.D.noMusic = !Save.D.noMusic; Save.Flush(); }),
                new UIDialog.Option(() => "Speed units:  " + (Save.D.mph ? "MPH" : "KM/H"), () => { Save.D.mph = !Save.D.mph; Save.Flush(); }),
            });
        }

        void AskRestart()
        {
            if (!RunInProgress) { DoRestart(); return; }
            UIDialog.Confirm("Restart?", "This run will start again from the beginning.", "Restart", UIKit.Blue, DoRestart);
        }

        void DoRestart()
        {
            BankRun();
            SetPaused(false);
            Restart();
        }

        protected virtual void Update()
        {
            if (DGInput.PausePressed && CanPause && !DGRuntime.Loading && !UIDialog.IsOpen) TogglePause();
        }

        // switching away from the window pauses the game
        void OnApplicationFocus(bool focus) { if (!focus) AutoPause(); }
        void OnApplicationPause(bool paused) { if (paused) AutoPause(); }
        void AutoPause()
        {
            if (DGInput.Injecting || DGBench.Requested || DGRuntime.Loading || !CanPause) return;
            if (!Paused || resumeRoutine != null) SetPaused(true);
        }

        void OnApplicationQuit() { BankRun(); Save.Flush(); }

        public void TogglePause()
        {
            if (!Paused || resumeRoutine != null) { SetPaused(true); return; }
            if (RunInProgress && hud != null) resumeRoutine = StartCoroutine(ResumeCountdown());
            else SetPaused(false);
        }

        /// <summary>3-2-1 before the world moves again.</summary>
        IEnumerator ResumeCountdown()
        {
            hud.ShowPause(false);
            UIFocus.Clear();
            for (int n = 3; n > 0; n--)
            {
                hud.Big(n.ToString(), Color.white, 0f);
                DGAudio.PlayUI(DGAudio.Beep, 0.6f);
                float end = Time.unscaledTime + 0.55f;
                while (Time.unscaledTime < end) yield return null;
            }
            hud.ClearBig();
            resumeRoutine = null;
            SetPaused(false);
        }

        public void SetPaused(bool on)
        {
            if (on && !CanPause) return;
            if (resumeRoutine != null) { StopCoroutine(resumeRoutine); resumeRoutine = null; if (hud != null) hud.ClearBig(); }
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            if (hud != null) hud.ShowPause(on);
            if (on) { DGInput.ClearTouch(); if (hud != null) UIFocus.Select(hud.resumeButton); }
            else { UIDialog.Close(); UIFocus.Clear(); }
        }

        protected void GoMenu()
        {
            BankRun();
            Paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameFlow.ToMenu(MenuPanel);
        }

        protected abstract void Restart();
        protected virtual void Next() { Restart(); }

        public abstract string DebugStatus();
        public virtual string DebugCommand(string cmd) { return "unknown command: " + cmd; }
    }
}
