using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Boss ability with a readable wind-up, an effect, and a built-in counter.</summary>
    public abstract class SuspectAbility
    {
        protected readonly SuspectStateMachine S;
        protected float Until, WindupUntil;
        protected bool WindingUp;
        public bool Active { get; protected set; }
        public virtual bool ControlsMovement => WindingUp;

        protected SuspectAbility(SuspectStateMachine s) => S = s;

        public static SuspectAbility Create(SuspectAbilityType t, SuspectStateMachine s) => t switch
        {
            SuspectAbilityType.AccountSwitch => new AccountSwitchAbility(s),
            SuspectAbilityType.CrowdCamouflage => new CrowdCamouflageAbility(s),
            SuspectAbilityType.ConventionShortcut => new ConventionShortcutAbility(s),
            _ => null
        };

        protected static GameManager GM => GameManager.Instance;

        public void Begin()
        {
            if (!CanBegin()) { S.AbilityFinished(); return; }
            Active = true; WindingUp = true;
            WindupUntil = Time.time + S.Profile.abilityWindup;
            OnWindup();
        }

        public void Tick()
        {
            if (!Active) return;
            if (WindingUp)
            {
                if (Time.time < WindupUntil) return;
                WindingUp = false;
                Until = Time.time + S.Profile.abilityDuration;
                OnActivate();
                return;
            }
            OnTick();
            if (Active && Time.time > Until) { End(); if (S.State == SuspectState.Hide) S.Set(SuspectState.Flee); }
        }

        public void End()
        {
            if (!Active) return;
            Active = false; WindingUp = false;
            S.TrackingLost = false;
            OnEnd();
            S.AbilityFinished();
        }

        protected virtual bool CanBegin() => true;
        protected abstract void OnWindup();
        protected abstract void OnActivate();
        protected virtual void OnTick() { }
        protected virtual void OnEnd() { }
    }

    /// <summary>Boss 1. Swaps outfit and username and sends out decoy accounts. Tell: the accessory from the evidence never changes.</summary>
    public sealed class AccountSwitchAbility : SuspectAbility
    {
        readonly List<NPCController> _decoys = new List<NPCController>();
        int _alias;
        public AccountSwitchAbility(SuspectStateMachine s) : base(s) { }

        protected override void OnWindup()
        {
            S.Npc.Stop();
            S.Npc.Visual.SetPose(CharacterPose.Type);
            S.Npc.Say(L.T("boss.switch"), 1.6f);
            GM.Audio.Play(Sfx.Notify, 0.8f);
        }

        protected override void OnActivate()
        {
            var look = CharacterLook.Random(S.Rng);
            look.skin = S.Npc.Visual.Look.skin;
            look.accessory = S.Npc.Visual.Look.accessory;
            var pos = S.transform.position;
            GM.Pool.Burst(GM.Content.puff, pos + Vector3.up * 0.8f);
            GM.Audio.Play(Sfx.Puff);
            S.Npc.Visual.Apply(look);
            S.Npc.Visual.SetPose(CharacterPose.Locomotion);
            S.Npc.DisplayName = "@" + L.T("alias." + (1 + _alias++ % 5));
            S.TrackingLost = true;
            S.Burst(2.2f);
            S.Protect(1.6f);
            for (int i = 0; i < 3; i++)
            {
                var fake = look;
                do fake.accessory = (Accessory)(1 + S.Rng.Next(8)); while (fake.accessory == look.accessory);
                var d = S.Crowd.Create(fake, pos + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.8f, null, S.Rng);
                S.Crowd.Exempt.Add(d);
                d.Script();
                d.Visual.SetExpression(Expression.Panic);
                d.Agent.acceleration = 30;
                d.MoveTo(S.Map.AllPoints[S.Rng.Next(S.Map.AllPoints.Count)], S.Profile.fleeSpeed);
                GM.UI.Tag(d.transform, "@" + L.T("alias." + (1 + (_alias + i) % 5)), Palette.Muted, S.Profile.abilityDuration);
                _decoys.Add(d);
            }
            GM.UI.Tag(S.transform, S.Npc.DisplayName, Palette.Muted, S.Profile.abilityDuration);
            GM.UI.Toast(L.F("boss.switch.hint", L.Accessory(look.accessory)), Palette.Yellow, Sfx.Notify);
        }

        protected override void OnTick()
        {
            for (int i = _decoys.Count - 1; i >= 0; i--)
                if (_decoys[i] != null && Vector3.Distance(_decoys[i].transform.position, S.Player.transform.position) < 1.5f)
                {
                    GM.UI.Popup(_decoys[i].transform.position + Vector3.up * 2, L.T("pop.decoy"), Palette.Muted);
                    Pop(i);
                }
            if (_decoys.Count == 0) End();
        }

        void Pop(int i)
        {
            var d = _decoys[i];
            _decoys.RemoveAt(i);
            if (d == null || GM == null) return;
            GM.Pool.Burst(GM.Content.puff, d.transform.position + Vector3.up * 0.8f);
            GM.Audio.Play(Sfx.Puff, 1.3f, 0.6f);
            S.Crowd.Exempt.Remove(d);
            S.Crowd.Remove(d);
        }

        protected override void OnEnd()
        {
            for (int i = _decoys.Count - 1; i >= 0; i--) Pop(i);
            if (S.Npc.Visual.Pose == CharacterPose.Type) S.Npc.Visual.SetPose(CharacterPose.Locomotion);
        }
    }

    /// <summary>Boss 2. Flashes the camera and melts into a photo crowd. Tell: his flash keeps firing.</summary>
    public sealed class CrowdCamouflageAbility : SuspectAbility
    {
        readonly List<NPCController> _group = new List<NPCController>();
        float _nextFlash;
        public CrowdCamouflageAbility(SuspectStateMachine s) : base(s) { }

        protected override void OnWindup()
        {
            S.Npc.Stop();
            S.Npc.Face(S.Player.transform.position);
            S.Npc.Visual.SetPose(CharacterPose.Photo);
            S.Npc.Say(L.T("boss.flash"), 1.4f);
        }

        protected override void OnActivate()
        {
            GM.Audio.Play(Sfx.Shutter);
            GM.Pool.Burst(GM.Content.stars, S.transform.position + Vector3.up * 1.4f);
            if (S.DistanceToPlayer < 4.5f)
            {
                S.Player.Slow(0.45f, 1.4f);
                GM.UI.ScreenFlash(0.45f);
                GM.UI.Popup(S.Player.transform.position + Vector3.up * 2.2f, L.T("pop.flash"), Palette.Yellow);
            }
            // New camera gear: the accessory look stays, the top changes.
            var look = S.Npc.Visual.Look;
            look.top = (TraitColor)S.Rng.Next(Palette.TraitColorCount);
            S.Npc.Visual.Apply(look);

            Vector3 spot = S.transform.position;
            float best = float.MinValue;
            foreach (var p in S.Map.AllPoints)
            {
                float self = Vector3.Distance(p, S.transform.position), pl = Vector3.Distance(p, S.Player.transform.position);
                if (self < 5 || self > 18) continue;
                float score = pl - self * 0.7f;
                if (score > best) { best = score; spot = p; }
            }
            GM.Pool.Burst(GM.Content.puff, S.transform.position + Vector3.up * 0.8f);
            S.Npc.Warp(spot);
            S.TrackingLost = true;

            _group.Clear();
            foreach (var n in S.Crowd.Npcs)
            {
                if (n == S.Npc || n.Behaviour != NPCController.Mode.Wander || n.IsStunned) continue;
                _group.Add(n);
            }
            _group.Sort((a, b) => (a.transform.position - spot).sqrMagnitude.CompareTo((b.transform.position - spot).sqrMagnitude));
            if (_group.Count > 5) _group.RemoveRange(5, _group.Count - 5);
            for (int i = 0; i < _group.Count; i++)
            {
                var pos = spot + Quaternion.Euler(0, i * 72 + 30, 0) * Vector3.forward * 1.7f;
                _group[i].Warp(pos);
                _group[i].Stand(CharacterPose.Photo, spot);
            }
            S.Set(SuspectState.Hide);
            S.Npc.Stand(CharacterPose.Photo, S.Player.transform.position);
            GM.UI.Toast(L.T("boss.camo.hint"), Palette.Yellow, Sfx.Notify);
            _nextFlash = Time.time + 0.5f;
        }

        protected override void OnTick()
        {
            if (Time.time < _nextFlash) return;
            _nextFlash = Time.time + 1.1f;
            S.Npc.Visual.Flash();
            GM.Audio.Play(Sfx.Shutter, 1.1f, Mathf.Clamp01(1.2f - S.DistanceToPlayer / 20f));
            GM.Pool.Burst(GM.Content.stars, S.transform.position + Vector3.up * 1.5f);
        }

        protected override void OnEnd()
        {
            foreach (var n in _group) if (n != null) n.Wander();
            _group.Clear();
        }
    }

    /// <summary>Boss 3. Runs for a staff door and pops out elsewhere. Tell: both doors glow, and the player can use them too.</summary>
    public sealed class ConventionShortcutAbility : SuspectAbility
    {
        ShortcutDoor _door;
        float _moved;
        public ConventionShortcutAbility(SuspectStateMachine s) : base(s) { }
        public override bool ControlsMovement => Active;

        protected override bool CanBegin()
        {
            _door = null;
            float best = 24f;
            foreach (var d in S.Map.doors)
            {
                if (d.linked == null) continue;
                float self = Vector3.Distance(d.transform.position, S.transform.position);
                float pl = Vector3.Distance(d.transform.position, S.Player.transform.position);
                if (self < best && pl > 2.5f) { best = self; _door = d; }
            }
            return _door != null;
        }

        protected override void OnWindup()
        {
            S.Npc.Say(L.T("boss.door"), 1.8f);
            S.Protect(1.2f);
            _door.Highlight(9);
            _door.linked.Highlight(9);
            GM.Audio.Play(Sfx.Whistle, 1.3f, 0.5f);
            S.Npc.MoveTo(_door.Exit, S.CurrentSpeed);
        }

        protected override void OnActivate()
        {
            _moved = 0;
            Until = Time.time + 9;
            GM.UI.Toast(L.F("boss.door.hint", L.T(ZoneNameAt(_door.linked.transform.position))), Palette.Yellow, Sfx.Notify);
        }

        string ZoneNameAt(Vector3 p) { var z = S.Map.ZoneAt(p); return z != null ? z.NameKey : "zone.hall"; }

        protected override void OnTick()
        {
            _moved -= Time.deltaTime;
            if (_moved <= 0) { _moved = 0.4f; S.Npc.MoveTo(_door.Exit, S.CurrentSpeed * 1.05f); }
            if (Vector3.Distance(S.transform.position, _door.Exit) > 1.1f) return;
            _door.Effect();
            S.Npc.Warp(_door.linked.Exit);
            _door.linked.Effect();
            S.Burst(1.2f);
            End();
        }
    }
}
