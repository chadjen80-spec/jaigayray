using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>On-screen stick and buttons for phones and tablets. The stick appears where the left thumb lands; pushing it past the ring sprints.</summary>
    public sealed class TouchControls : MonoBehaviour, IVirtualInput
    {
        const float Radius = 130, SprintAt = 1.25f, FollowAt = 1.7f;
        static readonly Vector2 Rest = new Vector2(230, 215);

        readonly HashSet<GameAction> _pressed = new HashSet<GameAction>();
        readonly Dictionary<GameAction, RectTransform> _buttons = new Dictionary<GameAction, RectTransform>();
        IncidentManager _m;
        GameManager _gm;
        RectTransform _zone, _base, _knob;
        Image _ring, _dashCool;
        CanvasGroup _interact, _stick;
        Vector2 _origin;
        int _slot = -1;
        bool _held;

        public Vector2 Move { get; private set; }
        public bool Sprint { get; private set; }
        public bool Consume(GameAction a) => _pressed.Remove(a);
        public int ConsumeSlot() { int s = _slot; _slot = -1; return s; }

        public static TouchControls Create(Transform hud, IncidentManager m)
        {
            var t = UIKit.Rect(hud, "Touch").gameObject.AddComponent<TouchControls>();
            t._m = m;
            t._gm = GameManager.Instance;
            t.Build();
            t._gm.Input.Touch = t;
            return t;
        }

        void OnDestroy()
        {
            if (_gm != null && ReferenceEquals(_gm.Input.Touch, this)) _gm.Input.Touch = null;
        }

        void Build()
        {
            var c = _gm.Content;
            var zone = UIKit.Block(transform, new Color(0, 0, 0, 0.001f), "StickZone");
            zone.raycastTarget = true;
            _zone = zone.rectTransform;
            _zone.anchorMin = Vector2.zero; _zone.anchorMax = new Vector2(0.45f, 0.68f);
            _zone.offsetMin = _zone.offsetMax = Vector2.zero;
            var pad = zone.gameObject.AddComponent<StickPad>();
            pad.Down = p => { _origin = p; _held = true; Track(p); };
            pad.Moved = Track;
            pad.Up = Release;

            _base = UIKit.Rect(_zone, "Stick").Place(UIKit.BL, Rest, new Vector2(Radius * 2, Radius * 2), UIKit.MC);
            _stick = _base.gameObject.AddComponent<CanvasGroup>();
            _stick.blocksRaycasts = false;
            UIKit.Image(_base, c.circleSprite, Palette.Navy.Alpha(0.38f), "Back");
            _ring = UIKit.Image(_base, c.ringSprite, Color.white, "Ring");
            _knob = UIKit.Rect(_base, "Knob").Place(UIKit.MC, Vector2.zero, new Vector2(116, 116));
            UIKit.Image(_knob, c.circleSprite, Palette.Navy, "Edge");
            UIKit.Image(_knob, c.circleSprite, Palette.Orange, "Face").Stretch(6, 6, 6, 6);

            _interact = Round(GameAction.Interact, Palette.Orange, UIKit.BR, new Vector2(-40, 36), 200, 50).gameObject.AddComponent<CanvasGroup>();
            var dash = Round(GameAction.Dash, Palette.Sky, UIKit.BR, new Vector2(-254, 36), 146, 36);
            _dashCool = UIKit.Image(dash, c.circleSprite, Palette.Navy.Alpha(0.65f), "Cooldown").Stretch(6, 6, 6, 6);
            _dashCool.type = UnityEngine.UI.Image.Type.Filled;
            _dashCool.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            Round(GameAction.Pause, Palette.White, UIKit.TR, new Vector2(-252, -14), 112, 28, Palette.Navy);
            Round(GameAction.Report, Palette.Yellow, UIKit.TR, new Vector2(-252, -136), 112, 25, Palette.Navy);
        }

        RectTransform Round(GameAction action, Color color, Vector2 anchor, Vector2 pos, float size, float font, Color? text = null)
        {
            var c = _gm.Content;
            var root = UIKit.Rect(transform, "Touch" + action).Place(anchor, pos, new Vector2(size, size));
            var edge = UIKit.Image(root, c.circleSprite, Palette.Navy, "Edge");
            edge.raycastTarget = true;
            UIKit.Image(root, c.circleSprite, color, "Face").Stretch(6, 6, 6, 6);
            UIKit.Text(root, _gm.Input.Label(action), font, text ?? Color.white, TextAlignmentOptions.Center, true).Stretch(12, 8, 12, 8).Fit(16);
            root.gameObject.AddComponent<TouchButton>().Pressed = () => Press(action);
            _buttons[action] = root;
            return root;
        }

        /// <summary>Makes any HUD panel tappable.</summary>
        public void Bind(RectTransform r, Action pressed) => r.gameObject.AddComponent<TouchButton>().Pressed = pressed;
        /// <summary>Taps that reached a control. Release checks compare it with the taps sent.</summary>
        public int Taps { get; private set; }
        public void Press(GameAction a) { Taps++; _pressed.Add(a); }
        public void UseSlot(AbilityType t) { _slot = (int)t; Press(GameAction.Ability); }

        void Track(Vector2 screen)
        {
            if (!_held) return;
            float scale = _zone.lossyScale.x * Radius;
            var v = (screen - _origin) / scale;
            // A thumb that drifts far away pulls the stick along, so turning back stays quick.
            if (v.magnitude > FollowAt) { _origin = screen - v.normalized * FollowAt * scale; v = v.normalized * FollowAt; }
            float mag = v.magnitude;
            Move = mag < 0.18f ? Vector2.zero : v.normalized * Mathf.Clamp01(mag / 0.75f);
            Sprint = mag > SprintAt;
            _base.position = _origin;
            _knob.anchoredPosition = Vector2.ClampMagnitude(v, 1.15f) * Radius;
        }

        void Release()
        {
            _held = false;
            Move = Vector2.zero;
            Sprint = false;
            _base.anchoredPosition = Rest;
            _knob.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            if (_m == null || _m.Player == null) return;
            if (_held && _gm.UI.HasModal) Release();
            _stick.alpha = _held ? 1 : 0.7f;
            _ring.color = Sprint ? (Color)Palette.Orange : Color.white;
            _dashCool.fillAmount = _m.Player.DashCooldown01;
            bool ready = _m.Player.GetComponent<PlayerInteractor>().Current != null;
            _interact.alpha = ready ? 1 : 0.55f;
            _interact.transform.localScale = Vector3.one * (ready ? 1.04f + 0.04f * Mathf.Sin(Time.unscaledTime * 9) : 0.92f);
        }

        // ---- Screen positions, used by the automated player to touch the real controls ----
        public Vector2 StickStart => _zone.TransformPoint(new Vector3(_zone.rect.xMin + Rest.x, _zone.rect.yMin + Rest.y));
        public Vector2 StickTarget(Vector2 move, bool sprint) => _origin + move.normalized * (sprint ? 1.5f : 1f) * Radius * _zone.lossyScale.x;
        public Vector2 ButtonAt(GameAction a) => _buttons.TryGetValue(a, out var r) ? (Vector2)r.TransformPoint(r.rect.center) : Vector2.zero;
    }

    /// <summary>Follows one finger; other fingers stay free for the buttons.</summary>
    public sealed class StickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public Action<Vector2> Down, Moved;
        public Action Up;
        int? _finger;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) { if (_finger.HasValue) return; _finger = e.pointerId; Down(e.position); }
        public void OnDrag(PointerEventData e) { if (_finger == e.pointerId) Moved(e.position); }
        public void OnPointerUp(PointerEventData e) { if (_finger != e.pointerId) return; _finger = null; Up(); }
    }

    /// <summary>Fires on touch down, because waiting for release feels slow in a chase.</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action Pressed;
        public void OnPointerDown(PointerEventData e) { transform.localScale = Vector3.one * 0.9f; Pressed?.Invoke(); }
        public void OnPointerUp(PointerEventData e) => transform.localScale = Vector3.one;
    }
}
