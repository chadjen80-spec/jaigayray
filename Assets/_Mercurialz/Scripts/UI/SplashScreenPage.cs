using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class SplashScreenPage : MenuScreen
    {
        float _t;
        bool _left;

        protected override void Build()
        {
            UIKit.Block(transform, Palette.Navy);
            UIKit.Image(transform, GM.Content.logoSprite, Color.white, "Logo").Place(UIKit.MC, 0, 70, 300, 300);
            UIKit.Text(transform, "Mercurialz Media & Game", 56, Color.white, TextAlignmentOptions.Center, true).Place(UIKit.MC, 0, -150, 1200, 90);
            UIKit.Text(transform, L.T("ui.fiction"), 26, Palette.Muted).Place(UIKit.BC, 0, 50, 1500, 80).Fit();
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_left || GM.IsLoading) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool skip = _t > 0.3f && kb != null && kb.anyKey.wasPressedThisFrame;
            if (_t > 1.6f || skip) { _left = true; GM.GoToMenu(); }
        }
    }
}
