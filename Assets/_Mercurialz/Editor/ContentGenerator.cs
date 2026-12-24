using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TextCore.LowLevel;

namespace Mercurialz.EditorTools
{
    /// <summary>Creates textures, fonts, audio, meshes, prefabs and data assets. Safe to run again.</summary>
    static class ContentGenerator
    {
        static Material _toon, _particle;

        public static void Run()
        {
            TextureGenerator.Run();
            _toon = Mat("Toon", "Mercurialz/ToonVertexColor");
            _toon.enableInstancing = true;
            _particle = Mat("Particle", "Mercurialz/ParticleUnlit");
            _particle.mainTexture = Paths.Load<Texture2D>(Paths.Textures + "Circle.png");

            var db = ScriptableObject.CreateInstance<ContentDatabase>();
            db.toonMaterial = _toon;
            db.strings = Paths.Load<TextAsset>(Paths.Root + "Localization/strings.txt");
            db.font = Font("Kanit-Regular");
            db.fontBold = Font("Kanit-Bold");
            db.roundedSprite = Spr("Rounded"); db.circleSprite = Spr("Circle"); db.ringSprite = Spr("Ring");
            db.arrowSprite = Spr("Arrow"); db.haloSprite = Spr("Halo"); db.logoSprite = Spr("Logo");
            db.audio = AudioSynth.Generate();
            Prefabs(db);
            GameData.Fill(db);
            db = Paths.Save(db, Paths.Data + "ContentDatabase.asset");
            Services(db);
            SetIcon();
            AssetDatabase.SaveAssets();
        }

        static Material Mat(string name, string shader)
        {
            var s = Shader.Find(shader);
            if (s == null) throw new System.Exception("[Mercurialz] Shader missing: " + shader);
            string path = Paths.Materials + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s;
            return m;
        }

        static Sprite Spr(string n) => Paths.Load<Sprite>(Paths.Textures + n + ".png");

        // ---- Fonts ----
        static TMP_FontAsset Font(string name)
        {
            string path = Paths.Fonts + name + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;
            Directory.CreateDirectory(Paths.Fonts);
            var font = Paths.Load<Font>(Paths.Root + "ThirdParty/Kanit/" + name + ".ttf");
            var fa = TMP_FontAsset.CreateFontAsset(font, 60, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = name + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            foreach (var t in fa.atlasTextures) { t.name = name + " Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
            var chars = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) chars.Append(c);
            for (char c = '\u0E01'; c <= '\u0E3A'; c++) chars.Append(c);
            for (char c = '\u0E3F'; c <= '\u0E5B'; c++) chars.Append(c);
            chars.Append("\u2013\u2014\u2018\u2019\u201C\u201D\u2026\u00D7\u00A0");
            fa.TryAddCharacters(chars.ToString(), out string missing, true);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Mercurialz] " + name + " has no glyph for: " + string.Join(" ", missing.Select(c => ((int)c).ToString("X4"))));
            foreach (var t in fa.atlasTextures) if (!AssetDatabase.Contains(t)) AssetDatabase.AddObjectToAsset(t, fa);
            var so = new SerializedObject(fa);
            var clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null) { clear.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            Debug.Log("[Mercurialz] Font " + name + ": " + fa.characterTable.Count + " characters, " + fa.atlasTextures.Length + " atlas, mark pairs " + fa.fontFeatureTable.MarkToBaseAdjustmentRecords.Count);
            return fa;
        }

        // ---- Prefabs ----
        static void Prefabs(ContentDatabase db)
        {
            db.player = Character("Player", go =>
            {
                var cc = go.AddComponent<CharacterController>();
                cc.radius = 0.35f; cc.height = 1.5f; cc.center = new Vector3(0, 0.8f, 0); cc.stepOffset = 0.2f; cc.skinWidth = 0.03f;
                var pc = go.AddComponent<PlayerController>();
                pc.Visual = go.GetComponentInChildren<CharacterVisual>();
                go.AddComponent<PlayerInteractor>();
                // A ring keeps the player readable inside a crowd.
                Ground(go.transform, Spr("Ring"), new Color(1f, 0.47f, 0f, 0.95f), 1.35f, 0.045f);
            });
            db.npc = Character("NPC", go =>
            {
                var a = go.AddComponent<NavMeshAgent>();
                a.radius = 0.3f; a.height = 1.5f; a.angularSpeed = 540; a.acceleration = 14; a.stoppingDistance = 0.1f;
                a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                go.AddComponent<NPCController>().Visual = go.GetComponentInChildren<CharacterVisual>();
            });

            var ev = new GameObject("Evidence");
            ev.AddComponent<Interactable>().range = 2.2f;
            var eo = ev.AddComponent<EvidenceObject>();
            var prop = new GameObject("Prop", typeof(MeshFilter), typeof(MeshRenderer));
            prop.transform.SetParent(ev.transform, false);
            prop.GetComponent<MeshRenderer>().sharedMaterial = _toon;
            eo.Prop = prop.GetComponent<MeshFilter>();
            eo.Halo = Ground(ev.transform, Spr("Halo"), Palette.Yellow, 1.5f, 0.05f);
            db.evidence = Prefab(ev);

            var cart = new GameObject("Cart");
            var cb = new MeshBuilder();
            cb.Box(new Vector3(0, 0.55f, 0), new Vector3(1.3f, 0.5f, 1.9f), Palette.Sky);
            cb.Box(new Vector3(0, 0.84f, 0), new Vector3(1.4f, 0.1f, 2f), Palette.White);
            for (int i = 0; i < 6; i++) cb.Box(new Vector3(-0.35f + i % 2 * 0.7f, 1.12f, -0.6f + i / 2 * 0.6f), Vector3.one * 0.46f, Palette.Of((TraitColor)(i % 7)), Quaternion.Euler(0, i * 11, 0));
            foreach (int s in new[] { -1, 1 })
                foreach (float z in new[] { -0.7f, 0.7f }) cb.Cylinder(new Vector3(s * 0.62f, 0.2f, z), 0.2f, 0.2f, 0.1f * s, Palette.Navy, 10, Quaternion.Euler(0, 0, -90));
            foreach (int s in new[] { -1, 1 }) cb.Cylinder(new Vector3(s * 0.55f, 0.8f, -0.95f), 0.04f, 0.04f, 1.5f, Palette.White, 6);
            cb.Box(new Vector3(0, 2.3f, -0.95f), new Vector3(1.4f, 0.34f, 0.08f), Palette.Bad);
            cb.Sphere(new Vector3(0, 2.62f, -0.95f), Vector3.one * 0.13f, Palette.Glow(Palette.Yellow), 8, 6);
            AddMesh(cart, "Cart", cb);
            cart.AddComponent<CartMover>();
            db.cart = Prefab(cart);

            var bar = new GameObject("Barrier");
            var bb = new MeshBuilder();
            for (int i = 0; i < 8; i++) bb.Box(new Vector3(-1.4f + i * 0.4f, 0.85f, 0), new Vector3(0.4f, 0.3f, 0.12f), i % 2 == 0 ? Palette.Orange : Palette.White);
            foreach (int s in new[] { -1, 1 })
            {
                bb.Box(new Vector3(s * 1.4f, 0.45f, 0), new Vector3(0.12f, 0.9f, 0.12f), Palette.Navy);
                bb.Box(new Vector3(s * 1.4f, 0.05f, 0), new Vector3(0.14f, 0.1f, 0.7f), Palette.Navy);
                bb.Sphere(new Vector3(s * 1.4f, 1.1f, 0), Vector3.one * 0.12f, Palette.Glow(Palette.Yellow), 8, 6);
            }
            AddMesh(bar, "Barrier", bb);
            var bc = bar.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.6f, 0); bc.size = new Vector3(3.2f, 1.2f, 0.5f);
            var ob = bar.AddComponent<NavMeshObstacle>(); ob.center = bc.center; ob.size = bc.size; ob.carving = true;
            db.barrier = Prefab(bar);

            db.puff = Particles("Puff", 16, 0.55f, 2.6f, 0.75f, new Color(1, 1, 1, 0.95f), 0, true);
            db.stars = Particles("Stars", 12, 0.6f, 5f, 0.26f, Palette.Yellow, 1.2f, false);
            db.dust = Particles("Dust", 8, 0.4f, 1.6f, 0.34f, new Color(0.9f, 0.86f, 0.78f, 0.8f), 0, true);
            db.confetti = Particles("Confetti", 70, 1.5f, 7f, 0.2f, Color.white, 1.4f, false, true);
        }

        static GameObject Character(string name, System.Action<GameObject> extra)
        {
            var go = new GameObject(name);
            var v = new GameObject("Visual").AddComponent<CharacterVisual>();
            v.transform.SetParent(go.transform, false);
            v.Material = _toon;
            Ground(go.transform, Spr("Circle"), new Color(0.05f, 0.07f, 0.16f, 0.3f), 0.95f, 0.03f);
            extra(go);
            return Prefab(go);
        }

        static SpriteRenderer Ground(Transform p, Sprite s, Color c, float size, float y)
        {
            var g = new GameObject(s.name).AddComponent<SpriteRenderer>();
            g.transform.SetParent(p, false);
            g.transform.localPosition = new Vector3(0, y, 0);
            g.transform.localRotation = Quaternion.Euler(90, 0, 0);
            g.transform.localScale = Vector3.one * size;
            g.sprite = s;
            g.color = c;
            return g;
        }

        public static MeshRenderer AddMesh(GameObject go, string meshName, MeshBuilder b)
        {
            var mesh = Paths.Save(b.Build(meshName), Paths.Meshes + meshName + ".asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _toon != null ? _toon : Paths.Load<Material>(Paths.Materials + "Toon.mat");
            return r;
        }

        static GameObject Prefab(GameObject go)
        {
            Directory.CreateDirectory(Paths.Prefabs);
            var p = PrefabUtility.SaveAsPrefabAsset(go, Paths.Prefabs + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        static ParticleSystem Particles(string name, int count, float life, float speed, float size, Color color, float gravity, bool shrinkSlow, bool rainbow = false)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 1;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            m.gravityModifier = gravity;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = count * 2;
            if (rainbow)
            {
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Palette.Orange, 0), new GradientColorKey(Palette.Yellow, 0.25f), new GradientColorKey(Palette.Sky, 0.5f), new GradientColorKey(Palette.Good, 0.75f), new GradientColorKey(Palette.Bad, 1) }, new[] { new GradientAlphaKey(1, 0) });
                m.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            }
            else m.startColor = color;
            var e = ps.emission;
            e.rateOverTime = 0;
            e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1, shrinkSlow ? new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.25f, 1), new Keyframe(1, 0)) : AnimationCurve.EaseInOut(0, 1, 1, 0));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return Prefab(go).GetComponent<ParticleSystem>();
        }

        static void Services(ContentDatabase db)
        {
            var go = new GameObject("GameServices");
            var gm = go.AddComponent<GameManager>();
            go.AddComponent<GameStateManager>(); go.AddComponent<SaveManager>(); go.AddComponent<AudioManager>();
            go.AddComponent<LocalizationManager>(); go.AddComponent<InputManager>(); go.AddComponent<UIManager>();
            go.AddComponent<PlatformManager>(); go.AddComponent<ObjectPoolManager>(); go.AddComponent<ProgressionManager>(); go.AddComponent<ReputationManager>();
            var so = new SerializedObject(gm);
            so.FindProperty("content").objectReferenceValue = db;
            so.ApplyModifiedPropertiesWithoutUndo();
            Directory.CreateDirectory(Paths.Resources);
            PrefabUtility.SaveAsPrefabAsset(go, Paths.Resources + "GameServices.prefab");
            Object.DestroyImmediate(go);
        }

        static void SetIcon()
        {
            var icon = Paths.Load<Texture2D>(Paths.Textures + "Logo.png");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }
    }
}
