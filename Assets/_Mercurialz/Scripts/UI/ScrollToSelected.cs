using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Keeps the focused item visible when a list is navigated by keyboard or gamepad.</summary>
    public sealed class ScrollToSelected : MonoBehaviour
    {
        ScrollRect _s;
        GameObject _last;
        void Awake() => _s = GetComponent<ScrollRect>();

        void Update()
        {
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (sel == _last) return;
            _last = sel;
            if (sel == null || !sel.transform.IsChildOf(_s.content)) return;
            var view = (RectTransform)_s.transform;
            float hidden = _s.content.rect.height - view.rect.height;
            if (hidden <= 0) return;
            float y = -_s.content.InverseTransformPoint(sel.transform.position).y;
            _s.verticalNormalizedPosition = 1 - Mathf.Clamp01((y - view.rect.height * 0.5f) / hidden);
        }
    }
}
