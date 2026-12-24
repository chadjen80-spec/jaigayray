using TMPro;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>The "National Encyclopedia of Excuses" collection.</summary>
    public sealed class ExcuseScreen : ModalScreen
    {
        protected override string TitleKey => "excuse.title";

        protected override void HeaderExtras(RectTransform head) =>
            UIKit.Text(head, Data.excuses.Count + " / " + GM.Content.excuses.Count, 36, Color.white, TextAlignmentOptions.Right, true).Place(UIKit.MR, -120, 0, 200, 60);

        protected override void BuildBody(RectTransform body)
        {
            var list = UIKit.Scroll(body, 12, out _);
            int n = 0;
            foreach (var e in GM.Content.excuses)
            {
                n++;
                bool have = Data.excuses.Contains(e.id);
                var row = UIKit.Round(list, have ? new Color32(0xFF, 0xF6, 0xD2, 255) : new Color32(0xE2, 0xE7, 0xEF, 255), "Row");
                row.Height(116);
                UIKit.Text(row.transform, "#" + n.ToString("00"), 38, have ? Palette.Orange : Palette.Muted, TextAlignmentOptions.Center, true).Place(UIKit.ML, 10, 0, 110, 80);
                UIKit.Text(row.transform, have ? "\"" + L.T(e.TextKey) + "\"" : "? ? ?", 34, have ? Palette.Navy : Palette.Muted, TextAlignmentOptions.TopLeft, true).Stretch(130, 58, 280, 8).Fit();
                UIKit.Text(row.transform, have ? L.T(e.NoteKey) : L.T("excuse.locked"), 25, Palette.NavyLight, TextAlignmentOptions.TopLeft).Stretch(130, 6, 280, 58).Fit(16);
                if (have) UIKit.Text(row.transform, L.F("excuse.level", new string('*', e.absurdity)), 26, Palette.Bad, TextAlignmentOptions.Right, true).Place(UIKit.MR, -20, 0, 250, 80).Fit(15);
            }
        }
    }
}
