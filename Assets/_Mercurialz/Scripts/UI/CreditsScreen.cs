using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class CreditsScreen : ModalScreen
    {
        protected override string TitleKey => "menu.credits";
        protected override void BuildBody(RectTransform body) =>
            UIKit.Text(body, L.T("credits.body"), 32, Palette.Navy, TextAlignmentOptions.Top).Fit(20);
    }
}
