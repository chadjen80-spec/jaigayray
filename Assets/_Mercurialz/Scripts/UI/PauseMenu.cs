using UnityEngine;

namespace Mercurialz
{
    public sealed class PauseMenu : ModalScreen
    {
        protected override bool Pauses => true;
        protected override string TitleKey => "pause.title";
        protected override Vector2 Size => new Vector2(680, 640);

        protected override void BuildBody(RectTransform body)
        {
            UIKit.Button(body, L.T("pause.resume"), Palette.Orange, Close, 40, Color.white).Place(UIKit.TC, 0, -10, 520, 96);
            UIKit.Button(body, L.T("menu.settings"), Palette.Yellow, () => ModalScreen.Show<SettingsScreen>(), 36).Place(UIKit.TC, 0, -132, 520, 86);
            UIKit.Button(body, L.T("pause.restart"), Palette.White, () => { var m = GM.Mission; GM.StartMission(m); }, 36).Place(UIKit.TC, 0, -244, 520, 86);
            UIKit.Button(body, L.T("pause.quit"), Palette.White, () => { if (Data.tutorialDone) GM.GoToHeadquarters(); else GM.GoToMenu(); }, 36).Place(UIKit.TC, 0, -356, 520, 86);
        }
    }
}
