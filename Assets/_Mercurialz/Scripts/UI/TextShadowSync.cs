using TMPro;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Hard comic outline: a dark copy of the text drawn slightly offset and larger.</summary>
    public sealed class TextShadowSync : MonoBehaviour
    {
        TMP_Text _main, _shadow;
        string _last;

        public void Bind(TMP_Text main, TMP_Text shadow, float offset = 4)
        {
            _main = main; _shadow = shadow;
            shadow.transform.SetSiblingIndex(0);
            shadow.rectTransform.anchoredPosition = main.rectTransform.anchoredPosition + new Vector2(offset, -offset);
        }

        void LateUpdate()
        {
            if (_main == null || ReferenceEquals(_last, _main.text)) return;
            _last = _main.text;
            _shadow.text = _last;
        }
    }
}
