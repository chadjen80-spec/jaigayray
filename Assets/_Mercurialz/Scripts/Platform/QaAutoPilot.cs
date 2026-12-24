using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>
    /// Automated player for release checks. Inactive unless started with "-autopilot" (Windows) or "?autopilot=1" (WebGL).
    /// It only uses player input and on-screen buttons. On Windows it writes to a separate QA save.
    /// Options: -incident id, -missions n, -shots dir, -wrong (accuse an innocent first), -qaseed n,
    /// -touch (moves and acts through simulated fingers on the on-screen controls).
    /// </summary>
    public sealed class QaAutoPilot : MonoBehaviour, IVirtualInput
    {
        public static QaAutoPilot Instance { get; private set; }
        public int MissionsDone { get; private set; }
        public int TargetMissions = 1;
        public string Incident;
        public string ShotDir;
        public bool AccuseWrongFirst;
        public bool QuitWhenDone;
        public bool Tour;
        public bool UseTouch;
        public int Seed = 12345;
        public readonly List<MissionResult> Results = new List<MissionResult>();
        public bool Finished { get; private set; }

        readonly HashSet<GameAction> _pressed = new HashSet<GameAction>();
        readonly List<float> _frames = new List<float>();
        NavMeshPath _path;
        float _repath, _stuck, _actAt;
        Vector3 _lastPos, _waypoint;
        int _shot, _errors;
        bool _wrongDone;
        MissionPhase _loggedPhase;
        float _heartbeat;
        string _suspectNote = "";

        public Vector2 Move { get; private set; }
        public bool Sprint { get; private set; }
        public bool Consume(GameAction a) => _pressed.Remove(a);

        static string[] Args()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) return Environment.GetCommandLineArgs();
            string url = Application.absoluteURL ?? "";
            int q = url.IndexOf('?');
            if (q < 0) return Array.Empty<string>();
            var list = new List<string>();
            foreach (var kv in url.Substring(q + 1).Split('&'))
            {
                var p = kv.Split('=');
                list.Add("-" + p[0]);
                if (p.Length > 1) list.Add(p[1]);
            }
            return list.ToArray();
        }

        static string Arg(string[] a, string name)
        {
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void PickSave()
        {
            if (Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer) return;
            var a = Environment.GetCommandLineArgs();
            if (Array.IndexOf(a, "-autopilot") < 0) return;
            string name = Arg(a, "-qasave");
            var storage = new FileSaveStorage(System.IO.Path.Combine(Application.persistentDataPath, "qa_" + (name ?? Arg(a, "-incident") ?? "run") + ".json"));
            if (name == null) storage.Delete();
            SaveManager.StorageOverride = storage;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor) return;
            var a = Args();
            if (Array.IndexOf(a, "-autopilot") < 0) return;
            var p = Launch();
            p.Incident = Arg(a, "-incident");
            p.ShotDir = Arg(a, "-shots");
            p.AccuseWrongFirst = Array.IndexOf(a, "-wrong") >= 0;
            p.Tour = Array.IndexOf(a, "-tour") >= 0;
            p.UseTouch = Array.IndexOf(a, "-touch") >= 0;
            p.QuitWhenDone = Application.platform != RuntimePlatform.WebGLPlayer;
            if (int.TryParse(Arg(a, "-missions"), out var n)) p.TargetMissions = n;
            if (int.TryParse(Arg(a, "-qaseed"), out var s)) p.Seed = s;
            string lang = Arg(a, "-lang");
            if (lang != null) GameManager.Instance.Localization.SetLanguage(lang);
        }

        public static QaAutoPilot Launch()
        {
            var go = new GameObject("QaAutoPilot");
            DontDestroyOnLoad(go);
            return go.AddComponent<QaAutoPilot>();
        }

        void Awake()
        {
            Instance = this;
            _path = new NavMeshPath();
            Application.logMessageReceived += OnLog;
            Application.runInBackground = true;
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (GameManager.Instance != null && ReferenceEquals(GameManager.Instance.Input.Virtual, this)) GameManager.Instance.Input.Virtual = null;
            Instance = null;
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) _errors++;
        }

        IEnumerator Start()
        {
            var gm = GameManager.Instance;
            if (UseTouch) StartTouch(gm); else gm.Input.Virtual = this;
            Log("start save=" + gm.Save.Location + " xp=" + gm.Save.Data.xp + " cases=" + gm.Save.Data.casesClosed + " tutorialDone=" + gm.Save.Data.tutorialDone +
                " quality=" + gm.Platform.Current + " res=" + Screen.width + "x" + Screen.height + " gpu=" + SystemInfo.graphicsDeviceName + " api=" + SystemInfo.graphicsDeviceType);
            if (Tour) { yield return RunTour(gm); yield break; }
            string scene = null;
            while (!Finished)
            {
                yield return null;
                if (gm.IsLoading) { Move = Vector2.zero; Sprint = false; continue; }
                string s = SceneManager.GetActiveScene().name;
                bool fresh = s != scene;
                if (fresh) { scene = s; Log("scene " + s); yield return new WaitForSecondsRealtime(0.8f); Shot(s); }
                if (s == GameManager.SceneMenu) yield return Click("menu.play");
                else if (s == GameManager.SceneCharacter)
                {
                    if (Incident != null) StartIncident();
                    else yield return Click("char.confirm");
                }
                else if (s == GameManager.SceneHq) { if (Incident != null) StartIncident(); else yield return Click("hq.next"); }
                else if (s == GameManager.SceneResults) yield return OnResults(gm);
                else if (IncidentManager.Instance != null) Play(IncidentManager.Instance);
            }
        }

        /// <summary>Photographs every screen once, with some progress in the QA save, for layout checks.</summary>
        IEnumerator RunTour(GameManager gm)
        {
            var d = gm.Save.Data;
            d.coins = 640; d.xp = 420; d.tutorialDone = true; d.casesClosed = 4;
            d.excuses.AddRange(new[] { "wrong_chat", "cat", "destiny", "just_fan" });
            d.achievements.Add("first_case");
            foreach (var t in new[] { AbilityType.StopShout, AbilityType.CallBackup, AbilityType.EvidenceSense, AbilityType.FirmGrip, AbilityType.Lawyer }) d.abilities.Add(new AbilityLevel { type = t, level = 1 });

            yield return Visit(gm, GameManager.SceneMenu, "menu.credits");
            yield return Visit(gm, GameManager.SceneCharacter);
            yield return Visit(gm, GameManager.SceneHq, "hq.board", "hq.shop", "hq.costume", "menu.excuses", "hq.achievements", "menu.settings");
            gm.StartMission(new MissionRequest { incident = gm.Content.FindIncident("low_angle"), seed = Seed, modifier = MissionModifier.RushHour });
            yield return null;
            while (gm.IsLoading || IncidentManager.Instance == null || IncidentManager.Instance.Phase == MissionPhase.Setup) yield return null;
            var m = IncidentManager.Instance;
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("mission");
            m.Reporter.GetComponent<Interactable>().Action();
            yield return new WaitForSecondsRealtime(0.4f);
            gm.UI.TopModal?.Close();
            foreach (var e in m.Evidence.Items) if (!e.collected) m.Evidence.Collect(e);
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (PhoneScreen.Page page in Enum.GetValues(typeof(PhoneScreen.Page)))
            {
                gm.UI.Hud.OpenPhone(page);
                yield return new WaitForSecondsRealtime(0.5f);
                Shot("phone_" + page);
                yield return new WaitForSecondsRealtime(0.15f);
                gm.UI.TopModal.Close();
                yield return null;
            }
            ModalScreen.Show<PauseMenu>();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("pause");
            yield return new WaitForSecondsRealtime(0.3f);
            gm.UI.TopModal.Close();
            m.Fail("fail.time");
            while (SceneManager.GetActiveScene().name != GameManager.SceneResults || gm.IsLoading) yield return null;
            yield return new WaitForSecondsRealtime(1.6f);
            Shot("results_failed");
            yield return new WaitForSecondsRealtime(0.4f);
            Finish(_errors > 0 ? 2 : 0);
        }

        IEnumerator Visit(GameManager gm, string scene, params string[] buttons)
        {
            while (gm.IsLoading) yield return null;
            gm.Load(scene);
            yield return null;
            while (gm.IsLoading) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            Shot(scene);
            foreach (var b in buttons)
            {
                yield return Click(b);
                yield return new WaitForSecondsRealtime(0.2f);
                Shot(b);
                yield return new WaitForSecondsRealtime(0.15f);
                gm.UI.TopModal?.Close();
            }
        }

        void StartIncident()
        {
            var gm = GameManager.Instance;
            var def = gm.Content.FindIncident(Incident);
            if (def == null) { Log("unknown incident " + Incident); Finish(3); return; }
            gm.StartMission(new MissionRequest { incident = def, seed = Seed });
        }

        IEnumerator OnResults(GameManager gm)
        {
            yield return new WaitForSecondsRealtime(1.4f);
            Shot("results");
            yield return new WaitForSecondsRealtime(0.3f);
            var r = gm.LastResult;
            Results.Add(r);
            MissionsDone++;
            Log(FormattableString.Invariant($"result incident={r.incident.id} resolved={r.stats.resolved} rank={r.score.rank} score={r.score.total} time={r.stats.missionSeconds:F1} chase={r.stats.chaseSeconds:F1} bumps={r.stats.collisions} near={r.stats.nearMisses} abilities={_abilities} wrong={r.stats.wrongAccusations} fail={r.failKey} coins={gm.Save.Data.coins} xp={gm.Save.Data.xp} errors={_errors}"));
            LogPerf();
            if (UseTouch) Log("taps sent=" + _tapsSent + " landed=" + _tapsLanded);
            if (MissionsDone >= TargetMissions) { Finish(_errors > 0 ? 2 : 0); yield break; }
            Incident = null;
            yield return Click(r.stats.resolved ? "hq.next" : "res.retry");
        }

        void Finish(int code)
        {
            Finished = true;
            GameManager.Instance.Save.Save();
            Log("done missions=" + MissionsDone + " errors=" + _errors + " exit=" + code);
            Move = Vector2.zero;
            if (QuitWhenDone) Application.Quit(code);
        }

        void LogPerf()
        {
            if (_frames.Count < 30) return;
            var f = new List<float>(_frames);
            f.Sort();
            float sum = 0;
            foreach (var x in f) sum += x;
            float avg = f.Count / sum, low = 1f / f[Mathf.Min(f.Count - 1, (int)(f.Count * 0.99f))];
            Log(FormattableString.Invariant($"perf frames={f.Count} avgFps={avg:F1} low1pct={low:F1} worstMs={f[f.Count - 1] * 1000:F1} memMB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576}"));
            _frames.Clear();
        }

        static void Log(string m) => Debug.Log("[QA] " + m);

        void Shot(string name)
        {
            if (string.IsNullOrEmpty(ShotDir)) return;
            System.IO.Directory.CreateDirectory(ShotDir);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ShotDir, (_shot++).ToString("00") + "_" + name + ".png"));
        }

        /// <summary>Presses a visible on-screen button by its localisation key.</summary>
        IEnumerator Click(string key)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            if (!Press(L.T(key))) Log("button not found: " + key);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        static bool Press(string label)
        {
            foreach (var t in FindObjectsByType<Button>())
                if (t.isActiveAndEnabled && t.interactable && t.Label() != null && t.Label().text == label) { t.onClick.Invoke(); return true; }
            return false;
        }

        // ---- Simulated fingers: device events go through the Input System and uGUI to the real controls ----
        bool _stickDown;
        GameAction _tap;
        int _tapFrames, _tapsSent, _tapsLanded;
        Vector2 _tapAt, _stickAt;
        float _mouseAt;

        void StartTouch(GameManager gm)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            if (Touchscreen.current == null) InputSystem.AddDevice<Touchscreen>();
            gm.Input.SetTouch(true);
        }

        static void Finger(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 pos) =>
            InputSystem.QueueStateEvent(Touchscreen.current, new TouchState { touchId = id, phase = phase, position = pos });

        void Update()
        {
            if (!UseTouch || Touchscreen.current == null) return;
            var gm = GameManager.Instance;
            var t = gm.Input.Touch;
            if (t != null) _tapsLanded = Mathf.Max(_tapsLanded, t.Taps);
            // A real mouse can move while fingers are down; the stick must survive that.
            if (Mouse.current != null && Time.unscaledTime > _mouseAt)
            {
                _mouseAt = Time.unscaledTime + 1.5f;
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * (0.4f + 0.1f * Mathf.PingPong(_mouseAt, 1))) });
            }
            bool usable = t != null && !gm.UI.HasModal && !gm.IsLoading;
            bool move = usable && Move.sqrMagnitude > 0.01f;
            if (move && !_stickDown) { _stickDown = true; Finger(1, UnityEngine.InputSystem.TouchPhase.Began, _stickAt = t.StickStart); }
            else if (move) Finger(1, UnityEngine.InputSystem.TouchPhase.Moved, _stickAt = t.StickTarget(Move, Sprint));
            else if (_stickDown) { _stickDown = false; Finger(1, UnityEngine.InputSystem.TouchPhase.Ended, _stickAt); }

            if (_tapFrames > 0) { if (--_tapFrames == 0) Finger(2, UnityEngine.InputSystem.TouchPhase.Ended, _tapAt); }
            else if (usable)
                foreach (var a in _pressed)
                {
                    // The ability buttons sit in the bar; the pilot only uses the first one.
                    _tap = a;
                    _pressed.Clear();
                    _tapAt = _tap == GameAction.Ability ? gm.UI.Hud.AbilityAt : t.ButtonAt(_tap);
                    Finger(2, UnityEngine.InputSystem.TouchPhase.Began, _tapAt);
                    _tapsSent++;
                    _tapFrames = 3;
                    break;
                }
            else _pressed.Clear();
        }

        // ---- Mission play ----
        void Play(IncidentManager m)
        {
            if (m.Phase == MissionPhase.Setup || m.Player == null) return;
            var gm = GameManager.Instance;
            _frames.Add(Time.unscaledDeltaTime);
            if (m.Phase != _loggedPhase)
            {
                _loggedPhase = m.Phase;
                Log(FormattableString.Invariant($"phase {m.Phase} t={m.Stats.missionSeconds:F1}"));
                StartCoroutine(LateShot("phase_" + m.Phase, m.Phase == MissionPhase.Chase ? 2.5f : 0.4f));
            }

            if (Time.unscaledTime > _heartbeat)
            {
                _heartbeat = Time.unscaledTime + 10;
                var o = m.Objective();
                Log(FormattableString.Invariant($"at {m.Player.transform.position} objective {(o.HasValue ? o.Value.ToString() : "none")} modal={gm.UI.HasModal} touch={gm.Input.UsingTouch} taps={_tapsSent}/{_tapsLanded} prompt={m.Player.GetComponent<PlayerInteractor>().Current?.promptKey} stunned={m.Player.IsStunned}"));
                var ev = m.Phase == MissionPhase.Investigate ? m.Evidence.Nearest(m.Player.transform.position, true) : null;
                if (ev != null) Log(FormattableString.Invariant($"nearest {ev.entry.id} type={ev.entry.type} at {ev.position} marker={ev.view.transform.position} active={ev.view.isActiveAndEnabled} move={Move} control={m.Player.ControlEnabled}"));
            }
            if (m.Phase == MissionPhase.Chase)
            {
                string note = m.Suspect.State + " abilities=" + m.Suspect.AbilityUses + " composure=" + m.Suspect.Composure;
                if (note != _suspectNote) { _suspectNote = note; Log(FormattableString.Invariant($"chase t={m.Chase.Elapsed:F1} dist={m.Suspect.DistanceToPlayer:F1} {note}")); if (m.Suspect.AbilityUses > 0) StartCoroutine(LateShot("ability", 1.6f)); }
            }

            if (gm.UI.HasModal) { Move = Vector2.zero; if (Time.unscaledTime > _actAt) HandleModal(m, gm); return; }
            _actAt = Time.unscaledTime + 0.7f;

            var me = m.Player.transform.position;
            switch (m.Phase)
            {
                case MissionPhase.Report: GoAndPress(m, m.Reporter.transform.position, 1.8f); break;
                case MissionPhase.Investigate:
                    bool all = m.Evidence.CollectedRelevant >= m.Incident.RelevantCount;
                    var e = all ? null : m.Evidence.Nearest(me, true);
                    if (e != null) GoAndPress(m, e.position, 1.5f);
                    else { Move = Vector2.zero; Sprint = false; _pressed.Add(GameAction.Report); }
                    break;
                case MissionPhase.Confront: Steer(m, m.Suspect.transform.position, false); break;
                case MissionPhase.Chase: ChaseStep(m); break;
                case MissionPhase.Submit: GoAndPress(m, m.Officer.transform.position, 2.2f); break;
                default: Move = Vector2.zero; break;
            }
        }

        IEnumerator LateShot(string n, float delay) { yield return new WaitForSecondsRealtime(delay); Shot(n); }

        int _abilities;
        public int AbilityUses => _abilities;
        void LateUpdate() { if (IncidentManager.Instance != null && IncidentManager.Instance.Suspect != null) _abilities = IncidentManager.Instance.Suspect.AbilityUses; }

        void HandleModal(IncidentManager m, GameManager gm)
        {
            _actAt = Time.unscaledTime + 0.7f;
            switch (gm.UI.TopModal)
            {
                case SubmissionScreen sub:
                    foreach (var i in m.Evidence.Items) i.selected = i.collected && i.entry.relevant;
                    sub.Rebuild();
                    Shot("submit");
                    StartCoroutine(PressSend(sub));
                    break;
                case PhoneScreen phone when phone.Current == PhoneScreen.Page.Suspects && m.Phase == MissionPhase.Investigate:
                    Shot("suspects");
                    bool wrong = AccuseWrongFirst && !_wrongDone;
                    _wrongDone = true;
                    int idx = m.Candidates.FindIndex(c => c.isSuspect != wrong && !c.cleared);
                    var card = m.Candidates[idx];
                    m.Identify(card);
                    phone.Close();
                    break;
                default: gm.UI.TopModal.Close(); break;
            }
        }

        IEnumerator PressSend(SubmissionScreen sub)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            if (sub != null && sub.SendButton.interactable) sub.SendButton.onClick.Invoke();
        }

        void GoAndPress(IncidentManager m, Vector3 target, float range)
        {
            var d = target - m.Player.transform.position; d.y = 0;
            if (d.magnitude <= range) { Move = Vector2.zero; Sprint = false; if (Time.frameCount % 12 == 0) _pressed.Add(GameAction.Interact); }
            else Steer(m, target, false);
        }

        void ChaseStep(IncidentManager m)
        {
            var s = m.Suspect;
            float d = s.DistanceToPlayer;
            if (s.State == SuspectState.Surrender) { Move = Vector2.zero; Sprint = false; return; }
            var lead = s.transform.position + s.Npc.Agent.velocity * Mathf.Clamp(d * 0.06f, 0, 0.7f);
            Steer(m, lead, m.Player.Stamina > (Sprint ? 2 : 30));
            if (d < 2.2f && Time.frameCount % 6 == 0) _pressed.Add(GameAction.Interact);
            if (d > 2.6f && d < 6f && m.Player.DashCooldown01 <= 0 && m.Player.Stamina > 20) _pressed.Add(GameAction.Dash);
            if (d > 7f && m.Abilities.Cooldown01(m.Abilities.Equipped) <= 0) _pressed.Add(GameAction.Ability);
        }

        void Steer(IncidentManager m, Vector3 target, bool sprint)
        {
            var me = m.Player.transform.position;
            _repath -= Time.deltaTime;
            if (_repath <= 0)
            {
                _repath = 0.2f;
                WorldMap.Snap(me, out var a, 2); WorldMap.Snap(target, out var b, 4);
                _waypoint = target;
                if (NavMesh.CalculatePath(a, b, NavMesh.AllAreas, _path))
                    foreach (var c in _path.corners)
                    {
                        var f = c - me; f.y = 0;
                        if (f.magnitude > 0.5f) { _waypoint = c; break; }
                    }
                _stuck = (me - _lastPos).magnitude < 0.15f ? _stuck + 0.2f : 0;
                _lastPos = me;
            }
            var dir = _waypoint - me; dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) { Move = Vector2.zero; return; }
            dir = Quaternion.Euler(0, _stuck > 0.6f ? 70 : 0, 0) * dir.normalized;
            var local = Quaternion.Euler(0, -IsometricCameraController.Yaw, 0) * dir;
            Move = new Vector2(local.x, local.z);
            Sprint = sprint;
        }
    }
}
