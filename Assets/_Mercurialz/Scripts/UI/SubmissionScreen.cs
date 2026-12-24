using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Pick which evidence goes in the case file. Unrelated items lower accuracy.</summary>
    public sealed class SubmissionScreen : ModalScreen
    {
        IncidentManager _m;
        Button _send;
        protected override bool Pauses => true;
        protected override string TitleKey => "submit.title";
        public Button SendButton => _send;

        public void Bind(IncidentManager m) { _m = m; Rebuild(); }

        protected override void BuildBody(RectTransform body)
        {
            if (_m == null) return;
            UIKit.Text(body, L.T("submit.hint"), 29, Palette.NavyLight, TextAlignmentOptions.TopLeft).Place(UIKit.TL, 0, 0, 1230, 76).Fit();
            var holder = UIKit.Rect(body, "List").Stretch(0, 104, 0, 84);
            var list = UIKit.Scroll(holder, 12, out _);
            foreach (var i in _m.Evidence.Items)
            {
                if (!i.collected) continue;
                var item = i;
                var row = PhoneScreen.EvidenceRow(list, _m, i, 116);
                var b = UIKit.Button(row, L.T(i.selected ? "submit.in" : "submit.out"), i.selected ? Palette.Good : Palette.Muted, null, 26, Color.white);
                b.Place(UIKit.BR, -14, 10, 166, 54);
                b.onClick.AddListener(() =>
                {
                    item.selected = !item.selected;
                    b.Label().text = L.T(item.selected ? "submit.in" : "submit.out");
                    b.targetGraphic.GetComponent<Image>().color = item.selected ? Palette.Good : Palette.Muted;
                    Refresh();
                });
            }
            _send = UIKit.Button(body, "", Palette.Orange, () => { Close(); _m.Submit(); }, 36, Color.white);
            _send.Place(UIKit.BC, 0, 4, 620, 82);
            Refresh();
        }

        void Refresh()
        {
            int n = 0;
            foreach (var i in _m.Evidence.Items) if (i.collected && i.selected) n++;
            _send.interactable = n >= _m.Incident.minEvidence;
            _send.Label().text = n >= _m.Incident.minEvidence ? L.F("submit.send", n) : L.F("submit.need", _m.Incident.minEvidence);
        }
    }
}
