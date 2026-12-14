using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Turns player input into car controls. The accelerator drives in the selected gear, the brake only brakes,
    /// and gears are changed with Q / E, the gamepad shoulder buttons or the on-screen gear panel.
    /// </summary>
    public sealed class CarPlayerInput : MonoBehaviour
    {
        public CarController car;

        void Reset() { car = GetComponent<CarController>(); }

        void Update()
        {
            if (car == null) return;
            car.driveInput = DGInput.Gas;
            car.brakeInput = DGInput.Brake;
            car.steerInput = DGInput.Steer;
            car.handbrakeInput = DGInput.Handbrake;

            if (Time.timeScale <= 0f) return;
            if (DGInput.ShiftUpPressed) Shift(1);
            if (DGInput.ShiftDownPressed) Shift(-1);
            if (DGInput.HornPressed) Honk();
        }

        public void Honk() { DGAudio.Play(DGAudio.Horn, 0.7f); }

        public void Shift(int dir)
        {
            if (car == null || !car.controlsEnabled) return;
            int next = Gearbox.Step(car.Gear, dir);
            if (next == car.Gear) return;
            // automatic: going back to D re-enters the gear that suits the speed
            if (car.SetGear(next)) DGAudio.Play(DGAudio.Shift, 0.6f);
            else
            {
                DGAudio.PlayUI(DGAudio.Error, 0.5f);
                var hud = GameMode.Current != null ? GameMode.Current.hud : null;
                if (hud != null) hud.Toast(next < car.Gear && next > 0 ? "TOO FAST TO SHIFT DOWN" : "STOP BEFORE CHANGING DIRECTION", UIKit.Gold);
            }
        }

        public void ToggleGear()
        {
            if (car != null) Shift(car.Gear > 0 ? -1 : 1);
        }
    }
}
