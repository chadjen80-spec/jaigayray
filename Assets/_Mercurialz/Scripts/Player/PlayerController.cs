using UnityEngine;

namespace Mercurialz
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public const float BaseRun = 4.9f, BaseSprint = 7.5f, DashSpeed = 16f, DashTime = 0.2f;

        [SerializeField] CharacterVisual visual;
        CharacterController _cc;
        Vector3 _velocity, _dashDir;
        float _dashUntil, _dashReady, _stunUntil, _slowUntil, _slowFactor = 1, _boostUntil, _boost = 1, _exhaustedUntil;
        float _speedMul = 1, _staminaMul = 1, _dashMul = 1;

        public CharacterVisual Visual { get => visual; set => visual = value; }
        public float Stamina { get; private set; } = 100;
        public float MaxStamina => 100 * _staminaMul;
        public float Speed { get; private set; }
        public Vector3 Velocity => _velocity;
        public bool ControlEnabled { get; set; } = true;
        public bool IsSprinting { get; private set; }
        public bool IsDashing => Time.time < _dashUntil;
        public bool IsStunned => Time.time < _stunUntil;
        public float DashCooldown01 => Mathf.Clamp01((_dashReady - Time.time) / DashCooldown);
        public float DashCooldown => 2.4f / _dashMul;
        public float Friction { get; set; } = 16f; // lowered by the "waxed floor" modifier

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (visual == null) visual = GetComponentInChildren<CharacterVisual>();
        }

        public void Setup(CharacterLook look, float speed, float stamina, float dash)
        {
            _speedMul = speed; _staminaMul = stamina; _dashMul = dash;
            Stamina = MaxStamina;
            visual.Apply(look);
            visual.Footstep = () => GameManager.Instance.Audio.Play(Sfx.Step, IsSprinting ? 1.25f : 1f, 0.5f);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State.IsPaused) return;
            float dt = Time.deltaTime;
            var input = ControlEnabled && !IsStunned ? gm.Input.Move : Vector2.zero;
            // The camera yaw is a fixed 45 degrees, so screen-up is world (+X,+Z).
            var wish = Quaternion.Euler(0, IsometricCameraController.Yaw, 0) * new Vector3(input.x, 0, input.y);

            bool boosted = Time.time < _boostUntil;
            bool wantSprint = gm.Input.Sprint && wish.sqrMagnitude > 0.05f && ControlEnabled;
            if (Stamina <= 0.5f && wantSprint) _exhaustedUntil = Time.time + 0.9f;
            IsSprinting = wantSprint && Time.time > _exhaustedUntil && (Stamina > 0.5f || boosted);
            if (IsSprinting && !boosted) Stamina = Mathf.Max(0, Stamina - 15f * dt);
            else Stamina = Mathf.Min(MaxStamina, Stamina + (wish.sqrMagnitude > 0.05f ? 13f : 22f) * dt);

            if (ControlEnabled && !IsStunned && gm.Input.Down(GameAction.Dash)) TryDash(wish);

            Vector3 target;
            if (IsDashing) target = _dashDir * DashSpeed;
            else
            {
                float sp = (IsSprinting ? BaseSprint : BaseRun) * _speedMul;
                if (boosted) sp *= _boost;
                if (Time.time < _slowUntil) sp *= _slowFactor;
                target = wish * sp;
            }
            _velocity = IsDashing ? target : Vector3.Lerp(_velocity, target, 1 - Mathf.Exp(-Friction * dt));
            _cc.Move((_velocity + Vector3.down * 4f) * dt);
            if (transform.position.y > 0.12f || transform.position.y < -0.12f)
            {
                var p = transform.position; p.y = 0;
                _cc.enabled = false; transform.position = p; _cc.enabled = true;
            }

            Speed = _velocity.magnitude;
            if (Speed > 0.4f && !IsStunned)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_velocity), 1 - Mathf.Exp(-16 * dt));
            visual.Tick(dt, Speed);
        }

        void TryDash(Vector3 wish)
        {
            if (Time.time < _dashReady || Stamina < 10) return;
            _dashDir = wish.sqrMagnitude > 0.05f ? wish.normalized : transform.forward;
            _dashUntil = Time.time + DashTime;
            _dashReady = Time.time + DashCooldown;
            Stamina -= 10;
            var gm = GameManager.Instance;
            gm.Audio.Play(Sfx.Dash);
            gm.Pool.Burst(gm.Content.dust, transform.position + Vector3.up * 0.2f);
        }

        public void Boost(float factor, float seconds) { _boost = factor; _boostUntil = Time.time + seconds; Stamina = Mathf.Min(MaxStamina, Stamina + 25); }
        public void Slow(float factor, float seconds) { _slowFactor = factor; _slowUntil = Time.time + seconds; }

        public void Stun(float seconds)
        {
            if (IsStunned) return;
            _stunUntil = Time.time + seconds;
            _velocity = Vector3.zero;
            visual.SetPose(CharacterPose.Stumble);
            visual.SetExpression(Expression.Panic, seconds + 0.3f);
        }

        public void Teleport(Vector3 pos)
        {
            pos.y = 0;
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            _velocity = Vector3.zero;
        }
    }
}
