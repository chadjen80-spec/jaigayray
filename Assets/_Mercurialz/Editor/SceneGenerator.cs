using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Mercurialz.EditorTools
{
    /// <summary>Builds the seven scenes from low-poly parts, bakes NavMesh and places gameplay markers.</summary>
    static class SceneGenerator
    {
        static ContentDatabase _db;
        static Transform _root;
        static string _prefix;
        static int _n;
        static LocalizationTable _loc;

        sealed class LocalizationTable : Dictionary<string, string[]>
        {
            public LocalizationTable(string text) => LocalizationManager.Parse(text, this);
            public string Th(string k) => TryGetValue(k, out var v) ? v[1] : k;
        }

        public static void Run()
        {
            _db = Paths.Load<ContentDatabase>(Paths.Data + "ContentDatabase.asset");
            _loc = new LocalizationTable(_db.strings.text);
            Menu(GameManager.SceneBootstrap, MenuSceneController.Kind.Splash, 0);
            Menu(GameManager.SceneMenu, MenuSceneController.Kind.MainMenu, 2.4f);
            Menu(GameManager.SceneCharacter, MenuSceneController.Kind.CharacterSelection, 0);
            Convention(GameManager.SceneTutorial, true);
            Convention(GameManager.SceneConvention, false);
            Menu(GameManager.SceneHq, MenuSceneController.Kind.Headquarters, 0);
            Menu(GameManager.SceneResults, MenuSceneController.Kind.Results, 3.1f);
            EditorBuildSettings.scenes = GameManager.AllScenes.Select(s => new EditorBuildSettingsScene(Paths.Scenes + s + ".unity", true)).ToArray();
        }

        // ---- Shared ----
        static void Begin(string scene)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _prefix = scene.Substring(3);
            _n = 0;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.08f, 1.03f, 0.95f);
            sun.intensity = 1;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(52, 8, 0);
            _root = new GameObject("Environment").transform;
        }

        static Camera Cam(float size, Vector3 focus, Color bg)
        {
            var c = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            c.gameObject.AddComponent<AudioListener>();
            c.orthographic = true; c.orthographicSize = size;
            c.nearClipPlane = 0.1f; c.farClipPlane = 90;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = bg;
            c.allowHDR = false;
            c.transform.rotation = Quaternion.Euler(IsometricCameraController.Pitch, IsometricCameraController.Yaw, 0);
            c.transform.position = focus - c.transform.forward * IsometricCameraController.Distance;
            return c;
        }

        static void End(string scene)
        {
            var s = EditorSceneManager.GetActiveScene();
            System.IO.Directory.CreateDirectory(Paths.Scenes);
            EditorSceneManager.SaveScene(s, Paths.Scenes + scene + ".unity");
        }

        static GameObject Prop(string name, Vector3 pos, float rot, MeshBuilder b, Vector3? collider = null, float height = 0, bool fade = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rot, 0));
            ContentGenerator.AddMesh(go, _prefix + "_" + name + "_" + _n++, b);
            if (collider.HasValue)
            {
                var c = go.AddComponent<BoxCollider>();
                c.size = new Vector3(collider.Value.x, height, collider.Value.z);
                c.center = new Vector3(collider.Value.x == 0 ? 0 : 0, height * 0.5f, collider.Value.y);
                if (fade && height > 1.4f) go.AddComponent<ObstructionFader>();
            }
            GameObjectUtility.SetStaticEditorFlags(go, fade && collider.HasValue ? 0 : StaticEditorFlags.BatchingStatic);
            return go;
        }

        static void Sign(Transform parent, Vector3 local, string key, float size, Color color, float width = 4, float rotY = 0)
        {
            var t = new GameObject("Sign").AddComponent<TextMeshPro>();
            t.transform.SetParent(parent, false);
            t.transform.localPosition = local;
            t.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            t.font = _db.fontBold;
            t.fontFeatures = new List<UnityEngine.TextCore.OTL_FeatureTag> { UnityEngine.TextCore.OTL_FeatureTag.kern, UnityEngine.TextCore.OTL_FeatureTag.mark, UnityEngine.TextCore.OTL_FeatureTag.mkmk };
            t.rectTransform.sizeDelta = new Vector2(width, 1.4f);
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 1; t.fontSizeMax = size;
            t.color = color;
            t.text = _loc.Th(key);
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- Props (front faces -Z) ----
        static void Booth(Vector3 pos, float rot, Color32 color, string sign, int seed, float w = 3.4f)
        {
            var r = new Random(seed);
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.45f, -0.5f), new Vector3(w, 0.9f, 0.9f), color);
            b.Box(new Vector3(0, 0.93f, -0.5f), new Vector3(w + 0.1f, 0.08f, 1f), Palette.White);
            b.Box(new Vector3(0, 1.3f, 1.0f), new Vector3(w, 2.6f, 0.1f), Palette.Shade(color, 0.85f));
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * (w * 0.5f - 0.06f), 1.4f, -0.85f), new Vector3(0.1f, 2.8f, 0.1f), Palette.White);
            int stripes = 6;
            for (int i = 0; i < stripes; i++)
                b.Box(new Vector3(-w * 0.5f + (i + 0.5f) * w / stripes, 2.75f, 0), new Vector3(w / stripes, 0.1f, 2.5f), i % 2 == 0 ? color : Palette.White, Quaternion.Euler(-10, 0, 0));
            b.Box(new Vector3(0, 2.5f, -1.32f), new Vector3(w, 0.56f, 0.08f), Palette.Navy);
            for (int i = 0; i < 6; i++)
            {
                var c = Palette.Of((TraitColor)r.Next(7));
                float x = -w * 0.4f + i * w * 0.16f;
                switch (r.Next(3))
                {
                    case 0: b.Box(new Vector3(x, 1.13f, -0.5f), new Vector3(0.28f, 0.34f, 0.2f), c, Quaternion.Euler(0, r.Next(50) - 25, 0)); break;
                    case 1: b.Sphere(new Vector3(x, 1.15f, -0.5f), Vector3.one * 0.17f, c, 8, 6); b.Sphere(new Vector3(x, 1.38f, -0.5f), Vector3.one * 0.12f, c, 8, 6); break;
                    default: b.Cylinder(new Vector3(x, 0.97f, -0.5f), 0.12f, 0.09f, 0.36f, c, 8); break;
                }
                b.Box(new Vector3(x, 1.85f, 0.93f), new Vector3(0.4f, 0.55f, 0.04f), Palette.Of((TraitColor)r.Next(8)));
            }
            var go = Prop("Booth", pos, rot, b, new Vector3(w, 0.05f, 2.2f), 2.9f);
            Sign(go.transform, new Vector3(0, 2.5f, -1.38f), sign, 4.2f, Color.white, w - 0.2f);
        }

        static void Table(Vector3 pos, float rot, Color32 color, int seed)
        {
            var r = new Random(seed);
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.4f, 0), new Vector3(2.4f, 0.8f, 0.9f), color, null, 0.98f);
            b.Box(new Vector3(0, 0.83f, 0), new Vector3(2.5f, 0.07f, 1f), Palette.White);
            for (int i = 0; i < 4; i++)
            {
                b.Box(new Vector3(-0.85f + i * 0.56f, 1.1f, 0.1f), new Vector3(0.4f, 0.5f, 0.04f), Palette.Of((TraitColor)r.Next(8)), Quaternion.Euler(14, 0, 0));
                b.Box(new Vector3(-0.85f + i * 0.56f, 0.89f, -0.28f), new Vector3(0.3f, 0.03f, 0.2f), Palette.Of((TraitColor)r.Next(8)), Quaternion.Euler(0, r.Next(40) - 20, 0));
            }
            Prop("ArtTable", pos, rot, b, new Vector3(2.5f, 0, 1f), 1.2f);
        }

        static void DiningSet(Vector3 pos, Color32 color)
        {
            var b = new MeshBuilder();
            b.Cylinder(Vector3.zero, 0.3f, 0.08f, 0.1f, Palette.Navy, 10).Cylinder(new Vector3(0, 0.05f, 0), 0.06f, 0.06f, 2.3f, Palette.White, 6);
            b.Cylinder(new Vector3(0, 0.72f, 0), 0.75f, 0.75f, 0.07f, Palette.White, 14);
            for (int i = 0; i < 8; i++) // striped umbrella
            {
                float a0 = i * Mathf.PI / 4, a1 = (i + 1) * Mathf.PI / 4;
                var c = i % 2 == 0 ? color : Palette.White;
                Vector3 P(float a) => new Vector3(Mathf.Cos(a) * 1.3f, 2.05f, Mathf.Sin(a) * 1.3f);
                b.Quad(P(a1), new Vector3(0, 2.6f, 0), new Vector3(0, 2.6f, 0.001f), P(a0), c, c);
            }
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0, i * 120 + 20, 0) * Vector3.forward * 1.15f;
                b.Cylinder(d, 0.2f, 0.24f, 0.42f, color, 8);
            }
            b.Cylinder(new Vector3(0.25f, 0.79f, 0.1f), 0.1f, 0.13f, 0.12f, Palette.Of(TraitColor.Red), 8);
            Prop("Dining", pos, 0, b, new Vector3(1.5f, 0, 1.5f), 2.5f);
        }

        static void Car(Vector3 pos, float rot, Color32 c, bool rescue)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.55f, 0), new Vector3(1.8f, 0.6f, 3.8f), c);
            if (rescue)
            {
                b.Box(new Vector3(0, 1.15f, 0.7f), new Vector3(1.6f, 0.7f, 1.4f), new Color32(0xBF, 0xE6, 0xF5, 255), null, 0.86f);
                b.Box(new Vector3(0, 1.0f, -1f), new Vector3(1.8f, 0.3f, 1.8f), Palette.White);
                b.Box(new Vector3(-0.3f, 1.58f, 0.7f), new Vector3(0.5f, 0.16f, 0.3f), Palette.Glow(Palette.Bad));
                b.Box(new Vector3(0.3f, 1.58f, 0.7f), new Vector3(0.5f, 0.16f, 0.3f), Palette.Glow(Palette.Sky));
                b.Box(new Vector3(0, 0.6f, 0), new Vector3(1.84f, 0.16f, 3.7f), Palette.Yellow);
            }
            else b.Box(new Vector3(0, 1.12f, -0.15f), new Vector3(1.55f, 0.62f, 2.1f), new Color32(0xBF, 0xE6, 0xF5, 255), null, 0.8f);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -1.15f, 1.15f }) b.Cylinder(new Vector3(s * 0.75f, 0.32f, z), 0.32f, 0.32f, 0.24f, Palette.Navy, 12, Quaternion.Euler(0, 0, -s * 90));
                b.Sphere(new Vector3(s * 0.6f, 0.6f, 1.9f), Vector3.one * 0.13f, Palette.Glow(Palette.White), 8, 5);
            }
            Prop(rescue ? "RescueTruck" : "Car", pos, rot, b, new Vector3(1.9f, 0, 3.9f), 1.5f);
        }

        static void Stage(Vector3 pos)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.4f, 0), new Vector3(11, 0.8f, 4.4f), Palette.Navy);
            b.Box(new Vector3(0, 0.82f, 0), new Vector3(11.1f, 0.06f, 4.5f), new Color32(0x6B, 0x3F, 0xC4, 255));
            for (int i = 0; i < 12; i++) b.Sphere(new Vector3(-5.2f + i * 0.945f, 0.72f, -2.25f), Vector3.one * 0.12f, Palette.Glow(i % 2 == 0 ? Palette.Yellow : Palette.White), 6, 5);
            b.Box(new Vector3(0, 2.7f, 2f), new Vector3(10.6f, 3.6f, 0.2f), new Color32(0x2B, 0x1B, 0x5E, 255));
            b.Box(new Vector3(0, 2.8f, 1.86f), new Vector3(6.4f, 2.7f, 0.1f), Palette.Glow(new Color32(0xFF, 0x5F, 0xA8, 255)));
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(new Vector3(s * 5.4f, 2.6f, -1.6f), new Vector3(0.24f, 4.6f, 0.24f), Palette.Muted);
                b.Box(new Vector3(s * 5.4f, 1.5f, -2.0f), new Vector3(0.9f, 1.5f, 0.8f), Palette.Of(TraitColor.Black));
                for (int k = 0; k < 2; k++) b.Cylinder(new Vector3(s * 5.4f, 1.2f + k * 0.6f, -2.38f), 0.26f, 0.26f, 0.05f, Palette.Muted, 12, Quaternion.Euler(-90, 0, 0));
                b.Box(new Vector3(s * 4.2f, 2.8f, 1.85f), new Vector3(1.4f, 2.7f, 0.1f), Palette.Glow(Palette.Sky));
            }
            b.Box(new Vector3(0, 4.85f, -1.6f), new Vector3(11.1f, 0.24f, 0.24f), Palette.Muted);
            for (int i = 0; i < 6; i++) b.Cylinder(new Vector3(-4.4f + i * 1.76f, 4.4f, -1.6f), 0.24f, 0.13f, 0.4f, Palette.Glow(Palette.Of((TraitColor)i)), 8);
            b.Cylinder(new Vector3(1.6f, 0.84f, -0.8f), 0.2f, 0.05f, 0.06f, Palette.Muted, 8).Cylinder(new Vector3(1.6f, 0.84f, -0.8f), 0.03f, 0.03f, 1.1f, Palette.Muted, 6).Sphere(new Vector3(1.6f, 1.98f, -0.8f), Vector3.one * 0.1f, Palette.Navy, 8, 6);
            var go = Prop("Stage", pos, 0, b, new Vector3(11.2f, 0, 4.6f), 4.9f);
            Sign(go.transform, new Vector3(0, 2.85f, 1.78f), "sign.stage", 13, Color.white, 6.2f);
        }

        static void Backdrop(Vector3 pos, float rot, Color32 c, string sign)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 1.5f, 0.6f), new Vector3(3.4f, 3f, 0.1f), c);
            b.Box(new Vector3(0, 0.03f, -0.4f), new Vector3(3.4f, 0.05f, 2f), Palette.Shade(c, 1.1f));
            for (int i = 0; i < 7; i++) b.Sphere(new Vector3(-1.4f + i * 0.46f, 1.0f + (i * 37 % 10) * 0.14f, 0.52f), Vector3.one * (0.1f + (i % 3) * 0.05f), Palette.Glow(Palette.White), 8, 5);
            foreach (int s in new[] { -1, 1 })
            {
                b.Cylinder(new Vector3(s * 1.95f, 0, -0.9f), 0.05f, 0.03f, 2.1f, Palette.Navy, 6);
                b.Box(new Vector3(s * 1.9f, 2.2f, -0.85f), new Vector3(0.7f, 0.55f, 0.14f), Palette.Glow(Palette.White), Quaternion.Euler(-14, s * 40, 0));
            }
            var go = Prop("Backdrop", pos, rot, b, new Vector3(3.5f, 0.6f, 0.3f), 3f);
            Sign(go.transform, new Vector3(0, 2.55f, 0.53f), sign, 4.4f, Color.white, 3.1f);
        }

        static void GamingRow(Vector3 pos, float rot, int seed)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.72f, 0), new Vector3(5, 0.1f, 1.1f), Palette.Navy);
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 2.4f, 0.35f, 0), new Vector3(0.12f, 0.7f, 1f), Palette.Muted);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.85f + i * 1.23f;
                b.Box(new Vector3(x, 1.2f, 0.2f), new Vector3(0.95f, 0.6f, 0.08f), Palette.Of(TraitColor.Black));
                b.Box(new Vector3(x, 1.2f, 0.15f), new Vector3(0.85f, 0.5f, 0.04f), Palette.Glow(Palette.Of((TraitColor)((seed + i * 3) % 7))));
                b.Box(new Vector3(x, 0.8f, -0.25f), new Vector3(0.6f, 0.05f, 0.2f), Palette.Glow(Palette.Of((TraitColor)((seed + i) % 7))));
                b.Box(new Vector3(x, 0.45f, -0.95f), new Vector3(0.55f, 0.12f, 0.55f), Palette.Bad);
                b.Box(new Vector3(x, 0.85f, -1.2f), new Vector3(0.55f, 0.8f, 0.1f), Palette.Bad, Quaternion.Euler(-8, 0, 0));
                b.Cylinder(new Vector3(x, 0, -0.95f), 0.22f, 0.05f, 0.42f, Palette.Navy, 6);
            }
            Prop("GamingRow", pos, rot, b, new Vector3(5.1f, -0.35f, 2f), 1.5f);
        }

        static void BigScreen(Vector3 pos, float rot, string sign)
        {
            var b = new MeshBuilder();
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 2.4f, 1.2f, 0), new Vector3(0.2f, 2.4f, 0.2f), Palette.Navy);
            b.Box(new Vector3(0, 2.7f, 0), new Vector3(6, 2.6f, 0.24f), Palette.Of(TraitColor.Black));
            b.Box(new Vector3(0, 2.7f, -0.12f), new Vector3(5.7f, 2.3f, 0.06f), Palette.Glow(new Color32(0x1E, 0x7E, 0xF0, 255)));
            b.Box(new Vector3(-1.6f, 2.2f, -0.16f), new Vector3(1.9f, 0.3f, 0.04f), Palette.Glow(Palette.Yellow));
            b.Box(new Vector3(1.6f, 2.2f, -0.16f), new Vector3(1.9f, 0.3f, 0.04f), Palette.Glow(Palette.Bad));
            var go = Prop("BigScreen", pos, rot, b, new Vector3(6, 0, 0.5f), 4f);
            Sign(go.transform, new Vector3(0, 3.05f, -0.2f), sign, 7, Color.white, 5.4f);
        }

        static void Desk(Vector3 pos, float rot, string sign, float w)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.5f, 0), new Vector3(w, 1f, 0.9f), Palette.Orange);
            b.Box(new Vector3(0, 1.03f, 0), new Vector3(w + 0.2f, 0.08f, 1.1f), Palette.White);
            b.Box(new Vector3(0, 0.55f, -0.46f), new Vector3(w * 0.94f, 0.56f, 0.04f), Palette.Navy);
            for (int i = 0; i < (int)w; i += 2) b.Box(new Vector3(-w * 0.5f + 0.9f + i, 1.3f, 0.1f), new Vector3(0.6f, 0.42f, 0.06f), Palette.Navy, Quaternion.Euler(-10, 180, 0));
            var go = Prop("Desk", pos, rot, b, new Vector3(w + 0.2f, 0, 1.1f), 1.3f);
            Sign(go.transform, new Vector3(0, 0.55f, -0.5f), sign, 4, Color.white, w * 0.9f);
        }

        static void Arch(Vector3 pos, float rot, string sign, float w, Color32 c)
        {
            var b = new MeshBuilder();
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(new Vector3(s * w * 0.5f, 1.8f, 0), new Vector3(0.6f, 3.6f, 0.6f), c);
                b.Box(new Vector3(s * w * 0.5f, 0.2f, 0), new Vector3(0.9f, 0.4f, 0.9f), Palette.Navy);
                b.Sphere(new Vector3(s * w * 0.5f, 4.6f, 0), Vector3.one * 0.36f, Palette.Yellow, 10, 7);
            }
            b.Box(new Vector3(0, 3.8f, 0), new Vector3(w + 1, 1.0f, 0.5f), Palette.Navy);
            b.Box(new Vector3(0, 3.8f, -0.02f), new Vector3(w + 0.7f, 0.8f, 0.52f), c);
            var go = Prop("Arch", pos, rot, b);
            Sign(go.transform, new Vector3(0, 3.8f, -0.32f), sign, 7, Color.white, w);
            foreach (int s in new[] { -1, 1 })
            {
                var c0 = go.AddComponent<BoxCollider>();
                c0.center = new Vector3(s * w * 0.5f, 1.8f, 0); c0.size = new Vector3(0.9f, 3.6f, 0.9f);
            }
            go.AddComponent<ObstructionFader>();
        }

        static void Hut(Vector3 pos, float rot, string sign)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 1.4f, 0.6f), new Vector3(6, 2.8f, 3.4f), Palette.White);
            b.Box(new Vector3(0, 0.3f, 0.6f), new Vector3(6.06f, 0.5f, 3.46f), Palette.Orange);
            b.Box(new Vector3(0, 2.95f, 0.4f), new Vector3(6.6f, 0.3f, 4.2f), Palette.Navy);
            b.Box(new Vector3(-1.6f, 1.6f, -1.12f), new Vector3(1.8f, 1.1f, 0.08f), Palette.Glow(new Color32(0xBF, 0xF4, 0xFF, 255)));
            b.Box(new Vector3(1.6f, 1.1f, -1.12f), new Vector3(1.2f, 2.2f, 0.08f), Palette.Navy);
            b.Box(new Vector3(0, 3.55f, -1.4f), new Vector3(5.4f, 0.95f, 0.16f), Palette.Orange);
            foreach (int s in new[] { -1, 1 }) b.Cylinder(new Vector3(s * 2.8f, 3.1f, -1.2f), 0.2f, 0.17f, 0.36f, Palette.Glow(s < 0 ? Palette.Bad : Palette.Sky), 8);
            var go = Prop("SecurityHut", pos, rot, b, new Vector3(6.1f, 0.6f, 3.6f), 4f);
            Sign(go.transform, new Vector3(0, 3.55f, -1.5f), sign, 6, Color.white, 5.2f);
        }

        static void Small(string kind, Vector3 pos, float rot = 0, int seed = 0)
        {
            var b = new MeshBuilder();
            Vector3? col = null;
            float h = 1;
            switch (kind)
            {
                case "Plant":
                    b.Cylinder(Vector3.zero, 0.24f, 0.32f, 0.45f, Palette.White, 8);
                    b.Sphere(new Vector3(0, 0.85f, 0), new Vector3(0.45f, 0.5f, 0.45f), new Color32(0x3C, 0xB4, 0x5F, 255), 8, 6).Sphere(new Vector3(0.18f, 1.2f, 0.1f), Vector3.one * 0.3f, new Color32(0x55, 0xCC, 0x74, 255), 8, 6);
                    col = new Vector3(0.6f, 0, 0.6f);
                    break;
                case "Cone":
                    b.Box(new Vector3(0, 0.04f, 0), new Vector3(0.5f, 0.08f, 0.5f), Palette.Orange).Cylinder(new Vector3(0, 0.06f, 0), 0.2f, 0.04f, 0.6f, Palette.Orange, 8).Cylinder(new Vector3(0, 0.26f, 0), 0.146f, 0.106f, 0.14f, Palette.White, 8);
                    break;
                case "Balloons":
                    for (int i = 0; i < 5; i++)
                    {
                        var p = new Vector3(Mathf.Cos(i * 1.3f) * 0.35f, 2.4f + i % 3 * 0.35f, Mathf.Sin(i * 1.3f) * 0.35f);
                        b.Sphere(p, new Vector3(0.25f, 0.31f, 0.25f), Palette.Of((TraitColor)((i + seed) % 7)), 8, 6);
                        b.Quad(p + new Vector3(-0.01f, -0.3f, 0), p + new Vector3(0.01f, -0.3f, 0), new Vector3(0.01f, 0.2f, 0), new Vector3(-0.01f, 0.2f, 0), Palette.White, Palette.White);
                    }
                    b.Box(new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.24f, 0.3f), Palette.Navy);
                    break;
                case "Rope":
                    for (int i = 0; i < 4; i++) b.Cylinder(new Vector3(i * 1.2f - 1.8f, 0, 0), 0.16f, 0.05f, 0.08f, Palette.Yellow, 8).Cylinder(new Vector3(i * 1.2f - 1.8f, 0, 0), 0.04f, 0.04f, 0.95f, Palette.Yellow, 6).Sphere(new Vector3(i * 1.2f - 1.8f, 1, 0), Vector3.one * 0.09f, Palette.Yellow, 6, 5);
                    for (int i = 0; i < 3; i++) b.Box(new Vector3(i * 1.2f - 1.2f, 0.8f, 0), new Vector3(1.2f, 0.09f, 0.05f), Palette.Bad);
                    col = new Vector3(3.8f, 0, 0.25f);
                    break;
                case "Chairs":
                    for (int i = 0; i < 5; i++)
                    {
                        b.Box(new Vector3(i * 0.9f - 1.8f, 0.4f, 0), new Vector3(0.6f, 0.1f, 0.6f), Palette.Sky).Box(new Vector3(i * 0.9f - 1.8f, 0.75f, -0.28f), new Vector3(0.6f, 0.65f, 0.08f), Palette.Sky);
                        b.Box(new Vector3(i * 0.9f - 1.8f, 0.18f, 0), new Vector3(0.45f, 0.36f, 0.45f), Palette.Muted);
                    }
                    col = new Vector3(4.4f, 0, 0.7f);
                    break;
                case "Standee":
                    b.Box(new Vector3(0, 0.05f, 0), new Vector3(1f, 0.1f, 0.6f), Palette.Navy).Box(new Vector3(0, 1.15f, 0), new Vector3(0.95f, 2.1f, 0.07f), Palette.Of((TraitColor)(seed % 7)));
                    b.Sphere(new Vector3(0, 1.62f, -0.03f), new Vector3(0.3f, 0.3f, 0.05f), Palette.Skin(seed), 10, 6).Sphere(new Vector3(0, 1.75f, -0.02f), new Vector3(0.34f, 0.24f, 0.05f), Palette.Of((TraitColor)((seed + 3) % 7)), 10, 6);
                    b.Box(new Vector3(0, 0.95f, -0.04f), new Vector3(0.5f, 0.85f, 0.04f), Palette.White, null, 0.6f);
                    col = new Vector3(1, 0, 0.5f); h = 2.2f;
                    break;
            }
            Prop(kind, pos, rot, b, col, h);
        }

        static ShortcutDoor Door(Vector3 pos, float rot)
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 1.25f, -0.1f), new Vector3(1.9f, 2.5f, 0.3f), Palette.Navy);
            b.Box(new Vector3(0, 1.1f, 0.06f), new Vector3(1.4f, 2.1f, 0.1f), new Color32(0x3C, 0xB4, 0x9F, 255));
            b.Box(new Vector3(0, 1.1f, 0.12f), new Vector3(0.05f, 2f, 0.03f), Palette.Navy);
            b.Box(new Vector3(0, 2.72f, 0.05f), new Vector3(1.5f, 0.42f, 0.16f), Palette.Glow(Palette.Good));
            var go = Prop("ShortcutDoor", pos, rot, b, new Vector3(1.9f, -0.1f, 0.4f), 2.6f, false);
            Sign(go.transform, new Vector3(0, 2.72f, 0.15f), "sign.staff", 3, Color.white, 1.4f, 180);
            var it = go.AddComponent<Interactable>();
            it.range = 2.1f;
            var d = go.AddComponent<ShortcutDoor>();
            d.glow = go.GetComponent<MeshRenderer>();
            return d;
        }

        // ---- Zones ----
        static readonly Color32[] Carpet =
        {
            new Color32(0xFF, 0xC9, 0x8A, 255), new Color32(0xB4, 0xBE, 0xCC, 255), new Color32(0xFF, 0xDD, 0x7A, 255),
            new Color32(0xF7, 0xB2, 0xC4, 255), new Color32(0xB9, 0xDC, 0xF6, 255), new Color32(0xF9, 0xCF, 0xA0, 255),
            new Color32(0xCF, 0xC2, 0xF2, 255), new Color32(0xE3, 0xB5, 0xEE, 255), new Color32(0xA9, 0xE4, 0xD3, 255)
        };

        static ZoneMarker Zone(ZoneId id, Vector3 c)
        {
            switch (id)
            {
                case ZoneId.Registration:
                    Arch(c + new Vector3(0, 0, -7f), 0, "sign.entrance", 7, Palette.Orange);
                    Desk(c + new Vector3(-4.5f, 0, 5), 0, "sign.register", 5); Desk(c + new Vector3(4.2f, 0, 5), 0, "sign.info", 5);
                    Small("Rope", c + new Vector3(-5.5f, 0, 1.2f)); Small("Rope", c + new Vector3(5f, 0, 1.2f));
                    Small("Balloons", c + new Vector3(-5.2f, 0, -7), 0, 1); Small("Balloons", c + new Vector3(5.2f, 0, -7), 0, 4);
                    Small("Standee", c + new Vector3(7.6f, 0, -3), 90, 2); Small("Plant", c + new Vector3(0, 0, 6.5f));
                    break;
                case ZoneId.Parking:
                    var cols = new[] { TraitColor.Red, TraitColor.Blue, TraitColor.White, TraitColor.Green, TraitColor.Yellow, TraitColor.Purple };
                    for (int i = 0; i < 6; i++) Car(c + new Vector3(-6 + i % 3 * 5f, 0, i < 3 ? 4.6f : -4.6f), i % 2 * 180, Palette.Of(cols[i]), false);
                    for (int i = 0; i < 5; i++) Small("Cone", c + new Vector3(-7 + i * 3.4f, 0, 0.6f));
                    break;
                case ZoneId.Security:
                    Hut(c + new Vector3(-1, 0, 5.2f), 0, "sign.hq");
                    Car(c + new Vector3(6, 0, -1), 200, Palette.Orange, true);
                    Desk(c + new Vector3(-5, 0, -3), 0, "sign.help", 4); Small("Standee", c + new Vector3(2, 0, -5), 0, 0);
                    Small("Cone", c + new Vector3(3.6f, 0, 1.8f)); Small("Cone", c + new Vector3(3.8f, 0, -4)); Small("Plant", c + new Vector3(-7.6f, 0, 3));
                    break;
                case ZoneId.Merch:
                    for (int i = 0; i < 6; i++) Booth(c + new Vector3(-6 + i % 3 * 6f, 0, i < 3 ? 5.6f : -2.4f), 0, Palette.Of((TraitColor)(i % 7)), "sign.merch" + (1 + i), 10 + i);
                    Small("Standee", c + new Vector3(-3, 0, 1.6f), 0, 5); Small("Balloons", c + new Vector3(3, 0, 1.6f), 0, 2);
                    break;
                case ZoneId.ArtistAlley:
                    for (int i = 0; i < 9; i++) Table(c + new Vector3(-5.6f + i % 3 * 5.6f, 0, 5.4f - i / 3 * 5.2f), 0, Palette.Of((TraitColor)((i * 2 + 1) % 7)), 40 + i);
                    Arch(c + new Vector3(0, 0, 8.2f), 0, "sign.artist", 6, new Color32(0x2F, 0x86, 0xF0, 255));
                    break;
                case ZoneId.FoodCourt:
                    for (int i = 0; i < 3; i++) Booth(c + new Vector3(-5.6f + i * 5.6f, 0, 6.6f), 0, Palette.Of(new[] { TraitColor.Red, TraitColor.Green, TraitColor.Orange }[i]), "sign.food" + (1 + i), 60 + i, 4.2f);
                    for (int i = 0; i < 6; i++) DiningSet(c + new Vector3(-5.4f + i % 3 * 5.4f, 0, i < 3 ? 1.2f : -4.2f), Palette.Of(new[] { TraitColor.Orange, TraitColor.Green, TraitColor.Red }[i % 3]));
                    break;
                case ZoneId.Photo:
                    Backdrop(c + new Vector3(-5.4f, 0, 6.4f), 0, Palette.Of(TraitColor.Pink), "sign.photo1"); Backdrop(c + new Vector3(0.2f, 0, 6.4f), 0, Palette.Of(TraitColor.Blue), "sign.photo2");
                    Backdrop(c + new Vector3(5.8f, 0, 6.4f), 0, Palette.Of(TraitColor.Purple), "sign.photo3"); Backdrop(c + new Vector3(7.4f, 0, -1.6f), 90, Palette.Of(TraitColor.Green), "sign.photo4");
                    Small("Rope", c + new Vector3(-3, 0, 1.2f)); Small("Plant", c + new Vector3(-7.8f, 0, 0)); Small("Plant", c + new Vector3(-7.8f, 0, -5)); Small("Balloons", c + new Vector3(2.4f, 0, -4.4f), 0, 3);
                    break;
                case ZoneId.Stage:
                    Stage(c + new Vector3(0, 0, 5.8f));
                    for (int i = 0; i < 6; i++) Small("Chairs", c + new Vector3(i % 2 == 0 ? -3.4f : 3.4f, 0, 0.6f - i / 2 * 2.4f), 0);
                    break;
                case ZoneId.Gaming:
                    BigScreen(c + new Vector3(0, 0, 7.6f), 0, "sign.gaming");
                    GamingRow(c + new Vector3(-3.6f, 0, 3), 0, 1); GamingRow(c + new Vector3(3.6f, 0, 3), 0, 4);
                    GamingRow(c + new Vector3(-3.6f, 0, -3.4f), 0, 2); GamingRow(c + new Vector3(3.6f, 0, -3.4f), 0, 5);
                    Small("Standee", c + new Vector3(8, 0, 0), 90, 6);
                    break;
            }
            var z = new GameObject("Zone_" + id).AddComponent<ZoneMarker>();
            z.transform.position = c;
            z.id = id; z.size = new Vector2(18, 18); z.color = Carpet[(int)id];
            return z;
        }

        static void Floor(Rect r, List<ZoneMarker> zones)
        {
            var b = new MeshBuilder();
            void Slab(float x0, float z0, float x1, float z1, float y, Color32 c) =>
                b.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), c, c);
            Slab(r.xMin, r.yMin, r.xMax, r.yMax, -0.04f, new Color32(0xE9, 0xE6, 0xF0, 255));
            for (float x = r.xMin; x < r.xMax - 1; x += 4)
                for (float z = r.yMin; z < r.yMax - 1; z += 4)
                    if ((Mathf.RoundToInt((x - r.xMin) / 4) + Mathf.RoundToInt((z - r.yMin) / 4)) % 2 == 0) Slab(x, z, Mathf.Min(x + 4, r.xMax), Mathf.Min(z + 4, r.yMax), -0.03f, new Color32(0xDE, 0xDA, 0xE8, 255));
            foreach (var m in zones)
            {
                var c = m.transform.position;
                var col = (Color32)m.color;
                Slab(c.x - 9, c.z - 9, c.x + 9, c.z + 9, -0.02f, Palette.White);
                Slab(c.x - 8.75f, c.z - 8.75f, c.x + 8.75f, c.z + 8.75f, -0.01f, col);
                if (m.id == ZoneId.Parking) for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Slab(c.x - 8.5f + i * 5, c.z + s * 4.6f - 2.4f, c.x - 8.35f + i * 5, c.z + s * 4.6f + 2.4f, 0, Palette.White);
            }
            var go = Prop("Floor", Vector3.zero, 0, b);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(r.center.x, -0.5f, r.center.y); bc.size = new Vector3(r.width, 1, r.height);

            // Tall back walls (away from the camera), knee-high front walls.
            void Wall(Vector3 p, Vector3 size, bool tall)
            {
                var w = new MeshBuilder();
                w.Box(new Vector3(0, size.y * 0.5f, 0), size, tall ? new Color32(0xC9, 0xD6, 0xEE, 255) : Palette.White);
                w.Box(new Vector3(0, 0.25f, 0), new Vector3(size.x + 0.06f, 0.5f, size.z + 0.06f), Palette.Orange);
                if (tall)
                {
                    float len = Mathf.Max(size.x, size.z);
                    for (float t = -len * 0.5f + 3; t < len * 0.5f - 2; t += 5)
                    {
                        var at = size.x > size.z ? new Vector3(t, size.y - 1.1f, -0.3f) : new Vector3(-0.3f, size.y - 1.1f, t);
                        var sz = size.x > size.z ? new Vector3(2.4f, 1.3f, 0.06f) : new Vector3(0.06f, 1.3f, 2.4f);
                        w.Box(at, sz, Palette.Of((TraitColor)(Mathf.Abs(Mathf.RoundToInt(t)) % 7)));
                    }
                }
                Prop("Wall", p, 0, w);
                var c = new GameObject("WallCollider").AddComponent<BoxCollider>();
                c.transform.SetParent(_root, false);
                c.transform.position = p + Vector3.up * 1.5f;
                c.size = new Vector3(size.x, 3, size.z);
            }
            Wall(new Vector3(r.center.x, 0, r.yMax + 0.2f), new Vector3(r.width, 4.4f, 0.4f), true);
            Wall(new Vector3(r.xMax + 0.2f, 0, r.center.y), new Vector3(0.4f, 4.4f, r.height), true);
            Wall(new Vector3(r.center.x, 0, r.yMin - 0.2f), new Vector3(r.width, 0.8f, 0.4f), false);
            Wall(new Vector3(r.xMin - 0.2f, 0, r.center.y), new Vector3(0.4f, 0.8f, r.height), false);
        }

        static Transform Mark(Transform parent, string name, Vector3 p, float rot = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(p, Quaternion.Euler(0, rot, 0));
            return t;
        }

        static void PlacePoints(ZoneMarker z)
        {
            var open = new List<Vector3>();
            var near = new List<Vector3>();
            for (float x = -7.6f; x <= 7.7f; x += 1.9f)
                for (float y = -7.6f; y <= 7.7f; y += 1.9f)
                {
                    var p = z.transform.position + new Vector3(x, 0, y);
                    if (!NavMesh.SamplePosition(p, out var hit, 0.6f, NavMesh.AllAreas) || hit.position.y > 0.3f) continue;
                    if (!NavMesh.FindClosestEdge(hit.position, out var edge, NavMesh.AllAreas)) continue;
                    if (edge.distance > 0.45f) open.Add(hit.position);
                    if (edge.distance < 0.9f && edge.distance > 0.12f) near.Add(hit.position);
                }
            var r = new Random((int)z.id + 5);
            var pts = open.OrderBy(_ => r.Next()).Take(14).ToList();
            var evs = new List<Vector3>();
            foreach (var p in near.Concat(open).OrderBy(_ => r.Next()))
                if (evs.Count < 8 && evs.All(e => Vector3.Distance(e, p) > 3f)) evs.Add(p);
            if (pts.Count < 6 || evs.Count < 4) throw new Exception("[Mercurialz] Zone " + z.id + " has too few points: " + pts.Count + "/" + evs.Count);
            z.points = pts.Select((p, i) => Mark(z.transform, "Point" + i, p)).ToArray();
            z.evidencePoints = evs.Select((p, i) => Mark(z.transform, "Evidence" + i, p)).ToArray();
        }

        static void Convention(string scene, bool tutorial)
        {
            Begin(scene);
            var zones = new List<ZoneMarker>();
            Rect r;
            if (tutorial)
            {
                r = new Rect(-23, -11, 46, 22);
                zones.Add(Zone(ZoneId.Registration, new Vector3(-11, 0, 0)));
                zones.Add(Zone(ZoneId.Merch, new Vector3(11, 0, 0)));
            }
            else
            {
                r = new Rect(-33, -33, 66, 66);
                ZoneId[] grid = { ZoneId.Parking, ZoneId.Registration, ZoneId.Security, ZoneId.Merch, ZoneId.ArtistAlley, ZoneId.FoodCourt, ZoneId.Photo, ZoneId.Stage, ZoneId.Gaming };
                for (int i = 0; i < 9; i++) zones.Add(Zone(grid[i], new Vector3(-22 + i % 3 * 22, 0, -22 + i / 3 * 22)));
            }
            Floor(r, zones);

            var map = new GameObject("WorldMap").AddComponent<WorldMap>();
            map.bounds = r;
            map.zones = zones.OrderBy(z => (int)z.id).ToArray();
            foreach (var z in zones) z.transform.SetParent(map.transform, true);
            map.playerSpawn = Mark(map.transform, "PlayerSpawn", tutorial ? new Vector3(-15, 0, -4) : new Vector3(0, 0, -24), tutorial ? 60 : 0);
            map.officerPost = Mark(map.transform, "OfficerPost", tutorial ? new Vector3(0, 0, 8) : new Vector3(20, 0, -22));

            if (!tutorial)
            {
                var d = new[]
                {
                    Door(new Vector3(-12, 0, 32.4f), 180), Door(new Vector3(32.4f, 0, -11), -90),
                    Door(new Vector3(32.4f, 0, 11), -90), Door(new Vector3(-11, 0, -32.4f), 0),
                    Door(new Vector3(11, 0, 32.4f), 180), Door(new Vector3(-32.4f, 0, -11), 90)
                };
                for (int i = 0; i < d.Length; i += 2) { d[i].linked = d[i + 1]; d[i + 1].linked = d[i]; }
                map.doors = d;
                CartPath Path(params Vector3[] p) => new CartPath { points = p.Select((v, i) => Mark(map.transform, "Cart" + i, v)).ToArray() };
                map.cartPaths = new[]
                {
                    Path(new Vector3(-11, 0, -11), new Vector3(-11, 0, 11), new Vector3(11, 0, 11), new Vector3(11, 0, -11)),
                    Path(new Vector3(11, 0, 29), new Vector3(11, 0, -29)),
                    Path(new Vector3(-29, 0, 11), new Vector3(29, 0, 11))
                };
                map.blockPoints = new[]
                {
                    Mark(map.transform, "Block", new Vector3(-11, 0, 4), 0), Mark(map.transform, "Block", new Vector3(11, 0, -4), 0), Mark(map.transform, "Block", new Vector3(11, 0, 20), 0),
                    Mark(map.transform, "Block", new Vector3(-11, 0, -20), 0), Mark(map.transform, "Block", new Vector3(4, 0, 11), 90), Mark(map.transform, "Block", new Vector3(-4, 0, -11), 90),
                    Mark(map.transform, "Block", new Vector3(20, 0, -11), 90), Mark(map.transform, "Block", new Vector3(-20, 0, 11), 90)
                };
            }

            var surface = map.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.minRegionArea = 60; // drops unreachable booth roofs
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(Paths.Scenes + scene + "_NavMesh.asset");
            System.IO.Directory.CreateDirectory(Paths.Scenes);
            AssetDatabase.CreateAsset(surface.navMeshData, Paths.Scenes + scene + "_NavMesh.asset");
            foreach (var z in zones) PlacePoints(z);

            var cam = Cam(8.5f, map.playerSpawn.position, new Color32(0x9F, 0xD8, 0xF5, 255));
            var rig = cam.gameObject.AddComponent<IsometricCameraController>();
            var m = new GameObject("IncidentManager").AddComponent<IncidentManager>();
            var so = new SerializedObject(m);
            so.FindProperty("map").objectReferenceValue = map;
            so.FindProperty("cameraRig").objectReferenceValue = rig;
            so.ApplyModifiedPropertiesWithoutUndo();
            End(scene);
        }

        // ---- Menu stages ----
        static void Menu(string scene, MenuSceneController.Kind kind, float heroOffset)
        {
            Begin(scene);
            bool bare = kind == MenuSceneController.Kind.Splash;
            var cam = Cam(kind == MenuSceneController.Kind.Headquarters ? 5.2f : 3.6f, new Vector3(0, 1.1f, 0), bare ? (Color)(Color32)Palette.Navy : (Color)new Color32(0x9F, 0xD8, 0xF5, 255));
            var ctl = new GameObject("MenuScene").AddComponent<MenuSceneController>();
            ctl.kind = kind;
            if (!bare)
            {
                var right = cam.transform.right;
                var depth = new Vector3(1, 0, 1).normalized;
                var b = new MeshBuilder();
                b.Quad(new Vector3(-40, -0.02f, -40), new Vector3(-40, -0.02f, 40), new Vector3(40, -0.02f, 40), new Vector3(40, -0.02f, -40), new Color32(0xF3, 0xEC, 0xF7, 255), new Color32(0xF3, 0xEC, 0xF7, 255));
                for (int x = -10; x < 10; x++) for (int z = -10; z < 10; z++) if ((x + z) % 2 == 0)
                    b.Quad(new Vector3(x * 2, -0.01f, z * 2), new Vector3(x * 2, -0.01f, z * 2 + 2), new Vector3(x * 2 + 2, -0.01f, z * 2 + 2), new Vector3(x * 2 + 2, -0.01f, z * 2), new Color32(0xE4, 0xDC, 0xEE, 255), new Color32(0xE4, 0xDC, 0xEE, 255));
                var at = right * heroOffset;
                b.Disc(at + Vector3.up * 0.02f, 1.5f, Palette.Orange, 32).Disc(at + Vector3.up * 0.03f, 1.3f, Palette.Yellow, 32);
                Prop("Ground", Vector3.zero, 0, b).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                ctl.hero = Actor("Hero", at + Vector3.up * 0.03f, 225, new CharacterLook { outfit = Outfit.RescueVest, skin = 1, hairStyle = 1, hair = TraitColor.Orange, bottom = TraitColor.Black }, kind == MenuSceneController.Kind.MainMenu ? 1.55f : 1.35f);

                if (kind == MenuSceneController.Kind.Headquarters)
                {
                    Hut(depth * 6.5f - right * 1.5f, 45, "sign.hq");
                    Car(depth * 4.5f + right * 6.2f, 240, Palette.Orange, true);
                    Small("Plant", right * -3.6f + depth * 2.6f); Small("Cone", right * 3f + depth * 2.2f); Small("Cone", right * 3.8f + depth * 1.2f);
                    Actor("Officer", right * 2.3f + depth * 1.6f, 235, new CharacterLook { outfit = Outfit.Officer, skin = 1, bottom = TraitColor.Black }, 1.1f);
                }
                else
                {
                    var rr = new Random(91);
                    for (int i = 0; i < 4; i++) Booth(depth * (6.4f + i % 2 * 0.5f) + right * (-7.5f + i * 4.9f), 45, Palette.Of((TraitColor)((i * 2 + 1) % 7)), "sign.merch" + (1 + i), 80 + i);
                    int crowd = kind == MenuSceneController.Kind.MainMenu ? 5 : 4;
                    for (int i = 0; i < crowd; i++)
                    {
                        var p = depth * (2.6f + i % 2 * 1.1f) + right * (kind == MenuSceneController.Kind.MainMenu ? 0.2f + i * 1.35f : -4.6f + i * 3f);
                        Actor("Cosplayer" + i, p, 225 + rr.Next(-30, 30), CharacterLook.Random(rr), 1.1f);
                    }
                }
            }
            End(scene);
        }

        static CharacterVisual Actor(string name, Vector3 p, float rot, CharacterLook look, float scale)
        {
            var v = new GameObject(name).AddComponent<CharacterVisual>();
            v.transform.SetPositionAndRotation(p, Quaternion.Euler(0, rot, 0));
            v.transform.localScale = Vector3.one * scale;
            var so = new SerializedObject(v);
            so.FindProperty("material").objectReferenceValue = _db.toonMaterial;
            so.FindProperty("buildOnAwake").boolValue = true;
            var l = so.FindProperty("look");
            l.FindPropertyRelative("skin").intValue = look.skin;
            l.FindPropertyRelative("hairStyle").intValue = look.hairStyle;
            l.FindPropertyRelative("hair").intValue = (int)look.hair;
            l.FindPropertyRelative("top").intValue = (int)look.top;
            l.FindPropertyRelative("bottom").intValue = (int)look.bottom;
            l.FindPropertyRelative("accessory").intValue = (int)look.accessory;
            l.FindPropertyRelative("outfit").intValue = (int)look.outfit;
            so.ApplyModifiedPropertiesWithoutUndo();
            return v;
        }
    }
}
