using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class CharacterSelectScreen : MenuScreen
    {
        int _index = -1;

        protected override void Build()
        {
            var list = GM.Content.characters;
            if (_index < 0) _index = Mathf.Max(0, list.FindIndex(c => c.id == Data.character));
            var def = list[_index];

            var head = UIKit.Card(transform, Palette.Orange, UIKit.TC, 0, -40, 900, 110);
            UIKit.Text(head.transform, L.T("char.title"), 54, Color.white, TextAlignmentOptions.Center, true).Stretch(20, 0, 20, 0).Fit();

            for (int i = 0; i < list.Count; i++)
            {
                int k = i;
                UIKit.Button(transform, L.T(list[i].NameKey), i == _index ? Palette.Yellow : Palette.White, () => Pick(k), 38)
                    .Place(UIKit.ML, 100, 130 - i * 120, 460, 96);
            }

            var card = UIKit.Card(transform, Palette.White, UIKit.MR, GM.Input.UsingTouch ? -170 : -90, 0, 560, 470);
            UIKit.Text(card.transform, L.T(def.NameKey), 52, Palette.Navy, TextAlignmentOptions.Top, true).Stretch(20, 380, 20, 16).Fit();
            UIKit.Text(card.transform, L.T(def.DescKey), 30, Palette.NavyLight, TextAlignmentOptions.Top).Stretch(30, 240, 30, 100).Fit(20);
            Stat(card.transform, "stat.speed", (def.speed - 0.85f) / 0.3f, 0);
            Stat(card.transform, "stat.stamina", (def.stamina - 0.7f) / 0.6f, 1);
            Stat(card.transform, "stat.dash", (def.dash - 0.7f) / 0.6f, 2);

            UIKit.Button(transform, L.T("char.confirm"), Palette.Orange, Confirm, 44, Color.white).Place(UIKit.BC, 0, 60, 520, 104);
            UIKit.Button(transform, L.T("ui.back"), Palette.White, () => { if (Data.tutorialDone) GM.GoToHeadquarters(); else GM.GoToMenu(); }, 32).Place(UIKit.BL, 60, 60, 240, 80);
            Preview();
        }

        void Stat(Transform p, string key, float v, int row)
        {
            float y = 150 - row * 56;
            UIKit.Text(p, L.T(key), 28, Palette.Navy, TextAlignmentOptions.Left, true).Place(UIKit.BL, 34, y, 190, 44).Fit();
            UIKit.Bar(p, Palette.Good, out var f).Place(UIKit.BL, 230, y + 8, 280, 28);
            UIKit.SetFill(f, v);
        }

        void Pick(int i) { _index = i; Rebuild(); }

        void Preview()
        {
            if (Scene == null || Scene.hero == null) return;
            Scene.hero.Apply(GM.Progression.LookFor(GM.Content.characters[_index].id, Data.costume));
            Scene.hero.SetPose(CharacterPose.Showoff);
            Scene.hero.SetExpression(Expression.Happy);
        }

        void Confirm()
        {
            Data.character = GM.Content.characters[_index].id;
            GM.Save.Save();
            if (Data.tutorialDone) GM.GoToHeadquarters(); else GM.StartTutorial();
        }
    }
}
