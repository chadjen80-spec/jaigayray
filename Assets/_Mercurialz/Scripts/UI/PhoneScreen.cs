using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mercurialz
{
    /// <summary>Fictional smartphone: report and chat log, evidence, statements, suspect line-up and map.</summary>
    public sealed class PhoneScreen : ModalScreen
    {
        public enum Page { Report, Evidence, Statements, Suspects, Map }
        public static Page StartPage;
        public static IncidentManager Mission;

        Page _page = (Page)(-1);
        protected override bool Pauses => true;
        protected override Vector2 Size => new Vector2(1240, 940);
        protected override string TitleKey => "phone.title";

        public Page Current => _page;

        protected override void HeaderExtras(RectTransform head)
        {
            UIKit.Text(head, L.F("phone.progress", Mission.Evidence.CollectedRelevant, Mission.Incident.RelevantCount), 28, Color.white, TextAlignmentOptions.Right, true)
                .Place(UIKit.MR, -120, 0, 420, 60).Fit();
        }

        int _openedFrame;
        void Start() => _openedFrame = Time.frameCount;

        void Update()
        {
            // The key that opens the phone also puts it away.
            if (Time.frameCount > _openedFrame + 1 && (GM.Input.Down(GameAction.Report) || GM.Input.Down(GameAction.Map))) Close();
        }

        public void Switch(Page p) { _page = p; Rebuild(); }

        protected override void BuildBody(RectTransform body)
        {
            if ((int)_page < 0) _page = StartPage;
            for (int i = 0; i < 5; i++)
            {
                var p = (Page)i;
                UIKit.Button(body, L.T("phone.tab." + p), p == _page ? Palette.Yellow : new Color32(0xE3, 0xE9, 0xF3, 255), () => Switch(p), 27)
                    .Place(UIKit.TL, i * 232, 0, 222, 66);
            }
            var area = UIKit.Rect(body, "Page").Stretch(0, 0, 0, 88);
            switch (_page)
            {
                case Page.Report: BuildReport(area); break;
                case Page.Evidence: BuildEvidence(area, false); break;
                case Page.Statements: BuildEvidence(area, true); break;
                case Page.Suspects: BuildSuspects(area); break;
                case Page.Map: BuildMap(area); break;
            }
        }

        void BuildReport(RectTransform area)
        {
            var inc = Mission.Incident;
            UIKit.Text(area, L.T(inc.TitleKey), 44, Palette.Navy, TextAlignmentOptions.TopLeft, true).Place(UIKit.TL, 0, 0, 1130, 64).Fit();
            var cat = UIKit.Round(area, Palette.Navy).Place(UIKit.TL, 0, -70, 420, 46);
            UIKit.Text(cat.transform, L.T(inc.CategoryKey), 26, Color.white, TextAlignmentOptions.Center, true).Stretch(10, 0, 10, 0).Fit();
            UIKit.Text(area, L.F("phone.difficulty", new string('*', Mathf.Min(5, Mission.Request.Difficulty))), 28, Palette.Orange, TextAlignmentOptions.Left, true).Place(UIKit.TL, 440, -70, 500, 46);
            UIKit.Text(area, L.T(inc.SummaryKey), 30, Palette.NavyLight, TextAlignmentOptions.TopLeft).Place(UIKit.TL, 0, -128, 1130, 92).Fit(20);

            var chat = UIKit.Round(area, new Color32(0xE8, 0xEE, 0xF7, 255), "Chat").Stretch(0, 100, 0, 228);
            float y = -16;
            foreach (var raw in L.T("inc." + inc.id + ".c").Split('\n'))
            {
                if (raw.Length < 2) continue;
                bool mine = raw[0] == '>';
                string msg = raw.Substring(1).Trim();
                bool img = msg == "[IMG]";
                float w = img ? 300 : 700, h = img ? 96 : 62;
                var b = UIKit.Round(chat.transform, img ? (Color)Palette.Muted : mine ? (Color)Palette.Yellow : Color.white, "Msg")
                    .Place(mine ? UIKit.TR : UIKit.TL, mine ? -16 : 16, y, w, h);
                if (img)
                {
                    var bar = UIKit.Block(b.transform, Palette.Bad).Place(UIKit.MC, 0, 0, 284, 44);
                    UIKit.Text(bar.transform, L.T("phone.censored"), 26, Color.white, TextAlignmentOptions.Center, true).Fit(16);
                }
                else UIKit.Text(b.transform, msg, 27, Palette.Navy, TextAlignmentOptions.Left).Stretch(20, 2, 16, 2).Fit(18);
                y -= h + 12;
            }
            UIKit.Button(area, L.T("phone.go"), Palette.Orange, Close, 38, Color.white).Place(UIKit.BC, 0, 6, 460, 78);
        }

        void BuildEvidence(RectTransform area, bool statements)
        {
            var list = UIKit.Scroll(area, 14, out _);
            int n = 0;
            foreach (var i in Mission.Evidence.Items)
            {
                if (!i.collected || (statements != (i.entry.type == EvidenceType.WitnessStatement))) continue;
                n++;
                EvidenceRow(list, Mission, i, 132);
            }
            if (n == 0) UIKit.Text(area, L.T("phone.empty"), 34, Palette.Muted, TextAlignmentOptions.Center, true);
        }

        public static RectTransform EvidenceRow(Transform list, IncidentManager m, EvidenceItem i, float height)
        {
            var row = UIKit.Round(list, new Color32(0xF0, 0xF4, 0xFA, 255), "Row");
            row.Height(height);
            var tag = UIKit.Round(row.transform, Palette.Navy).Place(UIKit.TL, 16, -12, 210, 40);
            UIKit.Text(tag.transform, L.T("evt." + i.entry.type), 23, Color.white, TextAlignmentOptions.Center, true).Stretch(6, 0, 6, 0).Fit(14);
            UIKit.Text(row.transform, L.T(i.entry.TitleKey), 31, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(242, height - 56, 200, 10).Fit();
            UIKit.Text(row.transform, m.Evidence.Body(i), 27, Palette.NavyLight, TextAlignmentOptions.TopLeft).Stretch(18, 6, 190, 58).Fit(17);
            if (i.validated)
                UIKit.Text(row.transform, L.T(i.entry.relevant ? "phone.valid" : "phone.irrelevant"), 24, i.entry.relevant ? Palette.Good : Palette.Bad, TextAlignmentOptions.Right, true)
                    .Place(UIKit.TR, -16, -10, 180, 40).Fit(14);
            return row.rectTransform;
        }

        void BuildSuspects(RectTransform area)
        {
            var ev = Mission.Evidence;
            string known = "";
            foreach (var t in new[] { TraitKind.Hair, TraitKind.Top, TraitKind.Accessory })
                known += (known.Length > 0 ? "   |   " : "") + (ev.Knows(t) ? ev.TraitText(t) : L.T("trait.unknown." + t));
            var box = UIKit.Round(area, Palette.Navy).Place(UIKit.TC, 0, 0, 1150, 96);
            UIKit.Text(box.transform, L.T("phone.desc"), 24, Palette.Yellow, TextAlignmentOptions.Top, true).Stretch(10, 50, 10, 4);
            UIKit.Text(box.transform, known, 30, Color.white, TextAlignmentOptions.Center, true).Stretch(16, 4, 16, 38).Fit();

            bool can = Mission.Phase == MissionPhase.Investigate && ev.HasEnough;
            int n = Mission.Candidates.Count;
            float w = Mathf.Min(275, 1150f / n - 12);
            for (int i = 0; i < n; i++)
            {
                var c = Mission.Candidates[i];
                var card = UIKit.Round(area, c.cleared ? Palette.Muted : new Color32(0xF0, 0xF4, 0xFA, 255)).Place(UIKit.TC, (i - (n - 1) * 0.5f) * (w + 14), -112, w, 456);
                var raw = UIKit.Rect(card.transform, "Portrait").gameObject.AddComponent<RawImage>();
                raw.texture = c.portrait;
                raw.Place(UIKit.TC, 0, -12, w - 24, w - 24);
                UIKit.Text(card.transform, c.handle, 26, Palette.Navy, TextAlignmentOptions.Center, true).Place(UIKit.TC, 0, -w + 8, w - 12, 40).Fit(14);
                var k = c.npc.Visual.Look;
                UIKit.Text(card.transform, L.Color(k.hair) + " / " + L.Color(k.top) + "\n" + L.Accessory(k.accessory), 23, Palette.NavyLight, TextAlignmentOptions.Center)
                    .Place(UIKit.TC, 0, -w - 32, w - 12, 66).Fit(14);
                var b = UIKit.Button(card.transform, L.T(c.cleared ? "phone.cleared" : "phone.identify"), Palette.Orange, () =>
                {
                    Mission.Identify(c);
                    if (Mission.Phase == MissionPhase.Investigate) Rebuild(); else Close();
                }, 28, Color.white);
                b.Place(UIKit.BC, 0, 14, w - 24, 62);
                b.interactable = can && !c.cleared;
            }
            string note = can ? L.F("phone.careful", Mission.AccusationsLeft) : L.F("phone.need", Mission.Incident.minEvidence);
            UIKit.Text(area, note, 28, can ? Palette.Bad : Palette.NavyLight, TextAlignmentOptions.Center, true).Place(UIKit.BC, 0, 8, 1150, 60).Fit();
        }

        void BuildMap(RectTransform area)
        {
            var box = UIKit.Round(area, new Color32(0xDD, 0xE6, 0xF2, 255));
            box.gameObject.AddComponent<MapView>().Init(Mission, 660, true);
            UIKit.Text(area, L.T("phone.legend"), 24, Palette.Navy, TextAlignmentOptions.BottomLeft, true).Stretch(20, 14, 780, 0);
        }
    }
}
