using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    public sealed class Candidate
    {
        public NPCController npc;
        public string handle;
        public bool isSuspect, cleared;
        public RenderTexture portrait;
    }

    /// <summary>
    /// Runs one incident from first notification to case submission:
    /// Report, Investigate, Confront, Chase, Submit, Finished.
    /// </summary>
    public sealed class IncidentManager : MonoBehaviour
    {
        public static IncidentManager Instance { get; private set; }

        [SerializeField] WorldMap map;
        [SerializeField] IsometricCameraController cameraRig;

        NPCController _reporter, _officer;
        float _phaseTime, _officerRepath;
        MissionStats _stats;
        string _failKey;
        bool _enoughAnnounced;

        public WorldMap Map { get => map; set => map = value; }
        public IsometricCameraController Camera { get => cameraRig; set => cameraRig = value; }
        public MissionRequest Request { get; private set; }
        public IncidentDefinition Incident => Request.incident;
        public MissionPhase Phase { get; private set; } = MissionPhase.Setup;
        public PlayerController Player { get; private set; }
        public CrowdManager Crowd { get; private set; }
        public EvidenceManager Evidence { get; private set; }
        public ChaseManager Chase { get; private set; }
        public AbilityManager Abilities { get; private set; }
        public SuspectStateMachine Suspect { get; private set; }
        public List<Candidate> Candidates { get; } = new List<Candidate>();
        public System.Random Rng { get; private set; }
        public MissionStats Stats => _stats;
        public float TimeLeft => Mathf.Max(0, _stats.missionLimit - _stats.missionSeconds);
        public NPCController Reporter => _reporter;
        public NPCController Officer => _officer;
        public int AccusationsLeft => (Incident.isTutorial ? 3 : 2) - _stats.wrongAccusations;

        public event Action<MissionPhase> PhaseChanged;
        /// <summary>Raised when the phone should open itself on a page: "report", "suspects" or "submit".</summary>
        public event Action<string> PhoneRequested;

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var c in Candidates) if (c.portrait != null) c.portrait.Release();
        }

        void Start()
        {
            var gm = GameManager.Instance;
            Request = gm.Mission ?? new MissionRequest { incident = gm.Content.incidents[0], seed = Environment.TickCount };
            gm.State.Set(GameState.Mission);
            Rng = new System.Random(Request.seed);
            gm.Audio.Music(MusicTrack.Convention);
            gm.Audio.Ambience(1);

            var go = Instantiate(gm.Content.player, map.playerSpawn.position, map.playerSpawn.rotation);
            Player = go.GetComponent<PlayerController>();
            Player.Setup(gm.Progression.PlayerLook(), gm.Progression.SpeedMultiplier, gm.Progression.StaminaMultiplier, gm.Progression.DashMultiplier);
            if (Request.modifier == MissionModifier.WaxedFloor) Player.Friction = 4.5f;
            cameraRig.Bounds = map.bounds;
            cameraRig.Follow(Player.transform);

            Crowd = gameObject.AddComponent<CrowdManager>();
            Crowd.Init(Player, cameraRig.Camera);
            Crowd.Bumped += OnBump;

            _stats = new MissionStats
            {
                relevantTotal = Incident.RelevantCount,
                missionLimit = Incident.timeLimit,
                chaseLimit = Mathf.Max(55, Incident.chaseTimeLimit - 5 * Request.extraDifficulty),
                accusationPenalty = 0.3f
            };

            SpawnCast(gm);
            Evidence = gameObject.AddComponent<EvidenceManager>();
            Evidence.Init(Incident, Suspect.Npc.Visual.Look, map, Crowd, Rng);
            Evidence.Collected += OnEvidence;
            Chase = gameObject.AddComponent<ChaseManager>();
            Chase.Init(this, Request.modifier == MissionModifier.CartFrenzy);
            Chase.Intercepted += OnIntercepted;
            Chase.Lost += Fail;
            Abilities = gameObject.AddComponent<AbilityManager>();
            Abilities.Init(this);
            gameObject.AddComponent<PortraitStudio>().Capture(Candidates);
            gm.UI.ShowHud(this);
            SetPhase(MissionPhase.Report);
        }

        void SpawnCast(GameManager gm)
        {
            var suspectLook = CharacterLook.Random(Rng);
            suspectLook.outfit = (Outfit)Rng.Next(2);
            if (Incident.suspect.ability == SuspectAbilityType.CrowdCamouflage) suspectLook.accessory = Accessory.Camera;

            int crowd = gm.Platform.CrowdLimit;
            if (Incident.isTutorial) crowd = Mathf.Min(crowd, 10);
            if (Request.modifier == MissionModifier.RushHour) crowd = Mathf.RoundToInt(crowd * 1.4f);
            Crowd.Spawn(crowd, map, suspectLook, Rng);

            int slot = Rng.Next(Incident.candidateCount);
            var zone = map.Zone(Incident.suspectZone);
            for (int i = 0; i < Incident.candidateCount; i++)
            {
                bool guilty = i == slot;
                var look = guilty ? suspectLook : LookAlike(suspectLook, i, Rng);
                var home = guilty ? zone : map.zones[Rng.Next(map.zones.Length)];
                var npc = Crowd.Create(look, home.RandomPoint(Rng), home, Rng);
                var c = new Candidate { npc = npc, isSuspect = guilty, handle = "@" + L.T("handle." + (1 + (Request.seed + i * 3) % 12)) };
                npc.DisplayName = c.handle;
                Candidates.Add(c);
                if (guilty)
                {
                    float mul = 1f + 0.025f * Request.extraDifficulty + (Request.modifier == MissionModifier.CaffeinatedSuspect ? 0.06f : 0);
                    Suspect = npc.gameObject.AddComponent<SuspectStateMachine>();
                    Suspect.Init(Incident.suspect, Player, map, Crowd, Rng, mul);
                    Crowd.Exempt.Add(npc);
                }
                else
                {
                    var it = npc.gameObject.AddComponent<Interactable>();
                    it.promptKey = "prompt.talk";
                    it.Available = () => Phase == MissionPhase.Investigate;
                    int line = 1 + i % 4;
                    it.Action = () => npc.Say(L.T("npc.alibi" + line), 2.6f, "npc.alibi" + line);
                }
            }

            var rz = map.Zone(Incident.reporterZone);
            var rl = CharacterLook.Random(Rng);
            while (rl.SharesAllTraits(suspectLook)) rl = CharacterLook.Random(Rng);
            rl.outfit = Outfit.Dress;
            _reporter = Crowd.Create(rl, Incident.isTutorial ? map.playerSpawn.position + map.playerSpawn.forward * 5f : rz.points[0].position, rz, Rng);
            _reporter.Stand(CharacterPose.Talk, Player.transform.position);
            _reporter.Visual.SetExpression(Expression.Sad);
            Crowd.Exempt.Add(_reporter);
            var ri = _reporter.gameObject.AddComponent<Interactable>();
            ri.promptKey = "prompt.reporter";
            ri.priority = 3;
            ri.Available = () => Phase == MissionPhase.Report;
            ri.Action = TalkToReporter;
        }

        /// <summary>A near match that always differs from the suspect in at least one investigated trait.</summary>
        public static CharacterLook LookAlike(CharacterLook s, int index, System.Random r)
        {
            var l = CharacterLook.Random(r);
            l.hair = s.hair; l.top = s.top; l.accessory = s.accessory;
            int change = index % 3;
            if (change == 0) l.hair = (TraitColor)(((int)s.hair + 1 + r.Next(Palette.TraitColorCount - 1)) % Palette.TraitColorCount);
            if (change == 1) l.top = (TraitColor)(((int)s.top + 1 + r.Next(Palette.TraitColorCount - 1)) % Palette.TraitColorCount);
            if (change == 2) l.accessory = (Accessory)(1 + ((int)s.accessory - 1 + 1 + r.Next(7)) % 8);
            return l;
        }

        void SetPhase(MissionPhase p)
        {
            Phase = p;
            _phaseTime = 0;
            PhaseChanged?.Invoke(p);
        }

        void Update()
        {
            if (Phase == MissionPhase.Setup || Phase == MissionPhase.Finished) return;
            float dt = Time.deltaTime;
            _phaseTime += dt;
            _stats.missionSeconds += dt;
            if (Phase == MissionPhase.Confront && Suspect.DistanceToPlayer < 6.5f) Confront();
            if (Phase == MissionPhase.Submit) TickOfficer();
            // Paperwork is never lost to the clock once the suspect is caught.
            if (Phase != MissionPhase.Submit && TimeLeft <= 0) Fail("fail.time");
        }

        void TalkToReporter()
        {
            _reporter.Face(Player.transform.position);
            _reporter.Say(L.T(Incident.ReportKey), 4.5f, Incident.ReportKey, 1.25f);
            GameManager.Instance.Audio.Play(Sfx.Notify);
            SetPhase(MissionPhase.Investigate);
            PhoneRequested?.Invoke("report");
        }

        void OnEvidence(EvidenceItem item)
        {
            var gm = GameManager.Instance;
            gm.UI.EvidenceCard(L.T(item.entry.TitleKey), Evidence.Body(item), item.entry.type);
            if (Evidence.HasEnough && !_enoughAnnounced)
            {
                _enoughAnnounced = true;
                Suspect.ReadyToConfront = true;
                gm.UI.Toast(L.F("ui.enough", gm.Input.Label(GameAction.Report)), Palette.Good, Sfx.Unlock);
                PhoneRequested?.Invoke("enough");
            }
        }

        /// <summary>Player names a suspect on the phone. Requires enough evidence.</summary>
        public bool Identify(Candidate c)
        {
            if (Phase != MissionPhase.Investigate || !Evidence.HasEnough || c.cleared) return false;
            var gm = GameManager.Instance;
            if (c.isSuspect)
            {
                Evidence.RemoveRemaining();
                SetPhase(MissionPhase.Confront);
                gm.UI.Toast(L.T("ui.identified"), Palette.Good, Sfx.Success);
                return true;
            }
            c.cleared = true;
            _stats.wrongAccusations++;
            bool lawyer = Abilities.LawyerActive;
            _stats.accusationPenalty = Mathf.Max(0.1f, lawyer ? 0.15f : 0.3f);
            int loss = lawyer ? 4 : 8;
            if (Incident.isTutorial) loss = 1;
            gm.Reputation.Add(-loss);
            _repLoss -= loss;
            Abilities.ReduceLawyerPenalty();
            c.npc.Say(L.T("npc.innocent"), 3f, "npc.innocent");
            gm.UI.Toast(L.F("ui.wrong", loss), Palette.Bad, Sfx.Fail);
            if (AccusationsLeft <= 0) Fail("fail.accuse");
            return false;
        }

        int _repLoss;

        void Confront()
        {
            var gm = GameManager.Instance;
            if (Suspect.Npc.Behaviour == NPCController.Mode.Wander) Suspect.Npc.Stop();
            Suspect.Set(SuspectState.Alert);
            cameraRig.Punch(1.2f);
            gm.UI.HideMessages();
            gm.UI.Banner(L.T("ui.chase"), Palette.Orange);
            Chase.Begin(Suspect, _stats.chaseLimit);
            SetPhase(MissionPhase.Chase);
        }

        void OnBump(NPCController npc)
        {
            var gm = GameManager.Instance;
            _stats.collisions++;
            gm.Audio.Play(Sfx.Bump);
            gm.Pool.Burst(gm.Content.stars, npc.transform.position + Vector3.up * 1.2f);
            cameraRig.Shake(0.3f);
            npc.Say(L.T("npc.bump" + (1 + Rng.Next(5))), 1.8f, "npc.bump", 1.2f);
            gm.UI.Popup(npc.transform.position + Vector3.up * 2.4f, L.T("pop.bump"), Palette.Bad);
        }

        void OnIntercepted()
        {
            var gm = GameManager.Instance;
            _stats.intercepted = true;
            _stats.chaseSeconds = Chase.Elapsed;
            _stats.nearMisses = Chase.NearMisses;
            gm.Audio.Music(MusicTrack.Convention);
            gm.Audio.Play(Sfx.Success);
            gm.UI.Banner(L.T("ui.intercepted"), Palette.Good);
            var look = new CharacterLook { outfit = Outfit.Officer, bottom = TraitColor.Black, skin = 1 };
            var start = Suspect.transform.position + (Player.transform.position - Suspect.transform.position).normalized * 7f;
            _officer = Crowd.Create(look, start, null, Rng);
            Crowd.Exempt.Add(_officer);
            _officer.Script();
            _officer.Say(L.T("npc.officer"), 3f, "npc.officer", 0.8f);
            var it = _officer.gameObject.AddComponent<Interactable>();
            it.promptKey = "prompt.officer";
            it.priority = 4;
            it.range = 2.8f;
            it.Available = () => Phase == MissionPhase.Submit;
            it.Action = () => PhoneRequested?.Invoke("submit");
            foreach (var e in Evidence.Items) e.selected = false;
            SetPhase(MissionPhase.Submit);
        }

        void TickOfficer()
        {
            _officerRepath -= Time.deltaTime;
            if (_officerRepath > 0 || _officer == null) return;
            _officerRepath = 0.4f;
            var target = Suspect.transform.position;
            if (Vector3.Distance(_officer.transform.position, target) > 2.2f) _officer.MoveTo(target, 6f);
            else { _officer.Stop(); _officer.Face(Player.transform.position); }
        }

        /// <summary>Hands the selected evidence to the officer and closes the case.</summary>
        public void Submit()
        {
            if (Phase != MissionPhase.Submit) return;
            _stats.relevantSubmitted = 0;
            _stats.irrelevantSubmitted = 0;
            foreach (var i in Evidence.Items)
            {
                if (!i.collected || !i.selected) continue;
                if (i.entry.relevant) _stats.relevantSubmitted++;
                else _stats.irrelevantSubmitted++;
            }
            _stats.resolved = _stats.relevantSubmitted >= Incident.minEvidence;
            if (_stats.resolved)
            {
                Suspect.Set(SuspectState.CaseCompleted);
                _reporter.Visual.SetExpression(Expression.Happy);
            }
            else _failKey = "fail.weakcase";
            Finish();
        }

        public void Fail(string key)
        {
            if (Phase == MissionPhase.Finished) return;
            _failKey = key;
            Chase.Stop();
            _stats.chaseSeconds = Chase.Elapsed;
            _stats.nearMisses = Chase.NearMisses;
            GameManager.Instance.UI.Banner(L.T(key), Palette.Bad);
            GameManager.Instance.Audio.Play(Sfx.Fail);
            Finish();
        }

        void Finish()
        {
            SetPhase(MissionPhase.Finished);
            Player.ControlEnabled = false;
            Player.Visual.SetPose(_stats.resolved ? CharacterPose.Cheer : CharacterPose.Sad);
            var gm = GameManager.Instance;
            var result = new MissionResult
            {
                incident = Incident, stats = _stats, daily = Request.daily, failKey = _failKey,
                score = ScoreCalculator.Calculate(_stats), reputationDelta = _repLoss, excuse = PickExcuse(gm)
            };
            StartCoroutine(Leave(result));
        }

        System.Collections.IEnumerator Leave(MissionResult result)
        {
            yield return new WaitForSecondsRealtime(1.6f); // also works if a window has paused the game
            GameManager.Instance.FinishMission(result);
        }

        ExcuseDefinition PickExcuse(GameManager gm)
        {
            var ids = Incident.excuseIds;
            var fresh = Array.FindAll(ids, i => !gm.Save.Data.excuses.Contains(i));
            var from = fresh.Length > 0 ? fresh : ids;
            return gm.Content.FindExcuse(from[Rng.Next(from.Length)]);
        }

        /// <summary>Where the navigation arrow points, or null when the player should look around.</summary>
        public Vector3? Objective()
        {
            switch (Phase)
            {
                case MissionPhase.Report: return _reporter.transform.position;
                case MissionPhase.Investigate:
                    if (Evidence.HasEnough && Evidence.CollectedRelevant >= _stats.relevantTotal) return null;
                    var e = Evidence.Nearest(Player.transform.position, Incident.isTutorial);
                    if (e == null) return null;
                    // Difficult cases only point at the zone until the player gets close.
                    if (Request.Difficulty <= 2 || Vector3.Distance(e.position, Player.transform.position) < 10) return e.position;
                    return map.Zone(e.entry.zone).transform.position;
                case MissionPhase.Confront: return Suspect.transform.position;
                case MissionPhase.Chase: return Suspect.TrackingLost ? (Vector3?)null : Suspect.transform.position;
                case MissionPhase.Submit: return _officer.transform.position;
                default: return null;
            }
        }
    }
}
