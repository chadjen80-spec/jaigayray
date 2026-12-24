using UnityEngine;
using UnityEngine.AI;

namespace Mercurialz
{
    /// <summary>Attendee, candidate, officer or teammate. Decisions are ticked by CrowdManager on a budget.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NPCController : MonoBehaviour
    {
        public enum Mode { Wander, Stand, Scripted }

        [SerializeField] CharacterVisual visual;
        NavMeshAgent _agent;
        ZoneMarker _zone;
        System.Random _rng;
        float _nextDecision, _stunUntil;
        Vector3 _faceDir;
        CharacterPose _standPose;
        bool _onScreen = true;

        public CharacterVisual Visual { get => visual; set => visual = value; }
        public NavMeshAgent Agent => _agent;
        public Mode Behaviour { get; private set; }
        public string DisplayName { get; set; }
        public float BaseSpeed { get; set; } = 1.9f;
        public bool IsStunned => Time.time < _stunUntil;
        public float NextBump { get; set; }
        public float NextNearMiss { get; set; }

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (visual == null) visual = GetComponentInChildren<CharacterVisual>();
        }

        public void Setup(CharacterLook look, Vector3 pos, ZoneMarker zone, System.Random rng)
        {
            _rng = rng; _zone = zone;
            WorldMap.Snap(pos, out pos, 5);
            _agent.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, rng.Next(360), 0);
            _agent.enabled = true;
            _agent.speed = BaseSpeed;
            visual.Apply(look);
            Behaviour = Mode.Wander;
            _nextDecision = Time.time + (float)rng.NextDouble() * 4;
        }

        public void Stand(CharacterPose pose, Vector3? lookAt = null)
        {
            Behaviour = Mode.Stand;
            _standPose = pose;
            Stop();
            visual.SetPose(pose);
            if (lookAt.HasValue) Face(lookAt.Value);
        }

        public void Script() { Behaviour = Mode.Scripted; visual.SetPose(CharacterPose.Locomotion); }
        public void Wander() { Behaviour = Mode.Wander; visual.SetPose(CharacterPose.Locomotion); }

        public void Face(Vector3 worldPos)
        {
            _faceDir = worldPos - transform.position;
            _faceDir.y = 0;
        }

        public void Stop() { if (_agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.ResetPath(); }

        public bool MoveTo(Vector3 p, float speed)
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return false;
            _faceDir = Vector3.zero;
            _agent.speed = speed;
            return _agent.SetDestination(p);
        }

        public void Warp(Vector3 p)
        {
            WorldMap.Snap(p, out p, 4);
            _agent.Warp(p);
        }

        /// <summary>Wander decision, called on the crowd manager's time slice.</summary>
        public void Think()
        {
            if (Behaviour != Mode.Wander || _zone == null || Time.time < _nextDecision || IsStunned || !_agent.isOnNavMesh) return;
            if (_agent.hasPath && _agent.remainingDistance > 0.6f && Time.time < _nextDecision + 12) return;
            _nextDecision = Time.time + 2.5f + (float)_rng.NextDouble() * 5;
            double roll = _rng.NextDouble();
            if (roll < 0.62) { visual.SetPose(CharacterPose.Locomotion); MoveTo(_zone.RandomPoint(_rng), BaseSpeed); }
            else
            {
                Stop();
                visual.SetPose(roll < 0.72 ? CharacterPose.Showoff : roll < 0.82 ? CharacterPose.Photo : roll < 0.92 ? CharacterPose.Talk : CharacterPose.Type);
            }
        }

        public void Stumble()
        {
            _stunUntil = Time.time + 1.1f;
            Stop();
            visual.SetPose(CharacterPose.Stumble);
            visual.SetExpression(Expression.Panic, 1.6f);
        }

        /// <summary>Gently makes room when someone walks through.</summary>
        public void Nudge(Vector3 offset) { if (_agent.isOnNavMesh) _agent.Move(offset); }

        public void Say(string text, float seconds = 2.6f, string voiceKey = null, float pitch = 1f)
        {
            var gm = GameManager.Instance;
            gm.UI.Bubble(transform, text, seconds);
            if (voiceKey != null) gm.Audio.Speak(voiceKey, pitch);
        }

        public void SetOnScreen(bool on) => _onScreen = on;

        void Update()
        {
            float dt = Time.deltaTime;
            float speed = _agent.velocity.magnitude;
            if (speed > 0.15f)
            {
                if (visual.Pose != CharacterPose.Stumble && visual.Pose != CharacterPose.Locomotion && Behaviour != Mode.Stand) visual.SetPose(CharacterPose.Locomotion);
            }
            else if (_faceDir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_faceDir), 1 - Mathf.Exp(-10 * dt));
            if (Behaviour == Mode.Stand && !IsStunned && visual.Pose == CharacterPose.Locomotion && speed < 0.15f) visual.SetPose(_standPose);
            if (_onScreen) visual.Tick(dt, speed);
        }
    }
}
