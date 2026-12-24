using UnityEngine;
using UnityEngine.EventSystems;

namespace Mercurialz
{
    /// <summary>Squashy hover, focus and press feedback for mouse and gamepad.</summary>
    public sealed class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        bool _hover, _selected, _down;
        float _s = 1;

        public void OnPointerEnter(PointerEventData e) => _hover = true;
        public void OnPointerExit(PointerEventData e) { _hover = false; _down = false; }
        public void OnSelect(BaseEventData e) => _selected = true;
        public void OnDeselect(BaseEventData e) => _selected = false;
        public void OnPointerDown(PointerEventData e) => _down = true;
        public void OnPointerUp(PointerEventData e) => _down = false;

        void Update()
        {
            float target = _down ? 0.94f : _hover || _selected ? 1.05f : 1f;
            if (Mathf.Abs(target - _s) < 0.001f) return;
            _s = Mathf.Lerp(_s, target, 1 - Mathf.Exp(-22 * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(_s, _s, 1);
        }
    }
}
