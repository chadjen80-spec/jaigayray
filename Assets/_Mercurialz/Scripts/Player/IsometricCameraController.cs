using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Orthographic 40/45 degree follow camera with zoom, shake, look-ahead and foreground fading.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraController : MonoBehaviour
    {
        public const float Pitch = 40f, Yaw = 45f, Distance = 40f;
        public const float MinZoom = 6f, MaxZoom = 13f;

        [SerializeField] Transform target;
        Camera _cam;
        Vector3 _focus, _lead;
        float _shake, _zoom = 8.5f, _punch;
        readonly RaycastHit[] _hits = new RaycastHit[12];
        readonly List<ObstructionFader> _faded = new List<ObstructionFader>();

        public Camera Camera => _cam;
        public Rect Bounds { get; set; } = new Rect(-100, -100, 200, 200);

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0);
            if (GameManager.Instance != null) _zoom = Mathf.Clamp(GameManager.Instance.Save.Data.settings.zoom, MinZoom, MaxZoom);
        }

        public void Follow(Transform t)
        {
            target = t;
            _focus = t.position;
            Place();
        }

        public void Shake(float amount)
        {
            if (GameManager.Instance == null || GameManager.Instance.Save.Data.settings.cameraShake) _shake = Mathf.Max(_shake, amount);
        }

        /// <summary>Brief zoom-in for impact moments.</summary>
        public void Punch(float amount) => _punch = amount;

        void LateUpdate()
        {
            if (target == null) return;
            var gm = GameManager.Instance;
            float dt = Time.deltaTime;
            if (gm != null && !gm.State.IsPaused)
            {
                float z = gm.Input.Zoom;
                if (Mathf.Abs(z) > 0.01f)
                {
                    _zoom = Mathf.Clamp(_zoom - z * 0.6f, MinZoom, MaxZoom);
                    gm.Save.Data.settings.zoom = _zoom;
                }
            }
            var pc = target.GetComponent<PlayerController>();
            var lead = pc != null ? Vector3.ClampMagnitude(pc.Velocity * 0.22f, 2f) : Vector3.zero;
            _lead = Vector3.Lerp(_lead, lead, 1 - Mathf.Exp(-3 * dt));
            var want = target.position + _lead;
            want.x = Mathf.Clamp(want.x, Bounds.xMin, Bounds.xMax);
            want.z = Mathf.Clamp(want.z, Bounds.yMin, Bounds.yMax);
            _focus = Vector3.Lerp(_focus, want, 1 - Mathf.Exp(-9 * dt));
            _shake = Mathf.MoveTowards(_shake, 0, dt * 1.6f);
            _punch = Mathf.MoveTowards(_punch, 0, dt * 4f);
            Place();
            FadeObstructions();
        }

        void Place()
        {
            float aspectFix = Mathf.Max(1f, 1.6f / Mathf.Max(0.5f, _cam.aspect)); // keeps narrow windows playable
            // Phones get a closer view, because everything is physically smaller there.
            float touch = GameManager.Instance != null && GameManager.Instance.Input.UsingTouch ? 0.8f : 1f;
            _cam.orthographicSize = _zoom * aspectFix * touch - _punch;
            var shake = _shake > 0 ? transform.rotation * new Vector3(Mathf.PerlinNoise(Time.time * 32, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 32) - 0.5f, 0) * _shake : Vector3.zero;
            transform.position = _focus + Vector3.up * 0.8f - transform.forward * Distance + shake;
        }

        void FadeObstructions()
        {
            foreach (var f in _faded) f.Hidden = false;
            _faded.Clear();
            var from = target.position + Vector3.up * 1f;
            int n = Physics.SphereCastNonAlloc(from, 0.5f, -transform.forward, _hits, 30f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var f = _hits[i].collider.GetComponentInParent<ObstructionFader>();
                if (f == null) continue;
                f.Hidden = true;
                f.enabled = true;
                _faded.Add(f);
            }
        }
    }
}
