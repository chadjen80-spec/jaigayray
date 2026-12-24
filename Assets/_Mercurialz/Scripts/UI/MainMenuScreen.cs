using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class MainMenuScreen : MenuScreen
    {
        RectTransform _title;

        protected override void Build()
        {
            _title = UIKit.Rect(transform, "Title").Place(UIKit.TL, new Vector2(80, -60), new Vector2(1000, 330));
            _title.localRotation = Quaternion.Euler(0, 0, 2.5f);
            var band = UIKit.Card(_title, Palette.Orange, UIKit.TL, 0, 0, 980, 210);
            var sh = UIKit.Text(band.transform, L.T("game.title"), 104, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(20, 0, 20, 0).Fit(40);
            sh.rectTransform.anchoredPosition += new Vector2(6, -6);
            UIKit.Text(band.transform, L.T("game.title"), 104, Color.white, TextAlignmentOptions.Center, true).Stretch(20, 0, 20, 0).Fit(40);
            var sub = UIKit.Card(_title, Palette.Yellow, UIKit.TL, 60, -196, 860, 84);
            UIKit.Text(sub.transform, L.T("game.tagline"), 38, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(16, 0, 16, 0).Fit();

            float y = -410;
            void Btn(string key, Color c, System.Action a, float h = 84)
            {
                UIKit.Button(transform, L.T(key), c, a, 38, c == (Color)Palette.Orange ? Color.white : (Color?)null).Place(UIKit.TL, 110, y, 520, h);
                y -= h + 20;
            }
            Btn("menu.play", Palette.Orange, GM.StartGame, 108);
            if (Data.tutorialDone) Btn("menu.tutorial", Palette.White, GM.StartTutorial);
            Btn("menu.excuses", Palette.White, () => ModalScreen.Show<ExcuseScreen>());
            Btn("menu.settings", Palette.White, () => ModalScreen.Show<SettingsScreen>());
            Btn("menu.credits", Palette.White, () => ModalScreen.Show<CreditsScreen>());
            if (!PlatformManager.IsWebGL) Btn("menu.quit", Palette.White, Application.Quit);

            UIKit.Button(transform, GM.Localization.IsThai ? "English" : "ภาษาไทย", Palette.Yellow, () =>
            {
                GM.Localization.SetLanguage(GM.Localization.IsThai ? "en" : "th");
                GM.Save.Save();
            }, 30).Place(UIKit.TR, -40, -40, 220, 70);
            UIKit.Text(transform, "Mercurialz Media & Game   v" + Application.version, 24, Palette.Navy, TextAlignmentOptions.BottomRight, true).Place(UIKit.BR, -36, 24, 800, 40);
        }

        void Update()
        {
            if (_title != null) _title.localScale = Vector3.one * (1 + 0.012f * Mathf.Sin(Time.unscaledTime * 2.5f));
        }
    }
}
