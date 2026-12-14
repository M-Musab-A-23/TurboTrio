using UnityEngine;
using UnityEngine.Rendering;

namespace DriveGame
{
    /// <summary>
    /// Registry of the generated art (materials, sprites, prefabs). Created by "Drive Game > Rebuild Everything"
    /// at Assets/DriveGame/Resources/DGAssets.asset and loaded from Resources at runtime.
    /// </summary>
    public sealed class DGAssets : ScriptableObject
    {
        [Header("Materials")]
        public Material palette;
        public Material paletteNight;
        public Material unlit;
        public Material shadow;
        public Material marker;
        public RenderPipelineAsset leanPipeline;
        public Material carGloss;
        public Material particle;
        public Material sky;
        public VolumeProfile postProfile;

        [Header("UI sprites")]
        public Sprite round, roundOutline, circle, ring, star, coin, pause, play, retry, home, next, back, cameraIcon, wheel,
            gasPedal, brakePedal, lockIcon, fuel, sound, soundOff, settings, check, car, trophy, arrow, wrench, flag, horn;

        [Header("Prefabs")]
        public GameObject playerCar;
        public Mesh[] playerBodies;           // one body mesh per paint colour
        public GameObject[] trafficCars;
        public GameObject[] hillVehicles;
        public GameObject coin3D, coinHill, fuelCan, cone, checkpointGate;

        static DGAssets inst;
        public static DGAssets I
        {
            get
            {
                if (inst == null) inst = Resources.Load<DGAssets>("DGAssets");
                return inst;
            }
        }
    }
}
