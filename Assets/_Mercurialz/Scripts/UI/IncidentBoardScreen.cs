using TMPro;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Lets the player replay or choose a specific incident, with best records.</summary>
    public sealed class IncidentBoardScreen : ModalScreen
    {
        protected override string TitleKey => "hq.board";

        protected override void BuildBody(RectTransform body)
        {
            var list = UIKit.Scroll(body, 14, out _);
            int level = GM.Progression.Level;
            foreach (var inc in GM.Content.incidents)
            {
                var d = inc;
                bool open = level >= inc.unlockLevel;
                var rec = Data.incidents.Find(r => r.id == inc.id);
                var row = UIKit.Round(list, open ? new Color32(0xF0, 0xF4, 0xFA, 255) : new Color32(0xC9, 0xD0, 0xDC, 255), "Row");
                row.Height(142);
                UIKit.Text(row.transform, L.T(inc.TitleKey), 34, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(22, 88, 320, 8).Fit();
                UIKit.Text(row.transform, L.T(inc.CategoryKey) + "   " + new string('*', inc.difficulty) + (inc.suspect.isBoss ? "   " + L.T("board.boss") + " " + L.T(inc.suspect.NameKey) : ""), 25, Palette.Orange, TextAlignmentOptions.Left, true)
                    .Stretch(22, 46, 320, 54).Fit(15);
                string note = !open ? L.F("board.locked", inc.unlockLevel) : rec != null ? L.F("board.best", rec.bestScore, L.Time(rec.bestTime), rec.completed) : L.T("board.new");
                UIKit.Text(row.transform, note, 24, Palette.NavyLight, TextAlignmentOptions.BottomLeft).Stretch(22, 8, 320, 96).Fit(15);
                var b = UIKit.Button(row.transform, L.T("board.go"), Palette.Orange, () =>
                    GM.StartMission(IncidentGenerator.Create(d, Data, new System.Random())), 32, Color.white);
                b.Place(UIKit.MR, -22, 0, 260, 84);
                b.interactable = open;
            }
        }
    }
}
