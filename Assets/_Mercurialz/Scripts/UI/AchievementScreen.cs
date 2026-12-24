using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class AchievementScreen : ModalScreen
    {
        protected override string TitleKey => "hq.achievements";

        protected override void BuildBody(RectTransform body)
        {
            var list = UIKit.Scroll(body, 12, out _);
            foreach (var a in GM.Content.achievements)
            {
                bool have = Data.achievements.Contains(a.id);
                var row = UIKit.Round(list, have ? new Color32(0xD9, 0xF6, 0xE6, 255) : new Color32(0xE2, 0xE7, 0xEF, 255), "Row");
                row.Height(104);
                UIKit.Image(row.transform, GM.Content.circleSprite, have ? Palette.Good : Palette.Muted).Place(UIKit.ML, 22, 0, 56, 56);
                UIKit.Text(row.transform, L.T(a.NameKey), 32, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(104, 52, 220, 8).Fit();
                UIKit.Text(row.transform, L.T(a.DescKey), 25, Palette.NavyLight, TextAlignmentOptions.TopLeft).Stretch(104, 6, 220, 54).Fit(16);
                UIKit.Text(row.transform, "+" + a.coins, 34, Palette.Orange, TextAlignmentOptions.Right, true).Place(UIKit.MR, -24, 0, 180, 60);
            }
        }
    }
}
