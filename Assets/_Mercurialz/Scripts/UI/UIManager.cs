using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Persistent UI root: transitions, toasts, comic popups, speech bubbles, modals and the mission HUD.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        sealed class Floating
        {
            public RectTransform rect; public TMP_Text text; public CanvasGroup group;
            public Transform follow; public Vector3 world; public float born, life; public bool bubble; public float scale;
        }

        Canvas _world, _hud, _modal, _overlay;
        Image _fade, _flash, _loadFill;
        GameObject _loading;
        RectTransform _toastRoot, _evidenceCard, _banner;
        readonly List<Floating> _active = new List<Floating>();
        readonly Stack<Floating> _freePopups = new Stack<Floating>(), _freeBubbles = new Stack<Floating>();
        readonly List<ModalScreen> _modals = new List<ModalScreen>();
        Coroutine _cardRoutine, _bannerRoutine;

        public Transform ModalRoot => _modal.transform;
        public bool HasModal => _modals.Count > 0;
        public ModalScreen TopModal => _modals.Count > 0 ? _modals[_modals.Count - 1] : null;
        public HudController Hud { get; private set; }

        public void Init(ContentDatabase content)
        {
            UIKit.EnsureEventSystem(transform);
            _world = UIKit.Canvas("WorldUI", 5, transform);
            _hud = UIKit.Canvas("HUD", 10, transform);
            _modal = UIKit.Canvas("Modals", 50, transform);
            _overlay = UIKit.Canvas("Overlay", 100, transform);
            _overlay.GetComponent<GraphicRaycaster>().enabled = false;
            _toastRoot = UIKit.Rect(_overlay.transform, "Toasts").Place(UIKit.TC, new Vector2(0, -238), new Vector2(900, 10));
            _flash = UIKit.Block(_overlay.transform, new Color(1, 1, 1, 0), "Flash");
            _fade = UIKit.Block(_overlay.transform, Palette.Navy, "Fade");
            _loading = UIKit.Rect(_fade.transform, "Loading").gameObject;
            var bar = UIKit.Bar(_loading.transform, Palette.Orange, out _loadFill);
            bar.Place(UIKit.BC, 0, 90, 520, 28);
            _fade.color = Palette.Navy.Alpha(0);
            _loading.SetActive(false);
            GameManager.Instance.Input.SchemeChanged += ApplyScale;
            ApplyScale();
        }

        /// <summary>Phones are small in the hand, so in-game panels are drawn larger there.</summary>
        void ApplyScale()
        {
            bool touch = GameManager.Instance.Input.UsingTouch;
            _hud.GetComponent<CanvasScaler>().referenceResolution = touch ? new Vector2(1560, 860) : new Vector2(1920, 1080);
            _world.GetComponent<CanvasScaler>().referenceResolution = touch ? new Vector2(1500, 844) : new Vector2(1920, 1080);
            _modal.GetComponent<CanvasScaler>().referenceResolution = touch ? new Vector2(1400, 940) : new Vector2(1920, 1080);
        }

        // ---- Transitions ----
        public IEnumerator Fade(bool toBlack)
        {
            if (toBlack) { UIKit.SetFill(_loadFill, 0); }
            _loading.SetActive(toBlack);
            float t = 0;
            const float d = 0.22f;
            while (t < d)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float a = Mathf.Clamp01(t / d);
                _fade.color = Palette.Navy.Alpha(toBlack ? a : 1 - a);
                yield return null;
            }
        }

        public void SetLoading(float v) => UIKit.SetFill(_loadFill, v / 0.9f);

        public void ScreenFlash(float strength) => _flash.color = new Color(1, 1, 1, strength);

        public void ClearWorldUI()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Recycle(i);
            for (int i = _modals.Count - 1; i >= 0; i--) if (_modals[i] != null) Destroy(_modals[i].gameObject);
            _modals.Clear();
            if (Hud != null) Destroy(Hud.gameObject);
            Hud = null;
            if (_evidenceCard != null) Destroy(_evidenceCard.gameObject);
            if (_banner != null) Destroy(_banner.gameObject);
        }

        // ---- Modals ----
        public void PushModal(ModalScreen m) { _modals.Add(m); HideMessages(); }

        /// <summary>Removes the big banner and the evidence card so they never cover a window or the chase.</summary>
        public void HideMessages()
        {
            if (_banner != null) Destroy(_banner.gameObject);
            if (_evidenceCard != null) Destroy(_evidenceCard.gameObject);
            foreach (Transform t in _toastRoot) Destroy(t.gameObject);
        }
        public void RemoveModal(ModalScreen m)
        {
            _modals.Remove(m);
            if (TopModal != null) TopModal.SelectFirst();
            else foreach (var s in FindObjectsByType<MenuScreen>()) s.SelectFirst();
        }

        public void ShowHud(IncidentManager m)
        {
            Hud = UIKit.Rect(_hud.transform, "Hud").gameObject.AddComponent<HudController>();
            Hud.Init(m);
        }

        // ---- Messages ----
        public void Toast(string text, Color color, Sfx? sfx = null)
        {
            if (sfx.HasValue) GameManager.Instance.Audio.Play(sfx.Value);
            StartCoroutine(ToastRoutine(text, color));
        }

        IEnumerator ToastRoutine(string text, Color color)
        {
            // Above an open window there is only room at the very top of the screen.
            // On the results screen they sit beside the score card, so they never cover the rank.
            bool results = GameManager.Instance.State.State == GameState.Results && !HasModal;
            _toastRoot.anchoredPosition = results ? new Vector2(590, -276) : new Vector2(0, HasModal ? -2 : -238);
            _toastRoot.localScale = Vector3.one * (results ? 0.72f : 1f);
            foreach (RectTransform c in _toastRoot) c.anchoredPosition += new Vector2(0, -92);
            var card = UIKit.Card(_toastRoot, color, UIKit.TC, 0, 0, 860, 84);
            var t = UIKit.Text(card.transform, text, 30, color.grayscale > 0.55f ? (Color)Palette.Navy : Color.white, TextAlignmentOptions.Center, true).Stretch(20, 2, 20, 2);
            t.Fit();
            var root = card.CardRoot();
            var g = root.gameObject.AddComponent<CanvasGroup>();
            float life = 3.2f, a = 0;
            while (a < life && root != null)
            {
                a += Time.unscaledDeltaTime;
                g.alpha = Mathf.Min(Mathf.Clamp01(a * 8), Mathf.Clamp01((life - a) * 4));
                root.localScale = Vector3.one * (1 + 0.15f * Mathf.Clamp01(1 - a * 6));
                yield return null;
            }
            if (root != null) Destroy(root.gameObject);
        }

        public void Banner(string text, Color color)
        {
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            if (_banner != null) Destroy(_banner.gameObject);
            _bannerRoutine = StartCoroutine(BannerRoutine(text, color));
        }

        IEnumerator BannerRoutine(string text, Color color)
        {
            _banner = UIKit.Rect(_overlay.transform, "Banner").Place(UIKit.MC, new Vector2(0, 170), new Vector2(3000, 170));
            _banner.localRotation = Quaternion.Euler(0, 0, -3);
            UIKit.Block(_banner, Palette.Navy).Stretch(0, -10, 0, -10);
            UIKit.Block(_banner, color);
            var t = UIKit.Text(_banner, text, 92, Color.white, TextAlignmentOptions.Center, true).Place(UIKit.MC, 0, 0, 1700, 170);
            t.Fit(40);
            float a = 0;
            var b = _banner;
            while (a < 1.5f && b != null)
            {
                a += Time.unscaledDeltaTime;
                float x = a < 0.18f ? Mathf.Lerp(-2400, 0, a / 0.18f) : a > 1.3f ? Mathf.Lerp(0, 2400, (a - 1.3f) / 0.2f) : 0;
                b.anchoredPosition = new Vector2(x, 170);
                yield return null;
            }
            if (b != null) Destroy(b.gameObject);
        }

        public void EvidenceCard(string title, string body, EvidenceType type)
        {
            if (_cardRoutine != null) StopCoroutine(_cardRoutine);
            if (_evidenceCard != null) Destroy(_evidenceCard.gameObject);
            _cardRoutine = StartCoroutine(CardRoutine(title, body, type));
        }

        IEnumerator CardRoutine(string title, string body, EvidenceType type)
        {
            var card = UIKit.Card(_overlay.transform, Palette.White, UIKit.BC, 0, 190, 860, 190);
            _evidenceCard = card.CardRoot();
            if (GameManager.Instance.Input.UsingTouch) _evidenceCard.localScale = Vector3.one * 1.2f;
            var tag = UIKit.Round(card.transform, Palette.Orange).Place(UIKit.TL, 18, 18, 250, 46);
            UIKit.Text(tag.transform, L.T("evt." + type), 26, Color.white, TextAlignmentOptions.Center, true).Stretch(8, 0, 8, 0).Fit();
            UIKit.Text(card.transform, title, 34, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(26, 100, 26, 34).Fit();
            UIKit.Text(card.transform, body, 29, Palette.NavyLight, TextAlignmentOptions.TopLeft).Stretch(26, 10, 26, 82).Fit();
            var rt = _evidenceCard;
            float a = 0, life = 3.4f;
            while (a < life && rt != null)
            {
                a += Time.unscaledDeltaTime;
                float k = Mathf.Min(Mathf.Clamp01(a * 6), Mathf.Clamp01((life - a) * 6));
                rt.anchoredPosition = new Vector2(0, Mathf.Lerp(-220, 190, 1 - (1 - k) * (1 - k)));
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        // ---- World-anchored UI ----
        public void Popup(Vector3 world, string text, Color color, float scale = 1f)
        {
            var f = _freePopups.Count > 0 ? _freePopups.Pop() : NewPopup();
            f.text.text = text; f.text.color = color; f.follow = null; f.world = world; f.scale = scale;
            Begin(f, 1f);
        }

        public void Bubble(Transform who, string text, float seconds)
        {
            for (int i = _active.Count - 1; i >= 0; i--) if (_active[i].bubble && _active[i].follow == who) Recycle(i);
            var f = _freeBubbles.Count > 0 ? _freeBubbles.Pop() : NewBubble();
            f.text.color = Palette.Navy;
            f.follow = who; f.scale = 1;
            SizeBubble(f, text);
            Begin(f, seconds);
        }

        /// <summary>Small floating username tag.</summary>
        public void Tag(Transform who, string text, Color color, float seconds)
        {
            var f = _freePopups.Count > 0 ? _freePopups.Pop() : NewPopup();
            f.text.text = text; f.text.color = Color.white; f.follow = who; f.scale = 0.62f;
            Begin(f, seconds);
        }

        void SizeBubble(Floating f, string text)
        {
            f.text.text = text;
            var p = f.text.GetPreferredValues(text, 420, 0);
            f.rect.sizeDelta = new Vector2(Mathf.Clamp(p.x, 60, 420) + 48, p.y + 26);
        }

        void Begin(Floating f, float life)
        {
            f.born = Time.unscaledTime; f.life = life;
            f.group.alpha = 0;
            f.rect.gameObject.SetActive(true);
            f.rect.SetAsLastSibling();
            _active.Add(f);
        }

        Floating NewPopup()
        {
            var r = UIKit.Rect(_world.transform, "Popup").Place(UIKit.MC, Vector2.zero, new Vector2(700, 90));
            var shadow = UIKit.Text(r, "", 56, Palette.Navy, TextAlignmentOptions.Center, true);
            var t = UIKit.Text(r, "", 56, Color.white, TextAlignmentOptions.Center, true);
            r.gameObject.AddComponent<TextShadowSync>().Bind(t, shadow);
            return new Floating { rect = r, text = t, group = r.gameObject.AddComponent<CanvasGroup>() };
        }

        Floating NewBubble()
        {
            var r = UIKit.Rect(_world.transform, "Bubble").Place(UIKit.MC, Vector2.zero, new Vector2(300, 80), new Vector2(0.5f, 0));
            var tail = UIKit.Block(r, Palette.Navy, "Tail").Place(UIKit.BC, 0, -2, 26, 26, UIKit.MC);
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            UIKit.Round(r, Palette.Navy);
            UIKit.Round(r, Color.white).Stretch(4, 4, 4, 4);
            var t = UIKit.Text(r, "", 29, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(18, 4, 18, 4);
            return new Floating { rect = r, text = t, bubble = true, group = r.gameObject.AddComponent<CanvasGroup>() };
        }

        void Recycle(int i)
        {
            var f = _active[i];
            _active.RemoveAt(i);
            f.rect.gameObject.SetActive(false);
            (f.bubble ? _freeBubbles : _freePopups).Push(f);
        }

        void LateUpdate()
        {
            if (_flash.color.a > 0) _flash.color = new Color(1, 1, 1, Mathf.MoveTowards(_flash.color.a, 0, Time.unscaledDeltaTime * 1.5f));
            var cam = Camera.main;
            float sf = _world.scaleFactor;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var f = _active[i];
                float a = Time.unscaledTime - f.born;
                if (a > f.life || cam == null || (f.follow == null && (f.bubble || f.scale == 0.62f))) { Recycle(i); continue; }
                var w = f.follow != null ? f.follow.position + Vector3.up * (f.bubble ? 2.05f : 2f) : f.world + Vector3.up * (a * 0.9f);
                var sp = cam.WorldToScreenPoint(w);
                f.rect.position = new Vector3(sp.x, sp.y, 0);
                if (f.bubble)
                {
                    // Keep speech readable at the screen edge.
                    var ap = f.rect.anchoredPosition;
                    var half = ((RectTransform)_world.transform).rect.size * 0.5f;
                    ap.x = Mathf.Clamp(ap.x, -half.x + f.rect.sizeDelta.x * 0.5f + 10, half.x - f.rect.sizeDelta.x * 0.5f - 10);
                    f.rect.anchoredPosition = ap;
                    bool off = sp.x < -80 || sp.x > Screen.width + 80 || sp.y < -80 || sp.y > Screen.height + 80;
                    f.group.alpha = off ? 0 : Mathf.Min(Mathf.Clamp01(a * 9), Mathf.Clamp01((f.life - a) * 5));
                }
                else f.group.alpha = Mathf.Min(Mathf.Clamp01(a * 12), Mathf.Clamp01((f.life - a) * 3));
                float pop = f.follow != null && !f.bubble ? 1 : 1 + 0.5f * Mathf.Clamp01(1 - a * 7);
                f.rect.localScale = Vector3.one * (f.scale * pop);
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.IsLoading) return;
            if (gm.Input.Down(GameAction.Pause))
            {
                if (HasModal) TopModal.Close();
                else if (Hud != null) ModalScreen.Show<PauseMenu>();
            }
        }
    }
}
