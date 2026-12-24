using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Runs the pursuit: timers, escape gauge, interception, obstacles, music intensity and near-miss combo.</summary>
    public sealed class ChaseManager : MonoBehaviour
    {
        public const float InterceptRange = 2.3f;
        const float EscapeDistance = 19f, EscapeSeconds = 9f;

        IncidentManager _m;
        SuspectStateMachine _s;
        readonly List<GameObject> _barriers = new List<GameObject>();
        readonly List<CartMover> _carts = new List<CartMover>();
        float _comboUntil, _nextBarrier;

        public bool Running { get; private set; }
        public float Elapsed { get; private set; }
        public float Limit { get; private set; }
        public float Escape01 { get; private set; }
        public int NearMisses { get; private set; }
        public int Combo { get; private set; }
        public float Remaining => Mathf.Max(0, Limit - Elapsed);

        public event Action Intercepted;
        public event Action<string> Lost;

        public void Init(IncidentManager m, bool cartFrenzy)
        {
            _m = m;
            var content = GameManager.Instance.Content;
            foreach (var path in m.Map.cartPaths)
            {
                if (path.points.Length < 2) continue;
                var c = Instantiate(content.cart, path.points[0].position, Quaternion.identity, transform).GetComponent<CartMover>();
                c.Begin(path, cartFrenzy ? 4.6f : 2.4f, m.Player);
                _carts.Add(c);
            }
            m.Crowd.NearMiss += OnNearMiss;
        }

        public void Begin(SuspectStateMachine s, float limit)
        {
            _s = s; Limit = limit; Elapsed = 0; Escape01 = 0;
            Running = true;
            _m.Crowd.CountNearMisses = true;
            _nextBarrier = Time.time + 4;
            var gm = GameManager.Instance;
            gm.Audio.Music(MusicTrack.Chase);
            s.Changed += OnState;
            var it = s.gameObject.GetComponent<Interactable>() ?? s.gameObject.AddComponent<Interactable>();
            it.promptKey = "prompt.intercept";
            it.priority = 5;
            it.range = InterceptRange;
            it.Available = () => Running && s.CanIntercept;
            it.Action = Grab;
        }

        void Grab()
        {
            var gm = GameManager.Instance;
            var ab = _m.Abilities;
            if (!_s.TryIntercept(ab.Grip, InterceptRange * ab.RangeMultiplier)) return;
            gm.Audio.Play(Sfx.Intercept);
            _m.Camera.Shake(0.5f);
            _m.Camera.Punch(0.9f);
            var pos = _s.transform.position + Vector3.up * 2.3f;
            gm.Pool.Burst(gm.Content.stars, _s.transform.position + Vector3.up);
            gm.UI.Popup(pos, L.T(_s.Composure > 0 ? "pop.grab" : "pop.gotcha"), _s.Composure > 0 ? Palette.Orange : Palette.Good, 1.5f);
        }

        void OnState(SuspectState st)
        {
            if (st == SuspectState.Surrender) { Running = false; ClearBarriers(); }
            if (st != SuspectState.Intercepted) return;
            Stop();
            Intercepted?.Invoke();
        }

        public void Stop()
        {
            Running = false;
            _m.Crowd.CountNearMisses = false;
            ClearBarriers();
            GameManager.Instance.Audio.SetMusicPitch(1);
            if (_s != null) _s.Changed -= OnState;
        }

        void Update()
        {
            if (!Running) return;
            Elapsed += Time.deltaTime;
            float d = _s.DistanceToPlayer;
            var it = _s.GetComponent<Interactable>();
            if (it != null) it.range = InterceptRange * _m.Abilities.RangeMultiplier;
            // A hidden suspect cannot also be running out the escape gauge: that would be unfair.
            bool far = d > EscapeDistance && _s.State == SuspectState.Flee && !_s.TrackingLost;
            Escape01 = Mathf.Clamp01(Escape01 + (far ? 1f : -1.6f) * Time.deltaTime / EscapeSeconds);
            if (Time.time > _comboUntil) Combo = 0;
            GameManager.Instance.Audio.SetMusicPitch(1f + 0.12f * Mathf.InverseLerp(12f, 2f, d));
            if (Time.time > _nextBarrier) { _nextBarrier = Time.time + 9; MoveBarriers(); }
            if (Elapsed >= Limit) { Stop(); Lost?.Invoke("fail.chasetime"); }
            else if (Escape01 >= 1) { Stop(); Lost?.Invoke("fail.escaped"); }
        }

        void OnNearMiss(NPCController npc)
        {
            NearMisses++;
            Combo++;
            _comboUntil = Time.time + 3.5f;
            var gm = GameManager.Instance;
            gm.Audio.Play(Sfx.NearMiss, 1 + Combo * 0.06f, 0.7f);
            gm.UI.Popup(npc.transform.position + Vector3.up * 2.1f, L.T("pop.near" + (1 + NearMisses % 3)) + (Combo > 1 ? " x" + Combo : ""), Palette.Yellow, 0.9f);
        }

        /// <summary>Temporarily blocks a few aisles. Never close to the player or suspect.</summary>
        void MoveBarriers()
        {
            ClearBarriers();
            var pts = _m.Map.blockPoints;
            if (pts.Length == 0) return;
            for (int k = 0; k < 2; k++)
            {
                var p = pts[_m.Rng.Next(pts.Length)];
                if (Vector3.Distance(p.position, _m.Player.transform.position) < 6 || Vector3.Distance(p.position, _s.transform.position) < 4) continue;
                _barriers.Add(Instantiate(GameManager.Instance.Content.barrier, p.position, p.rotation, transform));
            }
        }

        void ClearBarriers()
        {
            foreach (var b in _barriers) if (b != null) Destroy(b);
            _barriers.Clear();
        }
    }
}
