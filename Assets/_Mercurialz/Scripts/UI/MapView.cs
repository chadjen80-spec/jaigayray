using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Schematic map rotated to match the camera, used by the mini-map and the phone map.</summary>
    public sealed class MapView : MonoBehaviour
    {
        IncidentManager _m;
        RectTransform _plane;
        Image _player, _objective, _suspect;
        readonly List<Image> _evidence = new List<Image>();
        float _scale;
        bool _full;

        public void Init(IncidentManager m, float size, bool full)
        {
            _m = m; _full = full;
            var b = m.Map.bounds;
            _scale = size / Mathf.Max(b.width, b.height) / (full ? 1.36f : 1.0f);
            _plane = UIKit.Rect(transform, "Plane").Place(UIKit.MC, Vector2.zero, new Vector2(b.width, b.height) * _scale);
            _plane.localRotation = Quaternion.Euler(0, 0, IsometricCameraController.Yaw);
            foreach (var z in m.Map.zones)
            {
                var r = UIKit.Round(_plane, z.color.Alpha(0.92f), "Zone").Place(UIKit.MC, 0, 0, z.size.x * _scale - 4, z.size.y * _scale - 4);
                r.rectTransform.anchoredPosition = ToMap(z.transform.position);
                if (!full) continue;
                var t = UIKit.Text(r.transform, L.T(z.NameKey), 23, Palette.Navy, TextAlignmentOptions.Center, true).Place(UIKit.MC, 0, 0, z.size.x * _scale * 0.98f, 90);
                t.Fit(15);
                t.rectTransform.localRotation = Quaternion.Euler(0, 0, -IsometricCameraController.Yaw);
            }
            var c = GameManager.Instance.Content;
            foreach (var d in m.Map.doors) Dot(c.roundedSprite, Palette.NavyLight, 11).rectTransform.anchoredPosition = ToMap(d.transform.position);
            foreach (var _ in m.Evidence.Items) _evidence.Add(Dot(c.circleSprite, Palette.Yellow, full ? 20 : 13));
            _objective = Dot(c.ringSprite, Palette.Orange, full ? 46 : 32);
            _suspect = Dot(c.circleSprite, Palette.Bad, full ? 28 : 20);
            _player = Dot(c.arrowSprite, Palette.Navy, full ? 40 : 28);
            LateUpdate();
        }

        Image Dot(Sprite s, Color c, float size) => UIKit.Image(_plane, s, c, "Dot").Place(UIKit.MC, 0, 0, size, size);

        Vector2 ToMap(Vector3 w)
        {
            var c = _m.Map.bounds.center;
            return new Vector2(w.x - c.x, w.z - c.y) * _scale;
        }

        void LateUpdate()
        {
            if (_m == null || _m.Player == null || _player == null) return;
            var p = _m.Player.transform;
            _player.rectTransform.anchoredPosition = ToMap(p.position);
            _player.rectTransform.localRotation = Quaternion.Euler(0, 0, -p.eulerAngles.y);
            if (!_full) _plane.anchoredPosition = -(Vector2)(_plane.localRotation * _player.rectTransform.anchoredPosition) * 1f;
            var o = _m.Objective();
            bool chase = _m.Phase == MissionPhase.Chase;
            _objective.enabled = o.HasValue && !chase;
            if (o.HasValue) _objective.rectTransform.anchoredPosition = ToMap(o.Value);
            _objective.rectTransform.localScale = Vector3.one * (1 + 0.15f * Mathf.Sin(Time.unscaledTime * 6));
            _suspect.enabled = (chase && !_m.Suspect.TrackingLost) || _m.Phase == MissionPhase.Confront;
            if (_suspect.enabled) _suspect.rectTransform.anchoredPosition = ToMap(_m.Suspect.transform.position);
            for (int i = 0; i < _evidence.Count; i++)
            {
                var e = _m.Evidence.Items[i];
                _evidence[i].enabled = _m.Phase == MissionPhase.Investigate && !e.collected && (_m.Request.Difficulty <= 2 || Vector3.Distance(e.position, p.position) < 12);
                if (_evidence[i].enabled) _evidence[i].rectTransform.anchoredPosition = ToMap(e.position);
            }
        }
    }
}
