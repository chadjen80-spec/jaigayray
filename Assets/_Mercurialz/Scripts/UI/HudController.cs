using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Mission HUD. Shows only what the current phase needs.</summary>
    public sealed class HudController : MonoBehaviour
    {
        IncidentManager _m;
        GameManager _gm;
        TMP_Text _objective, _phase, _timer, _rep, _repDelta, _prompt, _distance, _tip, _score;
        Image _stamina, _dash, _escape, _arrow, _timerPanel;
        RectTransform _promptRoot, _chaseRoot, _arrowRoot, _tipRoot;
        readonly List<Image> _pips = new List<Image>();
        readonly List<Image> _hearts = new List<Image>();
        readonly Dictionary<AbilityType, (Image face, Image cool, RectTransform root)> _slots = new Dictionary<AbilityType, (Image, Image, RectTransform)>();
        string _promptShown;
        float _repDeltaUntil;
        int _lastSecond = -1;
        TouchControls _touch;

        public PhoneScreen Phone { get; private set; }
        /// <summary>Screen position of the equipped ability button.</summary>
        public Vector2 AbilityAt { get { var r = _slots[_m.Abilities.Equipped].root; return r.TransformPoint(r.rect.center); } }

        public void Init(IncidentManager m)
        {
            _m = m;
            _gm = GameManager.Instance;
            Build();
            m.PhaseChanged += OnPhase;
            m.PhoneRequested += OnPhoneRequested;
            m.Evidence.Collected += OnEvidence;
            _gm.Reputation.Changed += OnReputation;
            _gm.Localization.LanguageChanged += Rebuild;
            _gm.Input.SchemeChanged += Rebuild;
            if (m.Incident.isTutorial) gameObject.AddComponent<TutorialDirector>().Init(m, this);
            else if (m.Request.modifier != MissionModifier.None) _gm.UI.Toast(L.F("ui.modifier", L.T("mod." + m.Request.modifier)), Palette.Yellow, Sfx.Notify);
        }

        void OnDestroy()
        {
            if (_m != null)
            {
                _m.PhaseChanged -= OnPhase;
                _m.PhoneRequested -= OnPhoneRequested;
                if (_m.Evidence != null) _m.Evidence.Collected -= OnEvidence;
            }
            if (_gm != null)
            {
                _gm.Reputation.Changed -= OnReputation;
                _gm.Localization.LanguageChanged -= Rebuild;
                _gm.Input.SchemeChanged -= Rebuild;
            }
        }

        void Rebuild()
        {
            UIKit.Clear(transform);
            _pips.Clear(); _hearts.Clear(); _slots.Clear();
            _promptShown = null;
            _lastSecond = -1;
            Build();
            GetComponent<TutorialDirector>()?.Refresh();
            OnPhase(_m.Phase);
        }

        void Build()
        {
            var c = _gm.Content;
            // The touch layout keeps the lower corners free for the thumbs. It is built first so panels stay above the stick area.
            bool touch = _gm.Input.UsingTouch;
            _touch = touch ? TouchControls.Create(transform, _m) : null;

            // Objective, top left
            var obj = UIKit.Card(transform, Palette.White, UIKit.TL, touch ? 14 : 24, touch ? -10 : -20, touch ? 490 : 600, touch ? 150 : 168);
            var tag = UIKit.Round(obj.transform, Palette.Orange).Place(UIKit.TL, 14, -12, touch ? 220 : 300, 44);
            _phase = UIKit.Text(tag.transform, "", 26, Color.white, TextAlignmentOptions.Center, true).Stretch(8, 0, 8, 0).Fit();
            _objective = UIKit.Text(obj.transform, "", 31, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(20, 8, 18, 62).Fit(20);
            int total = _m.Incident.RelevantCount;
            for (int i = 0; i < total; i++)
            {
                var pip = UIKit.Image(obj.transform, c.circleSprite, Palette.Muted, "Pip").Place(UIKit.TR, -18 - (total - 1 - i) * 42, -16, 34, 34);
                if (i < _m.Incident.minEvidence) UIKit.Image(pip.transform, c.ringSprite, Palette.Navy, "Needed").Stretch(-3, -3, -3, -3);
                _pips.Add(pip);
            }

            // Timer, top centre
            var timer = UIKit.Card(transform, Palette.Yellow, UIKit.TC, 0, touch ? -10 : -20, 210, 90);
            _timerPanel = timer;
            _timer = UIKit.Text(timer.transform, "0:00", 54, Palette.Navy, TextAlignmentOptions.Center, true);

            // Chase strip under the timer
            _chaseRoot = UIKit.Rect(transform, "Chase").Place(UIKit.TC, new Vector2(0, touch ? -112 : -126), new Vector2(660, 120));
            if (touch) _chaseRoot.localScale = Vector3.one * 0.78f;
            var strip = UIKit.Card(_chaseRoot, Palette.NavyLight, UIKit.TC, 0, 0, 660, 104);
            _distance = UIKit.Text(strip.transform, "", 34, Color.white, TextAlignmentOptions.Left, true).Stretch(24, 40, 250, 2).Fit();
            for (int i = 0; i < _m.Suspect.MaxComposure; i++)
                _hearts.Add(UIKit.Image(strip.transform, c.circleSprite, Palette.Orange, "Composure").Place(UIKit.TR, -20 - i * 40, -12, 32, 32));
            UIKit.Text(strip.transform, L.T("hud.escape"), 22, Palette.Muted, TextAlignmentOptions.Left).Place(UIKit.BL, 24, 6, 170, 34).Fit(14);
            UIKit.Bar(strip.transform, Palette.Bad, out _escape).Place(UIKit.BL, 200, 12, 424, 22);

            // Mini-map and reputation, top right
            var map = UIKit.Card(transform, new Color32(0xDD, 0xE6, 0xF2, 255), UIKit.TR, touch ? -14 : -24, touch ? -10 : -20, touch ? 226 : 290, touch ? 226 : 290);
            if (touch) _touch.Bind(map.CardRoot(), () => _touch.Press(GameAction.Map));
            var mask = UIKit.Round(map.transform, Color.white, "Mask").Stretch(3, 3, 3, 3);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.gameObject.AddComponent<MapView>().Init(_m, 560, false);
            var rep = UIKit.Card(transform, Palette.White, UIKit.TR, touch ? -14 : -24, touch ? -248 : -322, touch ? 226 : 290, touch ? 58 : 66);
            _rep = UIKit.Text(rep.transform, "", 27, Palette.Navy, TextAlignmentOptions.Left, true).Stretch(18, 0, 80, 0).Fit(18);
            _repDelta = UIKit.Text(rep.transform, "", 32, Palette.Good, TextAlignmentOptions.Right, true).Stretch(0, 0, 16, 0);

            // Stamina, bottom left (under the objective on touch screens)
            var st = UIKit.Card(transform, Palette.White, touch ? UIKit.TL : UIKit.BL, touch ? 14 : 24, touch ? -174 : 24, 430, 120);
            if (touch) st.CardRoot().localScale = Vector3.one * 0.75f;
            UIKit.Text(st.transform, L.T("hud.stamina"), 26, Palette.Navy, TextAlignmentOptions.Left, true).Place(UIKit.TL, 20, -8, 200, 40);
            _dash = null;
            UIKit.Bar(st.transform, Palette.Good, out _stamina).Place(UIKit.TL, 18, -46, 384, 30);
            UIKit.Text(st.transform, L.T("hud.dash"), 22, Palette.NavyLight, TextAlignmentOptions.Left, true).Place(UIKit.BL, 20, 2, 120, 32).Fit(14);
            UIKit.Bar(st.transform, Palette.Sky, out _dash).Place(UIKit.BL, 140, 9, 262, 16);

            BuildAbilityBar(c, touch);

            // Hints, bottom right
            if (!touch)
            {
            var hintBack = UIKit.Round(transform, Palette.Navy.Alpha(0.82f)).Place(UIKit.BR, -24, 24, 250, 132);
            var hints = UIKit.Text(hintBack.transform, L.F("hud.hints", _gm.Input.Label(GameAction.Report), _gm.Input.Label(GameAction.Map), _gm.Input.Label(GameAction.Pause)), 24, Color.white, TextAlignmentOptions.Center, true);
            hints.Stretch(14, 6, 14, 6).Fit(14);
            }

            // Interaction prompt
            _promptRoot = UIKit.Rect(transform, "Prompt").Place(touch ? UIKit.BR : UIKit.BC, touch ? new Vector2(-20, 250) : new Vector2(0, 178), new Vector2(touch ? 400 : 560, 78));
            var pc = UIKit.Card(_promptRoot, Palette.Navy, UIKit.BC, 0, 0, touch ? 400 : 560, 78);
            pc.raycastTarget = false;
            _prompt = UIKit.Text(pc.transform, "", 32, Color.white, TextAlignmentOptions.Center, true).Stretch(16, 0, 16, 0).Fit();

            // Off-screen objective arrow
            _arrowRoot = UIKit.Rect(transform, "Arrow").Place(UIKit.MC, Vector2.zero, new Vector2(84, 84));
            UIKit.Image(_arrowRoot, c.circleSprite, Palette.Navy);
            _arrow = UIKit.Image(_arrowRoot, c.arrowSprite, Palette.Orange).Stretch(14, 14, 14, 14);

            _tipRoot = UIKit.Rect(transform, "Tip").Place(UIKit.BC, new Vector2(0, touch ? 168 : 270), new Vector2(touch ? 760 : 980, 96));
            var tip = UIKit.Card(_tipRoot, Palette.Yellow, UIKit.BC, 0, 0, touch ? 760 : 980, 96);
            tip.raycastTarget = false;
            _tip = UIKit.Text(tip.transform, "", 34, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(24, 2, 24, 2).Fit();
            _tipRoot.gameObject.SetActive(false);

            OnPhase(_m.Phase);
            OnEvidence(null);
        }

        void BuildAbilityBar(ContentDatabase c, bool touch)
        {
            var unlocked = _m.Abilities.Unlocked;
            float step = touch ? 120 : 112, size = touch ? 112 : 104;
            float w = unlocked.Count * step + 20;
            var bar = UIKit.Card(transform, Palette.NavyLight, UIKit.BC, 0, touch ? 14 : 24, w, touch ? 138 : 128);
            for (int i = 0; i < unlocked.Count; i++)
            {
                var def = c.FindAbility(unlocked[i]);
                var root = UIKit.Rect(bar.transform, "Slot").Place(UIKit.ML, new Vector2(10 + i * step, 0), new Vector2(size, size));
                var face = UIKit.Round(root, def.color);
                if (touch) { face.raycastTarget = true; _touch.Bind(root, () => _touch.UseSlot(def.type)); }
                UIKit.Text(root, L.T(def.ShortKey), 23, Color.white, TextAlignmentOptions.Center, true).Stretch(4, 4, 4, 24).Fit(13);
                if (!touch) UIKit.Text(root, ((int)def.type + 1).ToString(), 20, Color.white, TextAlignmentOptions.TopLeft, true).Stretch(10, 0, 0, 2);
                var cool = UIKit.Block(root, Palette.Navy.Alpha(0.75f), "Cooldown");
                _slots[def.type] = (face, cool, root);
            }
        }

        // ---- Events ----
        void OnPhase(MissionPhase p)
        {
            _phase.text = L.T("phase." + p);
            _chaseRoot.gameObject.SetActive(p == MissionPhase.Chase);
            string who = L.T(_m.Incident.suspect.NameKey);
            _objective.text = p switch
            {
                MissionPhase.Report => L.F("obj.report", L.T(_m.Map.Zone(_m.Incident.reporterZone).NameKey)),
                MissionPhase.Investigate => _m.Evidence.HasEnough ? L.F("obj.identify", _gm.Input.Label(GameAction.Report)) : L.F("obj.investigate", _m.Incident.minEvidence),
                MissionPhase.Confront => L.T("obj.confront"),
                MissionPhase.Chase => L.F("obj.chase", who),
                MissionPhase.Submit => L.T("obj.submit"),
                _ => L.T("obj.done")
            };
        }

        void OnEvidence(EvidenceItem _)
        {
            int n = _m.Evidence.CollectedRelevant;
            for (int i = 0; i < _pips.Count; i++) _pips[i].color = i < n ? Palette.Good : Palette.Muted;
            if (_m.Phase == MissionPhase.Investigate) OnPhase(_m.Phase);
        }

        void OnReputation(int value, int delta)
        {
            _repDelta.text = (delta > 0 ? "+" : "") + delta;
            _repDelta.color = delta > 0 ? Palette.Good : Palette.Bad;
            _repDeltaUntil = Time.unscaledTime + 2.5f;
        }

        void OnPhoneRequested(string page)
        {
            if (page == "submit") ModalScreen.Show<SubmissionScreen>().Bind(_m);
            else if (page == "report") OpenPhone(PhoneScreen.Page.Report);
        }

        public void OpenPhone(PhoneScreen.Page page)
        {
            if (_gm.UI.HasModal || _m.Phase == MissionPhase.Chase || _m.Phase == MissionPhase.Finished) return;
            PhoneScreen.StartPage = page;
            PhoneScreen.Mission = _m;
            Phone = ModalScreen.Show<PhoneScreen>();
        }

        public void ShowTip(string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            _tipRoot.gameObject.SetActive(on);
            if (on) _tip.text = text;
        }

        // ---- Per frame ----
        void Update()
        {
            if (_m == null || _m.Player == null || _gm.IsLoading) return;
            if (!_gm.UI.HasModal)
            {
                if (_gm.Input.Down(GameAction.Report)) OpenPhone(_m.Phase == MissionPhase.Investigate && _m.Evidence.HasEnough ? PhoneScreen.Page.Suspects : PhoneScreen.Page.Evidence);
                else if (_gm.Input.Down(GameAction.Map)) OpenPhone(PhoneScreen.Page.Map);
            }

            var p = _m.Player;
            UIKit.SetFill(_stamina, p.Stamina / p.MaxStamina);
            _stamina.color = p.Stamina < 20 ? Palette.Bad : Palette.Good;
            UIKit.SetFill(_dash, 1 - p.DashCooldown01);

            bool chase = _m.Phase == MissionPhase.Chase;
            float left = chase ? Mathf.Min(_m.Chase.Remaining, _m.TimeLeft) : _m.TimeLeft;
            int sec = Mathf.CeilToInt(left);
            if (sec != _lastSecond)
            {
                _lastSecond = sec;
                _timer.text = L.Time(left);
                _timerPanel.color = sec <= 15 ? Palette.Bad : Palette.Yellow;
                _timer.color = sec <= 15 ? Palette.White : Palette.Navy;
                _rep.text = L.F("hud.rep", _gm.Reputation.Value);
                if (chase || _m.Phase == MissionPhase.Investigate) UpdateDistance();
            }
            if (_repDelta.text.Length > 0 && Time.unscaledTime > _repDeltaUntil) _repDelta.text = "";

            if (chase)
            {
                if (Time.frameCount % 8 == 0) UpdateDistance();
                UIKit.SetFill(_escape, _m.Chase.Escape01);
                for (int i = 0; i < _hearts.Count; i++) _hearts[i].color = i < _m.Suspect.Composure ? Palette.Orange : Palette.Navy;
            }

            foreach (var kv in _slots)
            {
                UIKit.SetFill(kv.Value.cool, 1);
                kv.Value.cool.rectTransform.anchorMax = new Vector2(1, _m.Abilities.Cooldown01(kv.Key));
                if (_touch != null) continue;
                float s = kv.Key == _m.Abilities.Equipped ? 1.1f : 0.88f;
                kv.Value.root.localScale = Vector3.Lerp(kv.Value.root.localScale, Vector3.one * s, 0.3f);
            }

            UpdatePrompt();
            UpdateArrow();
        }

        void UpdateDistance()
        {
            _distance.text = _m.Suspect.TrackingLost ? L.T("hud.lost") : L.F("hud.distance", Mathf.RoundToInt(_m.Suspect.DistanceToPlayer));
        }

        void UpdatePrompt()
        {
            var it = _m.Player.GetComponent<PlayerInteractor>().Current;
            string key = it != null && !_gm.UI.HasModal ? it.promptKey : null;
            if (key == _promptShown && _promptRoot.gameObject.activeSelf == (key != null)) return;
            _promptShown = key;
            _promptRoot.gameObject.SetActive(key != null);
            if (key != null) _prompt.text = _touch != null ? L.T(key) : "[" + _gm.Input.Label(GameAction.Interact) + "]  " + L.T(key);
        }

        void UpdateArrow()
        {
            var o = _m.Objective();
            var cam = _m.Camera.Camera;
            if (!o.HasValue || _gm.UI.HasModal) { _arrowRoot.gameObject.SetActive(false); return; }
            var v = cam.WorldToViewportPoint(o.Value + Vector3.up * 1.2f);
            var size = ((RectTransform)transform).rect.size;
            var pos = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y);
            bool inside = v.x > 0.08f && v.x < 0.92f && v.y > 0.18f && v.y < 0.85f;
            _arrowRoot.gameObject.SetActive(true);
            if (inside)
            {
                // Bounce above the target.
                _arrowRoot.anchoredPosition = pos + new Vector2(0, 110 + Mathf.Sin(Time.unscaledTime * 6) * 12);
                _arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                _arrowRoot.localScale = Vector3.one * 0.62f;
            }
            else
            {
                var half = new Vector2(size.x * 0.5f - 90, size.y * 0.5f - 200);
                float k = Mathf.Max(Mathf.Abs(pos.x) / half.x, Mathf.Abs(pos.y) / half.y);
                if (k > 1) pos /= k;
                _arrowRoot.anchoredPosition = pos;
                _arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(pos.y, pos.x) * Mathf.Rad2Deg - 90);
                _arrowRoot.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(Time.unscaledTime * 7));
            }
        }
    }
}
