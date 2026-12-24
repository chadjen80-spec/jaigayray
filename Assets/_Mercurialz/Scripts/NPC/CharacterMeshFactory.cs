using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Builds and caches chibi character part meshes (about 1.5k triangles per character).</summary>
    public static class CharacterMeshFactory
    {
        static readonly Dictionary<int, Mesh> Bodies = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, Mesh> Heads = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, Mesh> Faces = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, Mesh> Limbs = new Dictionary<int, Mesh>();

        public const float HeadRadius = 0.43f;

        static Mesh Cached(Dictionary<int, Mesh> d, int key, System.Func<Mesh> make)
        {
            if (d.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            m.hideFlags = HideFlags.DontSave;
            d[key] = m;
            return m;
        }

        public static Mesh Body(CharacterLook l)
        {
            int key = (int)l.outfit + (int)l.top * 10 + (int)l.bottom * 100 + (int)l.accessory * 1000;
            return Cached(Bodies, key, () => BuildBody(l));
        }

        public static Mesh Head(CharacterLook l)
        {
            int key = l.skin + l.hairStyle * 10 + (int)l.hair * 100 + (int)l.accessory * 1000 + (int)l.outfit * 10000 + (int)l.top * 100000;
            return Cached(Heads, key, () => BuildHead(l));
        }

        public static Mesh Face(Expression e) => Cached(Faces, (int)e, () => BuildFace(e));

        public static Mesh Arm(CharacterLook l) =>
            Cached(Limbs, l.skin + SleeveKey(l) * 10, () => new MeshBuilder()
                .Cylinder(new Vector3(0, -0.24f, 0), 0.075f, 0.095f, 0.26f, SleeveColor(l), 8)
                .Sphere(new Vector3(0, -0.28f, 0), Vector3.one * 0.095f, Palette.Skin(l.skin), 8, 6)
                .Build("Arm"));

        public static Mesh Leg(CharacterLook l) =>
            Cached(Limbs, 1000 + (int)l.bottom, () => new MeshBuilder()
                .Cylinder(new Vector3(0, -0.2f, 0), 0.1f, 0.115f, 0.22f, Palette.Of(l.bottom), 8)
                .Sphere(new Vector3(0, -0.22f, 0.05f), new Vector3(0.12f, 0.085f, 0.17f), Palette.Navy, 8, 6)
                .Build("Leg"));

        static int SleeveKey(CharacterLook l) => l.outfit == Outfit.RescueVest ? 20 : l.outfit == Outfit.Officer ? 21 : (int)l.top;

        static Color32 SleeveColor(CharacterLook l) =>
            l.outfit == Outfit.RescueVest ? Palette.Navy : l.outfit == Outfit.Officer ? new Color32(0x3B, 0x5C, 0x8E, 255) : Palette.Of(l.top);

        static Mesh BuildBody(CharacterLook l)
        {
            var b = new MeshBuilder();
            var top = Palette.Of(l.top);
            var bottom = Palette.Of(l.bottom);
            switch (l.outfit)
            {
                case Outfit.Dress:
                    b.Cylinder(new Vector3(0, 0.16f, 0), 0.40f, 0.20f, 0.28f, top, 12);
                    b.Cylinder(new Vector3(0, 0.44f, 0), 0.20f, 0.23f, 0.26f, top, 12);
                    b.Cylinder(new Vector3(0, 0.42f, 0), 0.225f, 0.225f, 0.05f, bottom, 12);
                    break;
                case Outfit.Armor:
                    b.Cylinder(new Vector3(0, 0.22f, 0), 0.24f, 0.28f, 0.46f, top, 8);
                    b.Sphere(new Vector3(-0.29f, 0.64f, 0), Vector3.one * 0.13f, Palette.Yellow, 8, 5);
                    b.Sphere(new Vector3(0.29f, 0.64f, 0), Vector3.one * 0.13f, Palette.Yellow, 8, 5);
                    b.Box(new Vector3(0, 0.5f, 0.25f), new Vector3(0.2f, 0.2f, 0.06f), Palette.Yellow);
                    break;
                case Outfit.Robe:
                    b.Cylinder(new Vector3(0, 0.06f, 0), 0.36f, 0.21f, 0.64f, top, 12);
                    b.Box(new Vector3(0, 0.4f, 0.24f), new Vector3(0.08f, 0.55f, 0.06f), bottom, Quaternion.Euler(-13, 0, 0));
                    break;
                case Outfit.RescueVest:
                    b.Cylinder(new Vector3(0, 0.2f, 0), 0.25f, 0.24f, 0.5f, Palette.Orange, 12);
                    b.Cylinder(new Vector3(0, 0.34f, 0), 0.262f, 0.26f, 0.06f, Palette.Glow(Palette.Yellow), 12);
                    b.Cylinder(new Vector3(0, 0.5f, 0), 0.258f, 0.255f, 0.05f, Palette.White, 12);
                    b.Box(new Vector3(0, 0.6f, -0.24f), new Vector3(0.3f, 0.3f, 0.14f), Palette.Navy);
                    b.Box(new Vector3(0, 0.6f, -0.315f), new Vector3(0.06f, 0.18f, 0.02f), Palette.White);
                    b.Box(new Vector3(0, 0.6f, -0.316f), new Vector3(0.18f, 0.06f, 0.02f), Palette.White);
                    break;
                case Outfit.Officer:
                    b.Cylinder(new Vector3(0, 0.2f, 0), 0.25f, 0.24f, 0.5f, new Color32(0x3B, 0x5C, 0x8E, 255), 12);
                    b.Cylinder(new Vector3(0, 0.26f, 0), 0.26f, 0.26f, 0.06f, Palette.Navy, 12);
                    b.Box(new Vector3(0.1f, 0.56f, 0.24f), new Vector3(0.08f, 0.09f, 0.03f), Palette.Glow(Palette.Yellow));
                    break;
                default:
                    b.Cylinder(new Vector3(0, 0.3f, 0), 0.24f, 0.22f, 0.4f, top, 12);
                    b.Cylinder(new Vector3(0, 0.2f, 0), 0.24f, 0.24f, 0.12f, bottom, 12);
                    b.Box(new Vector3(0, 0.5f, 0.225f), new Vector3(0.16f, 0.16f, 0.03f), Palette.White);
                    break;
            }

            switch (l.accessory)
            {
                case Accessory.Backpack:
                    b.Box(new Vector3(0, 0.5f, -0.3f), new Vector3(0.4f, 0.44f, 0.24f), new Color32(0x7A, 0x4B, 0x2A, 255));
                    b.Box(new Vector3(0, 0.42f, -0.44f), new Vector3(0.26f, 0.2f, 0.08f), new Color32(0xA8, 0x6B, 0x3C, 255));
                    b.Sphere(new Vector3(0.15f, 0.32f, -0.46f), Vector3.one * 0.06f, Palette.Yellow, 6, 4);
                    break;
                case Accessory.Cape:
                    b.Quad(new Vector3(0.38f, 0.1f, -0.42f), new Vector3(0.2f, 0.72f, -0.2f), new Vector3(-0.2f, 0.72f, -0.2f), new Vector3(-0.38f, 0.1f, -0.42f), new Color32(0x9C, 0x12, 0x2E, 255), new Color32(0xD8, 0x1F, 0x45, 255));
                    b.Quad(new Vector3(-0.38f, 0.1f, -0.415f), new Vector3(-0.2f, 0.72f, -0.195f), new Vector3(0.2f, 0.72f, -0.195f), new Vector3(0.38f, 0.1f, -0.415f), new Color32(0x6E, 0x0C, 0x20, 255), new Color32(0x9C, 0x12, 0x2E, 255));
                    b.Cylinder(new Vector3(0, 0.67f, 0), 0.24f, 0.2f, 0.07f, Palette.Yellow, 12);
                    break;
                case Accessory.Scarf:
                    b.Cylinder(new Vector3(0, 0.64f, 0), 0.27f, 0.25f, 0.13f, new Color32(0x19, 0xC2, 0xB0, 255), 12);
                    b.Box(new Vector3(0.12f, 0.48f, 0.27f), new Vector3(0.13f, 0.34f, 0.05f), new Color32(0x12, 0xA0, 0x92, 255));
                    break;
                case Accessory.Camera:
                    b.Box(new Vector3(0, 0.44f, 0.31f), new Vector3(0.26f, 0.17f, 0.12f), new Color32(0x22, 0x22, 0x2A, 255));
                    b.Cylinder(new Vector3(0, 0.44f, 0.36f), 0.075f, 0.09f, 0.16f, new Color32(0x44, 0x44, 0x50, 255), 10, Quaternion.Euler(90, 0, 0));
                    b.Box(new Vector3(0.08f, 0.55f, 0.31f), new Vector3(0.08f, 0.05f, 0.06f), Palette.Glow(Palette.White));
                    break;
            }
            return b.Build("Body");
        }

        // Head space: origin at head centre.
        static Mesh BuildHead(CharacterLook l)
        {
            var b = new MeshBuilder();
            const float R = HeadRadius;
            var skin = Palette.Skin(l.skin);
            var hair = Palette.Of(l.hair);
            b.Sphere(Vector3.zero, new Vector3(R, R * 0.94f, R * 0.96f), skin, 16, 11);
            b.Sphere(new Vector3(-R * 0.97f, -0.05f, 0), Vector3.one * 0.08f, skin, 6, 5);
            b.Sphere(new Vector3(R * 0.97f, -0.05f, 0), Vector3.one * 0.08f, skin, 6, 5);

            if (l.outfit == Outfit.Officer)
            {
                b.Sphere(new Vector3(0, 0.03f, -0.03f), Vector3.one * (R * 1.04f), Palette.Navy, 14, 6, 0, 0.42f);
                b.Cylinder(new Vector3(0, 0.26f, 0), 0.44f, 0.5f, 0.16f, new Color32(0x3B, 0x5C, 0x8E, 255), 14);
                b.Box(new Vector3(0, 0.25f, 0.42f), new Vector3(0.46f, 0.03f, 0.22f), Palette.Navy);
                b.Sphere(new Vector3(0, 0.34f, 0.47f), Vector3.one * 0.06f, Palette.Glow(Palette.Yellow), 6, 4);
                return b.Build("Head");
            }

            var tilt = Quaternion.Euler(-24, 0, 0);
            b.Sphere(new Vector3(0, 0.035f, -0.03f), Vector3.one * (R * 1.08f), hair, 16, 7, 0, 0.5f, tilt);
            for (int i = -2; i <= 2; i++) // fringe
                b.Box(new Vector3(i * 0.13f, 0.25f - Mathf.Abs(i) * 0.03f, 0.355f - Mathf.Abs(i) * 0.05f), new Vector3(0.14f, 0.15f, 0.08f), hair, Quaternion.Euler(-28, i * 17, i * 7), 1.1f);
            switch (l.hairStyle)
            {
                case 1: // twin tails
                    foreach (int s in new[] { -1, 1 })
                    {
                        b.Sphere(new Vector3(s * 0.45f, 0.2f, -0.08f), Vector3.one * 0.13f, hair, 8, 6);
                        b.Cylinder(new Vector3(s * 0.55f, -0.36f, -0.12f), 0.03f, 0.13f, 0.52f, hair, 8, Quaternion.Euler(0, 0, s * 10));
                    }
                    break;
                case 2: // long
                    b.Sphere(new Vector3(0, -0.12f, -0.17f), new Vector3(0.4f, 0.5f, 0.27f), hair, 12, 8);
                    break;
                case 3: // spiky
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f;
                        var dir = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 1);
                        b.Cylinder(new Vector3(0, 0.27f, -0.05f) + dir * 0.17f, 0.13f, 0f, 0.36f, hair, 6, Quaternion.FromToRotation(Vector3.up, dir * 0.75f + Vector3.up));
                    }
                    b.Cylinder(new Vector3(0, 0.36f, -0.03f), 0.14f, 0f, 0.36f, hair, 6);
                    break;
                case 4: // bun
                    b.Sphere(new Vector3(0, 0.5f, -0.1f), Vector3.one * 0.18f, hair, 10, 7);
                    break;
            }

            if (l.outfit == Outfit.RescueVest)
            {
                b.Sphere(new Vector3(0, 0.07f, -0.02f), new Vector3(R * 1.16f, R * 1.12f, R * 1.16f), Palette.Orange, 16, 6, 0, 0.43f);
                b.Cylinder(new Vector3(0, 0.155f, -0.02f), 0.51f, 0.49f, 0.05f, Palette.White, 16);
                b.Box(new Vector3(0, 0.47f, 0.24f), new Vector3(0.05f, 0.15f, 0.05f), Palette.White, Quaternion.Euler(38, 0, 0));
                b.Box(new Vector3(0, 0.47f, 0.24f), new Vector3(0.15f, 0.05f, 0.05f), Palette.White, Quaternion.Euler(38, 0, 0));
                b.Cylinder(new Vector3(0, 0.53f, -0.02f), 0.1f, 0.08f, 0.1f, Palette.Glow(Palette.Yellow), 8);
            }

            switch (l.accessory)
            {
                case Accessory.CatEars:
                    foreach (int s in new[] { -1, 1 })
                    {
                        b.Cylinder(new Vector3(s * 0.25f, 0.34f, 0), 0.15f, 0f, 0.32f, Palette.Of(TraitColor.Black), 4, Quaternion.Euler(0, 0, -s * 16));
                        b.Cylinder(new Vector3(s * 0.25f, 0.35f, 0.06f), 0.09f, 0f, 0.22f, Palette.Of(TraitColor.Pink), 4, Quaternion.Euler(0, 0, -s * 16));
                    }
                    break;
                case Accessory.WizardHat:
                    b.Cylinder(new Vector3(0, 0.27f, -0.04f), 0.68f, 0.64f, 0.05f, new Color32(0x4B, 0x2C, 0x9C, 255), 16);
                    b.Cylinder(new Vector3(0, 0.31f, -0.04f), 0.4f, 0.02f, 0.72f, new Color32(0x5E, 0x3A, 0xBE, 255), 12, Quaternion.Euler(-10, 0, 6));
                    b.Cylinder(new Vector3(0, 0.31f, -0.04f), 0.41f, 0.37f, 0.08f, Palette.Yellow, 12, Quaternion.Euler(-10, 0, 6));
                    break;
                case Accessory.Headphones:
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-90, 90, i / 8f) * Mathf.Deg2Rad;
                        b.Box(new Vector3(Mathf.Sin(a) * 0.51f, Mathf.Cos(a) * 0.51f, 0), new Vector3(0.21f, 0.07f, 0.09f), Palette.Of(TraitColor.Black), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg));
                    }
                    foreach (int s in new[] { -1, 1 })
                        b.Cylinder(new Vector3(s * 0.42f, -0.03f, 0), 0.17f, 0.15f, 0.13f, Palette.Glow(new Color32(0x26, 0xE0, 0xD0, 255)), 10, Quaternion.Euler(0, 0, -s * 90));
                    break;
                case Accessory.Glasses:
                    foreach (int s in new[] { -1, 1 })
                    {
                        b.Cylinder(new Vector3(s * 0.165f, -0.02f, 0.4f), 0.15f, 0.15f, 0.035f, Palette.Of(TraitColor.Black), 12, Quaternion.Euler(90, 0, 0));
                        b.Disc(new Vector3(s * 0.165f, -0.02f, 0.437f), 0.115f, Palette.Glow(new Color32(0xBF, 0xF4, 0xFF, 255)), 12, Quaternion.Euler(90, 0, 0));
                    }
                    b.Box(new Vector3(0, -0.01f, 0.425f), new Vector3(0.08f, 0.03f, 0.03f), Palette.Of(TraitColor.Black));
                    break;
            }
            return b.Build("Head");
        }

        // Discs rotated 90 degrees on X face +Z.
        static Mesh BuildFace(Expression e)
        {
            var b = new MeshBuilder();
            var face = Quaternion.Euler(90, 0, 0);
            var ink = Palette.Glow(new Color32(0x20, 0x18, 0x28, 255));
            var white = Palette.Glow(Palette.White);
            float eyeX = 0.16f, eyeY = -0.03f, z = 0.405f;

            void Ellipse(float x, float y, float dz, float rx, float ry, Color32 c) =>
                b.Sphere(new Vector3(x, y, z + dz), new Vector3(rx, ry, 0.012f), c, 12, 6);
            void Bar(float x, float y, float w, float h, float ang, Color32 c, float dz = 0.02f) =>
                b.Box(new Vector3(x, y, z + dz), new Vector3(w, h, 0.02f), c, Quaternion.Euler(0, 0, ang));

            foreach (int s in new[] { -1, 1 })
            {
                switch (e)
                {
                    case Expression.Happy:
                        Bar(s * eyeX - 0.035f, eyeY, 0.1f, 0.035f, 40, ink);
                        Bar(s * eyeX + 0.035f, eyeY, 0.1f, 0.035f, -40, ink);
                        break;
                    case Expression.Panic:
                        Ellipse(s * eyeX, eyeY, 0, 0.115f, 0.14f, white);
                        Ellipse(s * eyeX, eyeY, 0.012f, 0.035f, 0.04f, ink);
                        Bar(s * eyeX, eyeY + 0.19f, 0.14f, 0.03f, -s * 22, ink);
                        break;
                    case Expression.Smug:
                        Ellipse(s * eyeX, eyeY, 0, 0.075f, 0.055f, ink);
                        Ellipse(s * eyeX + 0.025f, eyeY + 0.01f, 0.012f, 0.02f, 0.02f, white);
                        Bar(s * eyeX, eyeY + 0.07f, 0.18f, 0.03f, s * 8, ink);
                        break;
                    default:
                        Ellipse(s * eyeX, eyeY, 0, 0.07f, 0.1f, ink);
                        Ellipse(s * eyeX + 0.02f, eyeY + 0.04f, 0.012f, 0.026f, 0.032f, white);
                        if (e == Expression.Angry) Bar(s * eyeX, eyeY + 0.12f, 0.17f, 0.04f, s * 24, ink);
                        if (e == Expression.Sad) Bar(s * eyeX, eyeY + 0.14f, 0.14f, 0.03f, -s * 20, ink);
                        break;
                }
                var blush = Palette.Glow(new Color32(0xFF, 0x9A, 0x9A, 255));
                b.Sphere(new Vector3(s * 0.27f, -0.15f, z - 0.075f), new Vector3(0.055f, 0.03f, 0.03f), blush, 8, 5);
            }

            float my = -0.19f;
            var red = Palette.Glow(new Color32(0xD8, 0x3A, 0x4E, 255));
            switch (e)
            {
                case Expression.Happy: Ellipse(0, my, -0.02f, 0.09f, 0.065f, red); break;
                case Expression.Panic: Ellipse(0, my - 0.02f, -0.02f, 0.075f, 0.1f, ink); Ellipse(0, my - 0.06f, -0.01f, 0.045f, 0.04f, red); break;
                case Expression.Angry: Bar(0, my, 0.15f, 0.035f, 0, ink, -0.01f); break;
                case Expression.Smug: Bar(0.02f, my + 0.01f, 0.13f, 0.03f, 16, ink, -0.01f); break;
                case Expression.Sad: Bar(-0.03f, my, 0.08f, 0.028f, 28, ink, -0.01f); Bar(0.03f, my, 0.08f, 0.028f, -28, ink, -0.01f); break;
                default: Bar(-0.025f, my, 0.06f, 0.026f, -22, ink, -0.01f); Bar(0.025f, my, 0.06f, 0.026f, 22, ink, -0.01f); break;
            }
            return b.Build("Face");
        }
    }
}
