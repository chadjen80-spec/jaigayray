using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Six configurable abilities. One is equipped at a time and switching in the field is free.</summary>
    public sealed class AbilityManager : MonoBehaviour
    {
        readonly Dictionary<AbilityType, float> _ready = new Dictionary<AbilityType, float>();
        List<AbilityType> _unlocked;
        IncidentManager _m;
        NPCController _backup;
        float _backupUntil, _gripUntil, _backupRepath;

        public AbilityType Equipped { get; private set; }
        public IReadOnlyList<AbilityType> Unlocked => _unlocked;
        public int Grip { get; private set; } = 1;
        public float RangeMultiplier => Time.time < _gripUntil ? 1.5f : 1f;
        public bool LawyerActive { get; private set; }
        public int Uses { get; private set; }

        public void Init(IncidentManager m)
        {
            _m = m;
            _unlocked = GameManager.Instance.Progression.UnlockedAbilities();
            Equipped = GameManager.Instance.Save.Data.equipped;
        }

        public float Cooldown01(AbilityType t)
        {
            var def = GameManager.Instance.Content.FindAbility(t);
            float cd = def.CooldownAt(LevelOf(t));
            return _ready.TryGetValue(t, out var r) ? Mathf.Clamp01((r - Time.time) / cd) : 0;
        }

        static int LevelOf(AbilityType t) => Mathf.Max(1, GameManager.Instance.Progression.AbilityLevelOf(t));

        public void Equip(AbilityType t)
        {
            if (!_unlocked.Contains(t)) return;
            Equipped = t;
            GameManager.Instance.Save.Data.equipped = t;
            GameManager.Instance.Audio.Play(Sfx.Click);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm.State.IsPaused || _m == null) return;
            int slot = gm.Input.SlotPressed();
            if (slot == -2) Equip(_unlocked[(_unlocked.IndexOf(Equipped) + 1) % _unlocked.Count]);
            else if (slot >= 0 && slot != (int)Equipped) Equip((AbilityType)slot);
            if (gm.Input.Down(GameAction.Ability) && _m.Player.ControlEnabled) Use(Equipped);
            if (Time.time > _gripUntil) Grip = 1;
            TickBackup();
        }

        public bool Use(AbilityType t)
        {
            var gm = GameManager.Instance;
            if (Cooldown01(t) > 0) return false;
            var def = gm.Content.FindAbility(t);
            int lv = LevelOf(t);
            var pos = _m.Player.transform.position + Vector3.up * 2.3f;
            bool chase = _m.Phase == MissionPhase.Chase;
            switch (t)
            {
                case AbilityType.SprintBurst:
                    _m.Player.Boost(def.power, def.DurationAt(lv));
                    gm.Audio.Play(Sfx.Dash, 1.3f);
                    gm.Pool.Burst(gm.Content.dust, _m.Player.transform.position);
                    break;
                case AbilityType.StopShout:
                    if (!chase) return Deny("abi.need.chase");
                    if (_m.Suspect.DistanceToPlayer > def.power * (1 + 0.15f * (lv - 1))) return Deny("abi.need.closer");
                    _m.Suspect.Interrupt(def.DurationAt(lv));
                    gm.Audio.Play(Sfx.Shout);
                    _m.Camera.Shake(0.35f);
                    break;
                case AbilityType.CallBackup:
                    if (!chase) return Deny("abi.need.chase");
                    SpawnBackup(def.DurationAt(lv));
                    gm.Audio.Play(Sfx.Whistle);
                    break;
                case AbilityType.EvidenceSense:
                    if (chase) _m.Suspect.Reveal();
                    else if (_m.Phase == MissionPhase.Investigate) _m.Evidence.Highlight(def.DurationAt(lv));
                    else return Deny("abi.need.investigate");
                    gm.Audio.Play(Sfx.Notify, 1.4f);
                    break;
                case AbilityType.FirmGrip:
                    if (!chase) return Deny("abi.need.chase");
                    Grip = 2;
                    _gripUntil = Time.time + def.DurationAt(lv);
                    gm.Audio.Play(Sfx.Unlock);
                    break;
                case AbilityType.Lawyer:
                    if (LawyerActive || _m.Phase != MissionPhase.Investigate) return Deny("abi.need.investigate");
                    LawyerActive = true;
                    _m.Evidence.ValidateAll();
                    gm.Audio.Play(Sfx.Unlock);
                    gm.UI.Toast(L.T("abi.lawyer.on"), Palette.Good, Sfx.Notify);
                    break;
            }
            gm.UI.Popup(pos, L.T("abi." + t + ".s"), def.color, 1.2f);
            _ready[t] = Time.time + def.CooldownAt(lv);
            Uses++;
            return true;
        }

        bool Deny(string key)
        {
            GameManager.Instance.UI.Popup(_m.Player.transform.position + Vector3.up * 2.3f, L.T(key), Palette.Muted, 0.8f);
            return false;
        }

        public void ReduceLawyerPenalty() => LawyerActive = false;

        void SpawnBackup(float seconds)
        {
            DismissBackup();
            var look = new CharacterLook { outfit = Outfit.RescueVest, bottom = TraitColor.Black, hairStyle = 3, hair = TraitColor.Black, skin = 2 };
            _backup = _m.Crowd.Create(look, _m.Player.transform.position - _m.Player.transform.forward * 1.5f, null, _m.Rng);
            _m.Crowd.Exempt.Add(_backup);
            _backup.Script();
            _backup.Agent.acceleration = 30;
            _backup.Visual.SetExpression(Expression.Angry);
            _backup.Say(L.T("npc.backup"), 2, "npc.backup", 0.85f);
            _backupUntil = Time.time + seconds;
        }

        void TickBackup()
        {
            if (_backup == null) return;
            if (Time.time > _backupUntil || _m.Phase != MissionPhase.Chase) { DismissBackup(); return; }
            _backupRepath -= Time.deltaTime;
            if (_backupRepath <= 0) { _backupRepath = 0.3f; _backup.MoveTo(_m.Suspect.transform.position, 7.4f); }
            if (Vector3.Distance(_backup.transform.position, _m.Suspect.transform.position) < 2.6f) _m.Suspect.SlowDown(0.68f, 0.4f);
        }

        void DismissBackup()
        {
            if (_backup == null) return;
            var gm = GameManager.Instance;
            gm.Pool.Burst(gm.Content.puff, _backup.transform.position + Vector3.up * 0.8f);
            _m.Crowd.Exempt.Remove(_backup);
            _m.Crowd.Remove(_backup);
            _backup = null;
        }
    }
}
