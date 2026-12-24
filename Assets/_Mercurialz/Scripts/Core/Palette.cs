using UnityEngine;

namespace Mercurialz
{
    /// <summary>Brand and world colours shared by UI, meshes and generated content.</summary>
    public static class Palette
    {
        public static readonly Color32 Orange = new Color32(0xFF, 0x79, 0x00, 255);
        public static readonly Color32 Yellow = new Color32(0xFF, 0xD6, 0x00, 255);
        public static readonly Color32 Navy = new Color32(0x18, 0x22, 0x35, 255);
        public static readonly Color32 White = new Color32(255, 255, 255, 255);
        public static readonly Color32 Good = new Color32(0x2F, 0xC9, 0x7A, 255);
        public static readonly Color32 Bad = new Color32(0xF0, 0x3E, 0x4D, 255);
        public static readonly Color32 Sky = new Color32(0x3E, 0xB4, 0xF0, 255);
        public static readonly Color32 Muted = new Color32(0x9A, 0xA6, 0xBC, 255);
        public static readonly Color32 NavyLight = new Color32(0x2A, 0x38, 0x54, 255);

        static readonly Color32[] Traits =
        {
            new Color32(0xE8, 0x3B, 0x46, 255), new Color32(0xFF, 0x8A, 0x1F, 255), new Color32(0xFF, 0xD8, 0x3A, 255),
            new Color32(0x35, 0xC4, 0x6A, 255), new Color32(0x2F, 0x86, 0xF0, 255), new Color32(0x8E, 0x4F, 0xE0, 255),
            new Color32(0xFF, 0x7F, 0xC0, 255), new Color32(0xF4, 0xF4, 0xF8, 255), new Color32(0x2C, 0x2C, 0x3A, 255)
        };

        static readonly Color32[] Skins =
        {
            new Color32(0xFF, 0xDC, 0xBE, 255), new Color32(0xF2, 0xC0, 0x96, 255),
            new Color32(0xD9, 0x9C, 0x6C, 255), new Color32(0xA8, 0x6E, 0x48, 255)
        };

        public const int TraitColorCount = 9;
        public const int SkinCount = 4;

        public static Color32 Of(TraitColor c) => Traits[(int)c];
        public static Color32 Skin(int i) => Skins[Mathf.Abs(i) % Skins.Length];

        public static Color32 Shade(Color32 c, float f) =>
            new Color32((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), c.a);

        /// <summary>Alpha is the "lit" mask in the toon shader: 0 means self-illuminated.</summary>
        public static Color32 Glow(Color32 c) => new Color32(c.r, c.g, c.b, 0);
    }
}
