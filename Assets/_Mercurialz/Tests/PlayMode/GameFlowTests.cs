using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mercurialz.Tests
{
    public sealed class PlayStorage : ISaveStorage
    {
        public string Json;
        public string Read() => Json;
        public void Write(string json) => Json = json;
        public void Delete() => Json = null;
        public string Describe => "memory";
    }

    /// <summary>Whole-game checks. The auto player only uses movement input and on-screen buttons. Unity fails a test on any logged error.</summary>
    public abstract class GameTestBase
    {
        protected PlayStorage Storage;
        protected GameManager GM => GameManager.Instance;

        [SetUp] public void Up()
        {
            Assert.IsNotNull(GM, "services did not start");
            Storage = new PlayStorage();
            SaveManager.StorageOverride = Storage;
            GM.Save.Init();
            GM.Localization.Bind(GM.Save.Data.settings);
            GM.Progression.EnsureDefaults();
        }

        [TearDown] public void Down()
        {
            if (QaAutoPilot.Instance != null) Object.DestroyImmediate(QaAutoPilot.Instance.gameObject);
            SaveManager.StorageOverride = null;
            Time.timeScale = 1;
        }

        protected IEnumerator Go(string scene)
        {
            while (GM.IsLoading) yield return null;
            GM.Load(scene);
            yield return null;
            while (GM.IsLoading) yield return null;
        }

        protected IEnumerator Mission(string id, int seed)
        {
            while (GM.IsLoading) yield return null;
            GM.StartMission(new MissionRequest { incident = GM.Content.FindIncident(id), seed = seed });
            yield return null;
            while (GM.IsLoading || IncidentManager.Instance == null || IncidentManager.Instance.Phase == MissionPhase.Setup) yield return null;
        }

        protected IEnumerator Play(string incident, bool wrongFirst, float maxSeconds, int seed = 11, bool touch = false)
        {
            yield return Go(GameManager.SceneMenu);
            var bot = QaAutoPilot.Launch();
            bot.Incident = incident; bot.AccuseWrongFirst = wrongFirst; bot.Seed = seed; bot.UseTouch = touch;
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!bot.Finished && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(bot.Finished, "mission did not finish in " + maxSeconds + " s, phase " + (IncidentManager.Instance != null ? IncidentManager.Instance.Phase.ToString() : "none"));
        }
    }

    public sealed class FlowTests : GameTestBase
    {
        static void Finger(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 pos) =>
            InputSystem.QueueStateEvent(Touchscreen.current, new TouchState { touchId = id, phase = phase, position = pos });

        [UnityTest] public IEnumerator TouchStick_KeepsWorkingWhenAMouseMoves()
        {
            yield return Mission("shadow_fan", 71);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            if (Touchscreen.current == null) InputSystem.AddDevice<Touchscreen>();
            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            GM.Input.SetTouch(true);
            yield return null; yield return null;
            var t = GM.Input.Touch;
            Finger(1, UnityEngine.InputSystem.TouchPhase.Began, t.StickStart);
            yield return null; yield return null;
            Finger(1, UnityEngine.InputSystem.TouchPhase.Moved, t.StickTarget(Vector2.up, true));
            yield return null; yield return null;
            Assert.Greater(t.Move.y, 0.9f, "the stick did not follow the finger");

            // Unity's UI drops every finger, without a release, as soon as a mouse is used.
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(300, 200) });
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(320, 220) }.WithButton(MouseButton.Left));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(320, 220) });
            yield return null; yield return null;
            Finger(1, UnityEngine.InputSystem.TouchPhase.Moved, t.StickTarget(Vector2.down, true));
            yield return null; yield return null;
            Assert.Less(t.Move.y, 0.1f, "the stick is stuck in its old direction");
            Finger(1, UnityEngine.InputSystem.TouchPhase.Ended, t.StickStart);
            yield return null; yield return null;
            Assert.AreEqual(Vector2.zero, t.Move, "the stick did not let go");

            Finger(2, UnityEngine.InputSystem.TouchPhase.Began, t.StickStart);
            yield return null; yield return null;
            Finger(2, UnityEngine.InputSystem.TouchPhase.Moved, t.StickTarget(Vector2.right, false));
            yield return null; yield return null;
            Assert.Greater(t.Move.x, 0.9f, "a new finger could not take the stick");
            Finger(2, UnityEngine.InputSystem.TouchPhase.Ended, t.StickStart);
            yield return null; yield return null;

            for (int i = 0; i < 10; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(300 + i * 5, 200) });
                Finger(3 + i, UnityEngine.InputSystem.TouchPhase.Began, t.ButtonAt(GameAction.Dash));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(302 + i * 5, 200) });
                Finger(3 + i, UnityEngine.InputSystem.TouchPhase.Ended, t.ButtonAt(GameAction.Dash));
                yield return null; yield return null;
            }
            Assert.AreEqual(10, t.Taps, "a moving mouse swallowed taps");
            GM.Input.SetTouch(false);
        }

        [UnityTest] public IEnumerator PushedWitness_KeepsTheMarkerAndPromptWithThem()
        {
            yield return Mission("shadow_fan", 71);
            var m = IncidentManager.Instance;
            m.Reporter.GetComponent<Interactable>().Action();
            GM.UI.TopModal?.Close();
            var item = m.Evidence.Items.First(i => i.entry.type == EvidenceType.WitnessStatement);
            var witness = m.Crowd.Npcs.OrderBy(n => (n.transform.position - item.position).sqrMagnitude).First(n => m.Crowd.Exempt.Contains(n));
            witness.Warp(item.position + new Vector3(5, 0, 0));
            yield return null; yield return null;
            Assert.Less(Vector3.Distance(item.position, witness.transform.position), 0.5f, "the objective stayed behind");
            m.Player.Teleport(item.position + new Vector3(1, 0, 0));
            yield return null; yield return null;
            Assert.IsNotNull(m.Player.GetComponent<PlayerInteractor>().Current, "nothing to interact with at the marker");
        }

        [UnityTest, Timeout(150000)] public IEnumerator Tutorial_CanBeCompleted_WithTouchControlsOnly()
        {
            yield return Play(null, false, 110, 11, true);
            Assert.IsNull(GM.Input.Virtual, "the auto player must not bypass the touch controls");
            Assert.IsTrue(GM.Input.UsingTouch);
            var r = QaAutoPilot.Instance.Results[0];
            Assert.IsTrue(r.stats.resolved);
            GM.Input.SetTouch(false);
        }

        [UnityTest] public IEnumerator EveryScene_LoadsWithoutErrors()
        {
            foreach (var s in GameManager.AllScenes.Skip(1))
            {
                yield return Go(s);
                Assert.AreEqual(s, SceneManager.GetActiveScene().name);
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }

        [UnityTest, Timeout(150000)] public IEnumerator Tutorial_CanBeCompletedFromTheMainMenu_InUnderAMinute()
        {
            yield return Play(null, false, 110);
            var r = QaAutoPilot.Instance.Results[0];
            Assert.IsTrue(r.incident.isTutorial);
            Assert.IsTrue(r.stats.resolved);
            Assert.Less(r.stats.missionSeconds, 60);
            var saved = SaveManager.Parse(Storage.Json);
            Assert.IsTrue(saved.tutorialDone, "tutorial flag saved");
            Assert.Greater(saved.coins, 0);
        }

        [UnityTest] public IEnumerator EveryEvidenceSpotAndCandidate_CanBeReached()
        {
            var path = new NavMeshPath();
            foreach (var inc in GM.Content.incidents)
                for (int seed = 1; seed <= 3; seed++)
                {
                    yield return Mission(inc.id, seed * 97);
                    var m = IncidentManager.Instance;
                    WorldMap.Snap(m.Player.transform.position, out var from);
                    void Check(Vector3 p, string what)
                    {
                        Assert.IsTrue(WorldMap.Snap(p, out var to, 2f), inc.id + " off map: " + what);
                        Assert.IsTrue(NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, inc.id + " seed " + seed + " unreachable: " + what + " " + p);
                    }
                    foreach (var e in m.Evidence.Items) Check(e.position, "evidence " + e.entry.id);
                    foreach (var c in m.Candidates) Check(c.npc.transform.position, "candidate");
                    Check(m.Reporter.transform.position, "reporter");
                    Assert.AreEqual(1, m.Candidates.Count(c => c.isSuspect));
                }
        }

        [UnityTest] public IEnumerator Identify_NeedsEvidence_AndTooManyWrongAccusationsFailTheCase()
        {
            yield return Mission("clip_spree", 5);
            var m = IncidentManager.Instance;
            m.Reporter.GetComponent<Interactable>().Action();
            Assert.AreEqual(MissionPhase.Investigate, m.Phase);
            Assert.IsFalse(m.Identify(m.Candidates.First(c => c.isSuspect)), "no evidence yet");
            foreach (var e in m.Evidence.Items.ToList()) if (e.entry.relevant) m.Evidence.Collect(e);
            int rep = GM.Reputation.Value;
            var innocent = m.Candidates.Where(c => !c.isSuspect).ToList();
            Assert.IsFalse(m.Identify(innocent[0]));
            Assert.Less(GM.Reputation.Value, rep);
            Assert.IsFalse(m.Identify(innocent[0]), "a cleared person cannot be accused twice");
            Assert.AreEqual(1, m.Stats.wrongAccusations);
            m.Identify(innocent[1]);
            Assert.AreEqual(MissionPhase.Finished, m.Phase);
            while (SceneManager.GetActiveScene().name != GameManager.SceneResults || GM.IsLoading) yield return null;
            Assert.AreEqual("fail.accuse", GM.LastResult.failKey);
            Assert.AreEqual(MissionRank.D, GM.LastResult.score.rank);
        }

        [UnityTest] public IEnumerator SuspectPortraits_AreActuallyDrawn()
        {
            yield return Mission("clip_spree", 5);
            yield return new WaitForSecondsRealtime(1f);
            foreach (var c in IncidentManager.Instance.Candidates)
            {
                var t = new Texture2D(c.portrait.width, c.portrait.height, TextureFormat.RGBA32, false);
                RenderTexture.active = c.portrait;
                t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
                RenderTexture.active = null;
                var px = t.GetPixels32();
                Object.Destroy(t);
                Assert.AreEqual(255, px[5].a, "background is opaque");
                int figure = px.Count(p => Mathf.Abs(p.r - px[5].r) + Mathf.Abs(p.g - px[5].g) + Mathf.Abs(p.b - px[5].b) > 40);
                Assert.Greater(figure, px.Length / 10, "a character is visible");
            }
        }

        [UnityTest] public IEnumerator Pause_StopsTheClock()
        {
            yield return Mission("low_angle", 3);
            var m = IncidentManager.Instance;
            ModalScreen.Show<PauseMenu>();
            float t = m.Stats.missionSeconds;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(t, m.Stats.missionSeconds, 0.05f);
            GM.UI.TopModal.Close();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Greater(m.Stats.missionSeconds, t);
        }
    }

    public sealed class IncidentTests : GameTestBase
    {
        static IEnumerable<string> Incidents => new[] { "clip_spree", "low_angle", "shadow_fan", "free_hugs", "fake_admin", "wrong_guy", "mic_hijack" };

        [UnityTest, Timeout(200000)] public IEnumerator Incident_CanBeSolved([ValueSource(nameof(Incidents))] string id)
        {
            yield return Play(id, false, 170);
            var r = QaAutoPilot.Instance.Results[0];
            Assert.IsTrue(r.stats.resolved, r.failKey);
            Assert.AreEqual(id, r.incident.id);
            if (r.incident.suspect.isBoss) Assert.Greater(QaAutoPilot.Instance.AbilityUses, 0, "the boss never used its ability");
        }

        [UnityTest, Timeout(200000)] public IEnumerator WrongAccusation_CostsScore_ButTheCaseCanStillBeSolved()
        {
            yield return Play("clip_spree", true, 170);
            var r = QaAutoPilot.Instance.Results[0];
            Assert.AreEqual(1, r.stats.wrongAccusations);
            Assert.IsTrue(r.stats.resolved);
            Assert.Less(r.score.evidence, 0.75f);
        }
    }
}
