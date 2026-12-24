using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    static class TextureGenerator
    {
        public static void Run()
        {
            Sprite("Rounded", 64, 22, p => RoundBox(p, 31, 20));
            Sprite("Circle", 128, 0, p => p.magnitude - 62);
            Sprite("Ring", 128, 0, p => Mathf.Abs(p.magnitude - 55) - 7);
            Sprite("Arrow", 128, 0, Arrow);
            Halo();
            Logo();
        }

        static float RoundBox(Vector2 p, float half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - Vector2.one * (half - r);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
        }

        /// <summary>Navigation chevron pointing up: a triangle with a notch cut from its base.</summary>
        static float Arrow(Vector2 p)
        {
            float x = Mathf.Abs(p.x);
            var side = new Vector2(108, 46).normalized;                 // outward normal of the right edge
            float edge = Vector2.Dot(new Vector2(x, p.y) - new Vector2(0, 58), side);
            var under = new Vector2(24, -46).normalized;                // outward normal of the notched base
            float notch = Vector2.Dot(new Vector2(x, p.y) - new Vector2(0, -26), new Vector2(-under.x, under.y));
            return Mathf.Max(edge, notch);
        }

        static void Sprite(string name, int size, float border, Func<Vector2, float> sdf)
        {
            Save(name, size, border, (p) => new Color(1, 1, 1, Mathf.Clamp01(0.5f - sdf(p))));
        }

        static void Halo() => Save("Halo", 128, 0, p =>
        {
            float d = p.magnitude / 63f;
            float ring = Mathf.Exp(-Mathf.Pow((d - 0.78f) * 11, 2)), core = Mathf.Clamp01(1 - d) * 0.35f;
            return new Color(1, 1, 1, Mathf.Clamp01(ring + core) * (d < 1 ? 1 : 0));
        });

        /// <summary>Original mark: a rescue-orange tile, a speech bubble and an alert sign.</summary>
        static void Logo()
        {
            Color Shade(Vector2 p)
            {
                float tile = RoundBox(p, 250, 90);
                if (tile > 0.5f) return new Color(0, 0, 0, 0);
                Color c = Color.Lerp(Palette.Orange, new Color(1f, 0.62f, 0.1f), Mathf.InverseLerp(-250, 250, p.y));
                float ray = Mathf.Sin(Mathf.Atan2(p.y - 20, p.x) * 12);
                if (ray > 0) c = Color.Lerp(c, Color.white, 0.12f);
                var bp = p - new Vector2(0, 30);
                float bubble = RoundBox(new Vector2(bp.x * 0.86f, bp.y), 150, 70);
                float tail = Mathf.Max(Mathf.Abs(p.x + 60 + (p.y + 130) * 0.45f) - Mathf.Max(0, (p.y + 215) * 0.5f), -(p.y + 210));
                tail = Mathf.Max(tail, p.y + 100);
                float s = Mathf.Min(bubble, tail);
                if (s < 18) c = Palette.Navy;
                if (s < 0) c = Color.white;
                float bar = RoundBox(new Vector2(bp.x * (1 + (bp.y + 40) * -0.0016f), (bp.y - 32) * 0.44f), 34, 20);
                float dot = (bp - new Vector2(0, -92)).magnitude - 32;
                if (Mathf.Min(bar, dot) < 0) c = Palette.Bad;
                c.a = Mathf.Clamp01(0.5f - tile);
                return c;
            }
            Save("Logo", 512, 0, Shade);
        }

        static void Save(string name, int size, float border, Func<Vector2, Color> f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            const int ss = 3;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    float aSum = 0;
                    for (int j = 0; j < ss; j++)
                        for (int i = 0; i < ss; i++)
                        {
                            var c = f(new Vector2(x + (i + 0.5f) / ss - size * 0.5f, y + (j + 0.5f) / ss - size * 0.5f));
                            sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, 0);
                            aSum += c.a;
                        }
                    t.SetPixel(x, y, aSum > 0 ? new Color(sum.r / aSum, sum.g / aSum, sum.b / aSum, aSum / (ss * ss)) : new Color(1, 1, 1, 0));
                }
            string path = Paths.Textures + name + ".png";
            Directory.CreateDirectory(Paths.Textures);
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = Vector4.one * border;
            imp.spritePixelsPerUnit = size;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }
}
