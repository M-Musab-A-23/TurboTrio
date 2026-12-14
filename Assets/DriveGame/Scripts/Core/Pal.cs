using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Low-poly colour palette. Every generated mesh samples one texel of a 16x16 palette texture, so almost the
    /// whole game is drawn with ONE material (cheap for the SRP batcher and static batching).
    /// </summary>
    public static class Pal
    {
        public const int Size = 16;

        public const int White = 0, Black = 1, Asphalt = 2, AsphaltDark = 3, Concrete = 4, Sidewalk = 5, LineWhite = 6, LineYellow = 7,
            Grass = 8, GrassDark = 9, Dirt = 10, DirtDark = 11, Sand = 12, SandDark = 13, Snow = 14, Ice = 15,
            MoonRock = 16, MoonDark = 17, Leaf = 18, LeafDark = 19, Trunk = 20, Glass = 21, GlassLight = 22, Tire = 23,
            Rim = 24, Chrome = 25, Headlight = 26, Taillight = 27, Indicator = 28, Cone = 29, BarrierRed = 30, BarrierWhite = 31,
            CarRed = 32, CarBlue = 33, CarYellow = 34, CarGreen = 35, CarOrange = 36, CarPurple = 37, CarCyan = 38, CarPink = 39,
            CarWhite = 40, CarBlack = 41, CarSilver = 42, Taxi = 43,
            Bld0 = 44, // 12 building colours: 44..55
            Roof = 56, Door = 57, BldWindow = 58, Water = 59, Gold = 60, GoldDark = 61, FuelRed = 62, Helmet = 63,
            Skin = 64, Shirt = 65, Rubber = 66, Metal = 67, MetalDark = 68, Wood = 69, Hedge = 70, Flower = 71,
            MarkGreen = 72, MarkYellow = 73, SkyDay = 74, Dark = 75, Lamp = 76, BrakeGlow = 77, Navy = 78, Steel = 79,
            PureWhite = 80, BldWindowDark = 81, Moss = 82, Rock = 83, RockDark = 84, Pine = 85, IceDark = 86, Crater = 87,
            DuneLight = 88, Cactus = 89, Mountain = 90, MountainFar = 91, Cloud = 92, Police = 93, Bus = 94, Stripe = 95;

        public const int CarPaintFirst = 32, CarPaintCount = 12, BuildingFirst = 44, BuildingCount = 12;

        static readonly int[] DayHex =
        {
            0xF4F4F0, 0x1C1D21, 0x3C3F45, 0x2F3237, 0x9EA1A4, 0xC4C0B6, 0xF0F0EA, 0xF2C230,   // 0-7
            0x63B04A, 0x468F3C, 0x8F5E38, 0x6B4428, 0xE6C77F, 0xC9A35F, 0xF2F6FA, 0xBFE3F2,   // 8-15
            0xA3A5AD, 0x6E7078, 0x45A350, 0x2E7D3F, 0x6F4D31, 0x2C3E50, 0x6F8FAE, 0x1F2023,   // 16-23
            0xC9CDD3, 0xE3E7ED, 0xFFF3C4, 0xC9302C, 0xFF9A1F, 0xFF6B1A, 0xD7263D, 0xF4F4F4,   // 24-31
            0xE63946, 0x2D6CDF, 0xF4C430, 0x2BB673, 0xF77F00, 0x7B4FD6, 0x1FB5C9, 0xEF5DA8,   // 32-39
            0xEDEFF2, 0x2A2D34, 0xA9B0BA, 0xFFC300, 0xE8D9B5, 0xB5523B, 0xF1E6C8, 0x3E8E8A,   // 40-47
            0x5B6C8F, 0xF2B38A, 0x8C8F94, 0xA8D5BA, 0xE98A7A, 0xA9C8E8, 0x8E3B2E, 0xC7C08A,   // 48-55
            0x6E6E73, 0x5A3B26, 0x3A4E63, 0x4AA3DF, 0xFFD23F, 0xE0A800, 0xE5383B, 0x3A86FF,   // 56-63
            0xF1C27D, 0x2A9D8F, 0x2B2B2E, 0x8D99A6, 0x55606B, 0xA0703F, 0x3F8F47, 0xF25C8A,   // 64-71
            0x34D27B, 0xFFC93C, 0x8FC6EE, 0x15171C, 0xFFE9A8, 0xFF2A2A, 0x1D3557, 0x7A8794,   // 72-79
            0xFFFFFF, 0x34465A, 0x6E8B3D, 0x8A8178, 0x5F5852, 0x2F6B45, 0x8FB8CC, 0x7D7F87,   // 80-87
            0xF0D9A0, 0x4E9A4A, 0x7C8DA6, 0xA9B8CC, 0xFFFFFF, 0x1F3B70, 0xF2A900, 0xE7E7E7,   // 88-95
        };

        /// <summary>Texture coordinate of the centre of a palette texel.</summary>
        public static Vector2 UV(int index)
        {
            index = Mathf.Clamp(index, 0, Size * Size - 1);
            int x = index % Size, y = index / Size;
            return new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size);
        }

        public static Color Day(int index)
        {
            if (index < 0 || index >= DayHex.Length) return Color.black;
            int h = DayHex[index];
            return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1f);
        }

        /// <summary>Albedo used by the night material (darker, slightly blue; lights and lit windows stay bright).</summary>
        public static Color Night(int index)
        {
            if (index >= DayHex.Length) return Color.black;
            switch (index)
            {
                case BldWindow: return new Color(1.0f, 0.83f, 0.47f);
                case Lamp: return new Color(1.0f, 0.94f, 0.72f);
                case Headlight: return new Color(1.0f, 0.97f, 0.86f);
                case Taillight: return new Color(0.95f, 0.16f, 0.12f);
                case BrakeGlow: return new Color(1.0f, 0.2f, 0.15f);
                case Indicator: return new Color(1.0f, 0.62f, 0.15f);
                case Gold: return new Color(1.0f, 0.82f, 0.25f);
                case MarkGreen: return new Color(0.3f, 0.95f, 0.55f);
                case MarkYellow: return new Color(1.0f, 0.82f, 0.25f);
                case LineWhite: return new Color(0.62f, 0.62f, 0.6f);
                case LineYellow: return new Color(0.7f, 0.56f, 0.16f);
            }
            Color c = Day(index);
            Color dim = Color.Lerp(c * 0.45f, new Color(0.10f, 0.12f, 0.20f), 0.2f);
            dim.a = 1f;
            return dim;
        }

        /// <summary>Emission used by the night material: lit windows, lamps and car lights glow.</summary>
        public static Color Emission(int index)
        {
            switch (index)
            {
                case BldWindow: return new Color(1.0f, 0.82f, 0.45f) * 0.85f;
                case Headlight: return new Color(1.0f, 0.95f, 0.8f) * 1.1f;
                case Lamp: return new Color(1.0f, 0.9f, 0.6f) * 1.2f;
                case Taillight: return new Color(0.9f, 0.08f, 0.06f) * 0.9f;
                case BrakeGlow: return new Color(1.0f, 0.1f, 0.08f) * 1.3f;
                case Indicator: return new Color(1.0f, 0.55f, 0.1f) * 0.8f;
                case LineWhite: return new Color(0.16f, 0.16f, 0.15f);
                case LineYellow: return new Color(0.2f, 0.15f, 0.03f);
                case Gold: return new Color(0.45f, 0.35f, 0.05f);
                case MarkGreen: return new Color(0.1f, 0.5f, 0.25f);
                case MarkYellow: return new Color(0.5f, 0.4f, 0.1f);
                case Taxi: return new Color(0.25f, 0.18f, 0.0f);
                default: return Color.black;
            }
        }

        public static Texture2D MakeTexture(int mode)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false);
            var px = new Color[Size * Size];
            for (int i = 0; i < px.Length; i++)
                px[i] = mode == 0 ? Day(i) : mode == 1 ? Night(i) : Emission(i);
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, false);
            return tex;
        }
    }
}
