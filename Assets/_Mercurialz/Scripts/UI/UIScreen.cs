using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>A screen that rebuilds itself when the language changes.</summary>
    public abstract class UIScreen : MonoBehaviour
    {
        protected GameManager GM => GameManager.Instance;
        protected SaveData Data => GM.Save.Data;
        protected RectTransform Root => (RectTransform)transform;

        public static T Open<T>(Transform parent) where T : UIScreen
        {
            var s = UIKit.Rect(parent, typeof(T).Name).gameObject.AddComponent<T>();
            s.Rebuild();
            return s;
        }

        protected abstract void Build();

        public void Rebuild()
        {
            UIKit.Clear(transform);
            Build();
            SelectFirst();
        }

        protected virtual void OnEnable() { if (GM != null) GM.Localization.LanguageChanged += Rebuild; }
        protected virtual void OnDisable() { if (GM != null) GM.Localization.LanguageChanged -= Rebuild; }

        public void SelectFirst()
        {
            if (EventSystem.current == null) return;
            foreach (var b in GetComponentsInChildren<Selectable>())
                if (b.interactable && b.gameObject.activeInHierarchy) { EventSystem.current.SetSelectedGameObject(b.gameObject); return; }
        }
    }

    /// <summary>Dimmed overlay with a titled card. Escape or B closes the top one.</summary>
    public abstract class ModalScreen : UIScreen
    {
        public System.Action Closed;
        protected virtual bool Pauses => false;
        protected virtual Vector2 Size => new Vector2(1320, 900);
        protected abstract string TitleKey { get; }
        protected RectTransform Body { get; private set; }

        public static T Show<T>() where T : ModalScreen
        {
            var s = Open<T>(GameManager.Instance.UI.ModalRoot);
            GameManager.Instance.UI.PushModal(s);
            if (s.Pauses) GameManager.Instance.State.PushPause();
            return s;
        }

        protected override void Build()
        {
            var dim = UIKit.Block(transform, Palette.Navy.Alpha(0.72f), "Dim");
            dim.raycastTarget = true;
            var card = UIKit.Card(transform, Palette.White, UIKit.MC, 0, 0, Size.x, Size.y);
            var head = UIKit.Round(card.transform, Palette.Orange, "Header").Place(UIKit.TC, 0, 0, Size.x - 10, 104);
            UIKit.Text(head.transform, L.T(TitleKey), 48, Palette.White, TextAlignmentOptions.Left, true).Stretch(40, 0, 320, 0).Fit();
            var extras = UIKit.Rect(head.transform, "Extras").Stretch(0, 0, GM.Input.UsingTouch ? 34 : 0, 0);
            HeaderExtras(extras);
            Body = UIKit.Rect(card.transform, "Body").Stretch(34, 34, 34, 122);
            BuildBody(Body);
            bool touch = GM.Input.UsingTouch;
            UIKit.Button(head.transform, "X", Palette.Yellow, Close, 34).Place(UIKit.MR, touch ? -10 : -20, 0, touch ? 116 : 76, touch ? 88 : 68);
        }

        protected virtual void HeaderExtras(RectTransform head) { }
        protected abstract void BuildBody(RectTransform body);

        public virtual void Close()
        {
            if (this == null) return;
            GM.UI.RemoveModal(this);
            if (Pauses) GM.State.PopPause();
            GM.Save.Save();
            Closed?.Invoke();
            Destroy(gameObject);
        }
    }
}
