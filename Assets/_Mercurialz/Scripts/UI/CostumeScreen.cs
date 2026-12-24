using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class CostumeScreen : ModalScreen
    {
        protected override string TitleKey => "hq.costume";

        protected override void HeaderExtras(RectTransform head) =>
            UIKit.Text(head, L.F("hq.coins", Data.coins), 34, Color.white, TextAlignmentOptions.Right, true).Place(UIKit.MR, -120, 0, 420, 60).Fit();

        protected override void BuildBody(RectTransform body)
        {
            UIKit.Button(body, L.T("costume.character"), Palette.Yellow, GM.GoToCharacterSelection, 30).Place(UIKit.TR, 0, 0, 420, 70);
            UIKit.Text(body, L.T("costume.note"), 27, Palette.NavyLight, TextAlignmentOptions.Left).Place(UIKit.TL, 0, 0, 780, 70).Fit();
            var holder = UIKit.Rect(body, "List").Stretch(0, 0, 0, 88);
            var list = UIKit.Scroll(holder, 12, out _);
            foreach (var c in GM.Content.costumes)
            {
                var def = c;
                bool owned = Data.costumes.Contains(c.id), worn = Data.costume == c.id;
                var row = UIKit.Round(list, new Color32(0xF0, 0xF4, 0xFA, 255), "Row");
                row.Height(100);
                UIKit.Image(row.transform, GM.Content.circleSprite, c.overrideHair ? (Color)Palette.Of(c.hair) : (Color)Palette.Orange).Place(UIKit.ML, 20, 0, 60, 60);
                UIKit.Text(row.transform, L.T(c.NameKey), 34, Palette.Navy, TextAlignmentOptions.Left, true).Stretch(104, 0, 330, 0).Fit();
                var b = UIKit.Button(row.transform, L.T(worn ? "costume.worn" : "costume.wear"), worn ? Palette.Good : Palette.Orange, () =>
                {
                    if (!owned && !GM.Progression.TryBuyCostume(def)) { GM.Audio.Play(Sfx.Fail); return; }
                    Data.costume = def.id;
                    GM.Audio.Play(owned ? Sfx.Click : Sfx.Coin);
                    Rebuild();
                }, 28, Color.white);
                if (!owned) b.Label().text = L.F("shop.unlock", c.cost);
                b.Place(UIKit.MR, -18, 0, 280, 70);
                b.interactable = !worn && (owned || Data.coins >= c.cost);
            }
        }
    }
}
