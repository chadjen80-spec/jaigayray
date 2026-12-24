using UnityEngine;

namespace Mercurialz
{
    /// <summary>Merchandise cart on a fixed loop. Clipping it trips the player for a moment.</summary>
    public sealed class CartMover : MonoBehaviour
    {
        Transform[] _path;
        int _i;
        float _speed, _wait, _hitReady;
        PlayerController _player;

        public void Begin(CartPath path, float speed, PlayerController player)
        {
            _path = path.points; _speed = speed; _player = player;
            transform.position = _path[0].position;
            _i = 1 % _path.Length;
        }

        public void SetSpeed(float s) => _speed = s;

        void Update()
        {
            if (_path == null || _path.Length < 2) return;
            if (_wait > 0) { _wait -= Time.deltaTime; return; }
            var to = _path[_i].position - transform.position;
            to.y = 0;
            float step = _speed * Time.deltaTime;
            if (to.magnitude <= step) { _i = (_i + 1) % _path.Length; _wait = 0.5f; return; }
            transform.position += to.normalized * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 8 * Time.deltaTime);

            if (_player == null || Time.time < _hitReady) return;
            var local = transform.InverseTransformPoint(_player.transform.position);
            if (Mathf.Abs(local.x) < 0.95f && Mathf.Abs(local.z) < 1.25f)
            {
                _hitReady = Time.time + 2.5f;
                var gm = GameManager.Instance;
                _player.Stun(0.6f);
                gm.Audio.Play(Sfx.Bump);
                gm.Pool.Burst(gm.Content.stars, _player.transform.position + Vector3.up);
                gm.UI.Popup(_player.transform.position + Vector3.up * 2.2f, L.T("pop.cart"), Palette.Orange);
                IncidentManager.Instance?.Camera.Shake(0.5f);
            }
        }
    }
}
