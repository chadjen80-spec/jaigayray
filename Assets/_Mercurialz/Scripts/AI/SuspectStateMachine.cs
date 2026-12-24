using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Finite state machine for the suspect: blends in, panics, flees, uses a boss ability, then surrenders.</summary>
    public sealed class SuspectStateMachine : MonoBehaviour
    {
        NPCController _npc;
        SuspectProfile _profile;
        PlayerController _player;
        WorldMap _map;
        CrowdManager _crowd;
        System.Random _rng;
        SuspectAbility _ability;
        float _stateTime, _repath, _abilityReady, _burstUntil, _interruptUntil, _invulnerableUntil, _slowUntil, _slow = 1, _speedMul = 1, _fleeStart, _nextLine;
        int _line;

        public SuspectState State { get; private set; } = SuspectState.Idle;
        public event Action<SuspectState> Changed;
        public NPCController Npc => _npc;
        public SuspectProfile Profile => _profile;
        public PlayerController Player => _player;
        public WorldMap Map => _map;
        public CrowdManager Crowd => _crowd;
        public System.Random Rng => _rng;
        public int Composure { get; private set; }
        public int MaxComposure { get; private set; }
        /// <summary>HUD tracking is lost while a disguise or hiding spot works.</summary>
        public bool TrackingLost { get; set; }
        public int AbilityUses { get; private set; }
        public bool IsInterrupted => Time.time < _interruptUntil;
        public bool ReadyToConfront { get; set; }
        public float StateTime => _stateTime;
        public float DistanceToPlayer => Vector3.Distance(transform.position, _player.transform.position);
        public bool CanIntercept => (State == SuspectState.Flee || State == SuspectState.Hide) && Time.time > _invulnerableUntil;

        public void Init(SuspectProfile profile, PlayerController player, WorldMap map, CrowdManager crowd, System.Random rng, float speedMul)
        {
            _npc = GetComponent<NPCController>();
            _profile = profile; _player = player; _map = map; _crowd = crowd; _rng = rng; _speedMul = speedMul;
            Composure = MaxComposure = Mathf.Max(1, profile.composure);
            _ability = SuspectAbility.Create(profile.ability, this);
        }

        public bool Set(SuspectState s)
        {
            if (!SuspectTransitions.CanTransition(State, s)) return false;
            State = s;
            _stateTime = 0;
            Enter(s);
            Changed?.Invoke(s);
            return true;
        }

        void Enter(SuspectState s)
        {
            var gm = GameManager.Instance;
            switch (s)
            {
                case SuspectState.Suspicious:
                    _npc.Stand(CharacterPose.Sneak);
                    _npc.Visual.SetExpression(Expression.Smug);
                    break;
                case SuspectState.Alert:
                    _npc.Script();
                    _npc.Stop();
                    _npc.Face(_player.transform.position);
                    _npc.Visual.SetPose(CharacterPose.Stumble);
                    _npc.Visual.SetExpression(Expression.Panic);
                    gm.Audio.Play(Sfx.Alert);
                    gm.UI.Popup(transform.position + Vector3.up * 2.4f, "!!", Palette.Bad, 1.5f);
                    SayLine();
                    break;
                case SuspectState.Flee:
                    _npc.Script();
                    _npc.Agent.acceleration = 30;
                    _npc.Agent.angularSpeed = 900;
                    _npc.Agent.autoBraking = false;
                    _npc.Visual.SetExpression(Expression.Panic);
                    if (_fleeStart <= 0)
                    {
                        // A short head start so the chase always opens with a run, never with an instant grab.
                        _fleeStart = Time.time;
                        _invulnerableUntil = Time.time + 2f;
                        _burstUntil = Time.time + _profile.burstDuration + 1f;
                        _abilityReady = Time.time + _profile.abilityCooldown * 0.45f;
                    }
                    _burstUntil = Mathf.Max(_burstUntil, Time.time + _profile.burstDuration);
                    _repath = 0;
                    break;
                case SuspectState.Surrender:
                    _ability?.End();
                    TrackingLost = false;
                    _npc.Stop();
                    _npc.Stand(CharacterPose.Surrender, _player.transform.position);
                    _npc.Visual.SetExpression(Expression.Sad);
                    gm.Pool.Burst(gm.Content.stars, transform.position + Vector3.up * 1.4f);
                    break;
            }
        }

        public void SayLine()
        {
            _nextLine = Time.time + 6f;
            string key = _line == 0 ? _profile.SignatureKey : _profile.LineKey(_line);
            _line++;
            _npc.Say(L.T(key), 2.6f, key, 1.15f);
        }

        void Update()
        {
            if (_profile == null) return;
            _stateTime += Time.deltaTime;
            switch (State)
            {
                case SuspectState.Idle:
                case SuspectState.Wander:
                case SuspectState.Interact: TickBlendIn(); break;
                case SuspectState.Suspicious: if (DistanceToPlayer > 7f) { Set(SuspectState.Wander); _npc.Wander(); } break;
                case SuspectState.Alert: if (_stateTime > 0.55f) Set(SuspectState.Flee); break;
                case SuspectState.Flee: TickFlee(); break;
                case SuspectState.Hide: _ability?.Tick(); break;
                case SuspectState.Surrender: if (_stateTime > 1.2f) Set(SuspectState.Intercepted); break;
            }
        }

        void TickBlendIn()
        {
            if (ReadyToConfront && DistanceToPlayer < 4f) { Set(SuspectState.Suspicious); return; }
            if (_stateTime < 5f) return;
            // Alternate between strolling and the profile's tell-tale habit.
            if (State == SuspectState.Wander) { Set(SuspectState.Interact); _npc.Stand(_profile.idlePose); }
            else { Set(SuspectState.Wander); _npc.Wander(); }
        }

        void TickFlee()
        {
            if (_ability != null)
            {
                _ability.Tick();
                if (State != SuspectState.Flee) return;
                if (!_ability.Active && Time.time > _abilityReady && !IsInterrupted) { _ability.Begin(); if (_ability.Active) AbilityUses++; if (State != SuspectState.Flee) return; }
            }
            if (Time.time > _nextLine && DistanceToPlayer < 9) SayLine();
            if (IsInterrupted) { _npc.Agent.velocity = Vector3.zero; return; }
            if (_ability != null && _ability.ControlsMovement) return;

            _repath -= Time.deltaTime;
            bool arrived = !_npc.Agent.pathPending && _npc.Agent.remainingDistance < 1.6f;
            if (_repath <= 0 || arrived)
            {
                _repath = 0.7f;
                _npc.MoveTo(PickFleePoint(), CurrentSpeed);
            }
            _npc.Agent.speed = CurrentSpeed;
        }

        public float CurrentSpeed
        {
            get
            {
                float s = (Time.time < _burstUntil ? _profile.burstSpeed : _profile.fleeSpeed) * _speedMul;
                // Slowly runs out of breath, so a persistent player always gets a chance.
                s *= Mathf.Lerp(1f, 0.82f, Mathf.InverseLerp(20f, 75f, Time.time - _fleeStart));
                if (Time.time < _slowUntil) s *= _slow;
                return s;
            }
        }

        Vector3 PickFleePoint()
        {
            var me = transform.position;
            var away = (me - _player.transform.position); away.y = 0; away.Normalize();
            var heading = _npc.Agent.velocity; heading.y = 0;
            var best = me + away * 6;
            float bestScore = float.MinValue;
            foreach (var p in _map.AllPoints)
            {
                var to = p - me; to.y = 0;
                float d = to.magnitude;
                if (d < 4f || d > 26f) continue;
                var dir = to / d;
                float score = Vector3.Dot(dir, away) * 9f
                              + Vector3.Distance(p, _player.transform.position) * 0.35f
                              - d * 0.12f
                              + (heading.sqrMagnitude > 1 ? Vector3.Dot(dir, heading.normalized) * 3f : 0)
                              + (float)_rng.NextDouble() * 2f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        /// <summary>Returns true when the grab connects. The suspect may still wriggle free.</summary>
        public bool TryIntercept(int grip, float range)
        {
            if (!CanIntercept || DistanceToPlayer > range) return false;
            Composure -= Mathf.Max(1, grip);
            _npc.Visual.Flash();
            if (Composure <= 0)
            {
                Composure = 0;
                Set(SuspectState.Surrender);
                return true;
            }
            // Wriggles free: the player stumbles for a moment while the suspect gains ground.
            _invulnerableUntil = Time.time + 1.8f;
            _burstUntil = Time.time + _profile.burstDuration + 0.9f;
            _player.Slow(0.3f, 1.3f);
            _ability?.End();
            if (State == SuspectState.Hide) Set(SuspectState.Flee);
            // Bosses answer every escape with their signature trick.
            _abilityReady = Time.time + 1.5f;
            _repath = 0;
            SayLine();
            return true;
        }

        public void Interrupt(float seconds)
        {
            _ability?.End();
            if (State == SuspectState.Hide) Set(SuspectState.Flee);
            _interruptUntil = Time.time + seconds;
            _burstUntil = 0;
            _npc.Stop();
            _npc.Visual.SetPose(CharacterPose.Stumble);
        }

        public void SlowDown(float factor, float seconds) { _slow = factor; _slowUntil = Time.time + seconds; }
        /// <summary>Keeps a boss trick from being cancelled on the very frame it starts.</summary>
        public void Protect(float seconds) => _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + seconds);
        public void Burst(float seconds) => _burstUntil = Time.time + seconds;
        public void AbilityFinished() => _abilityReady = Time.time + _profile.abilityCooldown;

        /// <summary>Cancels a disguise or hiding spot, used by the evidence-sense ability.</summary>
        public void Reveal()
        {
            _ability?.End();
            TrackingLost = false;
            if (State == SuspectState.Hide) Set(SuspectState.Flee);
        }

        void OnDestroy() => _ability?.End();
    }
}
