using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Code-first uGUI helpers. Layouts use a 1920x1080 reference and stay readable at 1280x720.</summary>
    public static class UIKit
    {
        static readonly List<OTL_FeatureTag> Features = new List<OTL_FeatureTag> { OTL_FeatureTag.kern, OTL_FeatureTag.mark, OTL_FeatureTag.mkmk };
        static ContentDatabase C => GameManager.Instance.Content;

        public static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), TR = new Vector2(1, 1),
            ML = new Vector2(0, 0.5f), MC = new Vector2(0.5f, 0.5f), MR = new Vector2(1, 0.5f),
            BL = new Vector2(0, 0), BC = new Vector2(0.5f, 0), BR = new Vector2(1, 0);

        public static Canvas Canvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            // Expand keeps every panel on screen for 16:10 and ultrawide alike.
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            // The default drops every finger, without a release event, whenever a mouse moves: the stick jams and taps are lost.
            module.pointerBehavior = UIPointerBehavior.AllPointersAsIs;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static RectTransform Place(this RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot ?? anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static T Place<T>(this T g, Vector2 anchor, float x, float y, float w, float h, Vector2? pivot = null) where T : Component
        {
            ((RectTransform)g.transform).Place(anchor, new Vector2(x, y), new Vector2(w, h), pivot);
            return g;
        }

        public static T Stretch<T>(this T g, float l = 0, float b = 0, float r = 0, float t = 0) where T : Component
        {
            var rt = (RectTransform)g.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return g;
        }

        public static Image Image(Transform parent, Sprite sprite, Color color, string name = "Image")
        {
            var i = Rect(parent, name).gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = color;
            i.raycastTarget = false;
            if (sprite != null && sprite.border.sqrMagnitude > 0) { i.type = UnityEngine.UI.Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.6f; }
            return i;
        }

        public static Image Block(Transform parent, Color color, string name = "Block") => Image(parent, null, color, name);
        public static Image Round(Transform parent, Color color, string name = "Panel") => Image(parent, C.roundedSprite, color, name);

        /// <summary>Comic card: navy outline and a hard drop shadow. Returns the inner panel.</summary>
        public static Image Card(Transform parent, Color color, Vector2 anchor, float x, float y, float w, float h, Vector2? pivot = null)
        {
            var shadow = Round(parent, new Color(0.05f, 0.08f, 0.14f, 0.55f), "Card").Place(anchor, x, y, w, h, pivot);
            var outline = Round(shadow.transform, Palette.Navy, "Outline").Stretch(0, 8, 0, -8 + 0);
            var inner = Round(outline.transform, color, "Inner").Stretch(5, 5, 5, 5);
            inner.raycastTarget = true;
            return inner;
        }

        /// <summary>Destroys or moves the whole card that owns an inner panel.</summary>
        public static RectTransform CardRoot(this Image inner) => (RectTransform)inner.transform.parent.parent;

        public static TMP_Text Text(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
        {
            var t = Rect(parent, "Text").gameObject.AddComponent<TextMeshProUGUI>();
            Style(t, bold);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        public static void Style(TMP_Text t, bool bold)
        {
            t.font = bold ? C.fontBold : C.font;
            t.fontFeatures = Features;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
        }

        /// <summary>Shrinks to fit so translations of different length stay inside their box.</summary>
        public static TMP_Text Fit(this TMP_Text t, float min = 18)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Min(min, t.fontSize);
            return t;
        }

        public static Button Button(Transform parent, string label, Color color, Action onClick, float fontSize = 34, Color? textColor = null)
        {
            var root = Rect(parent, "Button_" + label);
            var shadow = Round(root, Palette.Navy, "Shadow").Stretch(0, -7, 0, 0);
            var outline = Round(root, Palette.Navy, "Outline").Stretch();
            var face = Round(outline.transform, color, "Face").Stretch(4, 4, 4, 4);
            face.raycastTarget = true;
            shadow.raycastTarget = false;
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            var cb = b.colors;
            cb.highlightedColor = new Color(1, 1, 1, 1);
            cb.normalColor = new Color(0.95f, 0.95f, 0.95f, 1);
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
            cb.disabledColor = new Color(0.55f, 0.58f, 0.64f, 0.8f);
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            Text(face.transform, label, fontSize, textColor ?? Palette.Navy, TextAlignmentOptions.Center, true).Stretch(12, 2, 12, 2).Fit(16);
            root.gameObject.AddComponent<ButtonFx>();
            b.onClick.AddListener(() =>
            {
                GameManager.Instance.Audio.Play(Sfx.Click);
                onClick?.Invoke();
            });
            return b;
        }

        public static TMP_Text Label(this Button b) => b.GetComponentInChildren<TMP_Text>();

        public static Image Bar(Transform parent, Color fill, out Image fillImage)
        {
            var back = Round(parent, new Color(0.05f, 0.08f, 0.14f, 0.85f), "Bar");
            var mask = Round(back.transform, Color.white, "Mask").Stretch(4, 4, 4, 4);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            fillImage = Block(mask.transform, fill, "Fill");
            SetFill(fillImage, 1);
            return back;
        }

        public static void SetFill(Image fill, float v)
        {
            var r = fill.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public static Slider Slider(Transform parent, float value, Action<float> changed, Color fill)
        {
            var root = Rect(parent, "Slider");
            var back = Round(root, Palette.NavyLight, "Back").Stretch(0, 12, 0, 12);
            var area = Rect(root, "FillArea").Stretch(4, 16, 4, 16);
            var f = Round(area, fill, "Fill");
            var handleArea = Rect(root, "HandleArea").Stretch(18, 0, 18, 0);
            var h = Image(handleArea, C.circleSprite, Color.white, "Handle");
            h.rectTransform.sizeDelta = new Vector2(40, 0);
            h.raycastTarget = true; back.raycastTarget = true;
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = f.rectTransform;
            s.handleRect = h.rectTransform;
            s.targetGraphic = h;
            var cb = s.colors; cb.selectedColor = Palette.Yellow; cb.highlightedColor = Palette.Yellow; s.colors = cb;
            s.minValue = 0; s.maxValue = 1;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(v => changed(v));
            return s;
        }

        /// <summary>Vertical scrolling list. Add children to the returned content transform.</summary>
        public static RectTransform Scroll(Transform parent, float spacing, out ScrollRect scroll)
        {
            var root = Rect(parent, "Scroll");
            var img = root.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.001f);
            root.gameObject.AddComponent<RectMask2D>();
            scroll = root.gameObject.AddComponent<ScrollRect>();
            var content = Rect(root, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childForceExpandHeight = false; v.childControlHeight = true; v.childControlWidth = true;
            v.padding = new RectOffset(6, 6, 6, 14);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            root.gameObject.AddComponent<ScrollToSelected>();
            return content;
        }

        public static LayoutElement Height(this Component c, float h)
        {
            var e = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            e.minHeight = e.preferredHeight = h;
            return e;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }

        public static Color Alpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
        public static Color Alpha(this Color32 c, float a) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, a);
    }
}
