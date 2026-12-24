using System;
using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class HeadquartersScreen : MenuScreen
    {
        protected override void Build()
        {
            // Player card
            var card = UIKit.Card(transform, Palette.White, UIKit.TL, 40, -36, 620, 210);
            UIKit.Text(card.transform, L.T(GM.Content.FindCharacter(Data.character).NameKey), 40, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(24, 130, 250, 8).Fit();
            UIKit.Text(card.transform, L.F("hq.level", GM.Progression.Level), 34, Palette.Orange, TextAlignmentOptions.TopRight, true).Stretch(360, 130, 24, 12);
            UIKit.Bar(card.transform, Palette.Orange, out var xp).Place(UIKit.TL, 22, -74, 562, 28);
            UIKit.SetFill(xp, GM.Progression.LevelProgress);
            UIKit.Text(card.transform, L.F("hq.coins", Data.coins), 32, Palette.Navy, TextAlignmentOptions.BottomLeft, true).Stretch(24, 14, 320, 100).Fit();
            UIKit.Text(card.transform, L.F("hq.rep", Data.reputation, L.T(GM.Reputation.TitleKey)), 27, Palette.NavyLight, TextAlignmentOptions.BottomRight, true).Stretch(230, 14, 24, 100).Fit(16);

            // Main actions
            UIKit.Button(transform, L.T("hq.next"), Palette.Orange, GM.StartNextIncident, 50, Color.white).Place(UIKit.BR, -60, 60, 620, 130);
            UIKit.Button(transform, L.T("hq.board"), Palette.Yellow, () => ModalScreen.Show<IncidentBoardScreen>(), 36).Place(UIKit.BR, -60, 214, 620, 92);
            var daily = UIKit.Button(transform, DailyLabel(), Palette.White, () => GM.StartMission(DailyChallenge.Create(GM.Content.incidents, DateTime.UtcNow)), 30);
            daily.Place(UIKit.BR, -60, 326, 620, 84);

            float y = 60;
            void Btn(string key, Action a) { UIKit.Button(transform, L.T(key), Palette.White, a, 32).Place(UIKit.BL, 50, y, 440, 80); y += 98; }
            Btn("menu.main", GM.GoToMenu);
            Btn("menu.settings", () => ModalScreen.Show<SettingsScreen>());
            Btn("hq.achievements", () => ModalScreen.Show<AchievementScreen>());
            Btn("menu.excuses", () => ModalScreen.Show<ExcuseScreen>());
            Btn("hq.costume", () => ModalScreen.Show<CostumeScreen>().Closed += Refresh);
            Btn("hq.shop", () => ModalScreen.Show<ShopScreen>().Closed += Refresh);
            if (Scene != null && Scene.hero != null) Scene.hero.SetPose(CharacterPose.Showoff);
        }

        string DailyLabel()
        {
            bool today = Data.dailyDate == DailyChallenge.DateKey(DateTime.UtcNow);
            return today ? L.F("hq.daily.best", Data.dailyBest) : L.T("hq.daily");
        }

        void Refresh()
        {
            if (this == null) return;
            if (Scene.hero != null) Scene.hero.Apply(GM.Progression.PlayerLook());
            Rebuild();
        }
    }
}
