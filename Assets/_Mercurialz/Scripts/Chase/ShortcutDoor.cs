using UnityEngine;

namespace Mercurialz
{
    /// <summary>Staff-only door pair. Boss 3 uses these, and so can the player: that is the counterplay.</summary>
    public sealed class ShortcutDoor : MonoBehaviour
    {
        public ShortcutDoor linked;
        public Renderer glow;
        float _glowUntil;
        MaterialPropertyBlock _b;
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        public Vector3 Exit => transform.position + transform.forward * 1.3f;

        void Start()
        {
            var it = GetComponent<Interactable>();
            it.promptKey = "prompt.door";
            it.Action = () =>
            {
                var m = IncidentManager.Instance;
                if (m == null || linked == null) return;
                Effect();
                m.Player.Teleport(linked.Exit);
                linked.Effect();
            };
        }

        public void Effect()
        {
            var gm = GameManager.Instance;
            gm.Pool.Burst(gm.Content.puff, Exit + Vector3.up * 0.8f);
            gm.Audio.Play(Sfx.Door);
        }

        public void Highlight(float seconds) => _glowUntil = Time.time + seconds;

        void Update()
        {
            if (glow == null) return;
            bool on = Time.time < _glowUntil;
            if (!on && _b == null) return;
            _b ??= new MaterialPropertyBlock();
            _b.SetFloat(FlashId, on ? 0.4f + 0.4f * Mathf.Sin(Time.time * 14) : 0);
            glow.SetPropertyBlock(_b);
            if (!on) { glow.SetPropertyBlock(null); _b = null; }
        }
    }
}
