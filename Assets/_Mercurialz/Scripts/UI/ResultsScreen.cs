using System.Collections;
using TMPro;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Rank, breakdown, rewards and a shareable card with a fictional excuse.</summary>
    public sealed class ResultsScreen : MenuScreen
    {
        RectTransform _buttons, _rank;
        TMP_Text _total;
        float _t;
        bool _stamped;

        protected override void Build()
        {
            var r = GM.LastResult;
            if (r == null) { UIKit.Button(transform, L.T("ui.back"), Palette.Orange, GM.GoToMenu).Place(UIKit.MC, 0, 0, 300, 90); return; }
            bool ok = r.stats.resolved;
            var head = UIKit.Card(transform, ok ? Palette.Orange : Palette.Bad, UIKit.TL, 60, -40, 1060, 120);
            UIKit.Text(head.transform, L.T(ok ? "res.closed" : "res.failed"), 54, Color.white, TextAlignmentOptions.Center, true).Stretch(20, 0, 20, 0).Fit();

            var card = UIKit.Card(transform, Palette.White, UIKit.TL, 60, -184, 1060, 640);
            UIKit.Text(card.transform, L.T(r.incident.TitleKey), 36, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(30, 560, 380, 16).Fit();
            Row(card.transform, "res.evidence", r.score.evidence, ScoreCalculator.EvidenceWeight, 0);
            Row(card.transform, "res.intercept", r.score.interception, ScoreCalculator.InterceptWeight, 1);
            Row(card.transform, "res.time", r.score.time, ScoreCalculator.TimeWeight, 2);
            Row(card.transform, "res.safety", r.score.safety, ScoreCalculator.SafetyWeight, 3);
            UIKit.Text(card.transform, L.F("res.stats", L.Time(r.stats.missionSeconds), r.stats.collisions, r.stats.nearMisses, r.stats.wrongAccusations), 25, Palette.NavyLight, TextAlignmentOptions.TopLeft)
                .Place(UIKit.TL, 30, -360, 650, 70).Fit(16);

            _rank = UIKit.Rect(card.transform, "Rank").Place(UIKit.TR, new Vector2(-30, -20), new Vector2(310, 390));
            var disc = UIKit.Image(_rank, GM.Content.circleSprite, RankColor(r.score.rank)).Place(UIKit.TC, 0, 0, 260, 260);
            UIKit.Image(disc.transform, GM.Content.ringSprite, Palette.Navy).Stretch(-6, -6, -6, -6);
            UIKit.Text(disc.transform, r.score.rank.ToString(), 190, Color.white, TextAlignmentOptions.Center, true);
            _total = UIKit.Text(_rank, "0", 56, Palette.Navy, TextAlignmentOptions.Center, true).Place(UIKit.TC, 0, -262, 310, 66);
            UIKit.Text(_rank, L.T("rank." + r.score.rank), 30, Palette.Orange, TextAlignmentOptions.Center, true).Place(UIKit.TC, 0, -326, 310, 60).Fit(18);

            var quote = UIKit.Round(card.transform, new Color32(0xFF, 0xF3, 0xC4, 255)).Place(UIKit.BC, 0, 20, 1000, 174);
            if (ok && r.excuse != null)
            {
                UIKit.Text(quote.transform, L.T(r.newExcuse ? "res.excuse.new" : "res.excuse"), 26, Palette.Orange, TextAlignmentOptions.Top, true).Stretch(20, 120, 20, 10).Fit();
                UIKit.Text(quote.transform, "\"" + L.T(r.excuse.TextKey) + "\"", 46, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(24, 14, 24, 52).Fit(24);
            }
            else UIKit.Text(quote.transform, L.T(r.failKey ?? "fail.time") + "\n" + L.T("res.tip"), 32, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(24, 8, 24, 8).Fit();

            var rew = UIKit.Card(transform, Palette.Yellow, UIKit.TR, -60, -40, 620, 150);
            UIKit.Text(rew.transform, L.F("res.rewards", r.coins, r.xp, (r.reputationDelta >= 0 ? "+" : "") + r.reputationDelta), 34, Palette.Navy, TextAlignmentOptions.Center, true).Stretch(16, 50, 16, 6).Fit();
            string extra = r.levelUp ? L.F("res.levelup", GM.Progression.Level) : r.newBest ? L.T("res.best") : L.F("hq.level", GM.Progression.Level);
            UIKit.Text(rew.transform, extra, 30, Palette.Orange, TextAlignmentOptions.Bottom, true).Stretch(16, 8, 16, 90).Fit();

            _buttons = UIKit.Rect(transform, "Buttons");
            bool tutorialFail = r.incident.isTutorial && !ok;
            if (ok) UIKit.Button(_buttons, L.T("hq.next"), Palette.Orange, GM.StartNextIncident, 44, Color.white).Place(UIKit.BR, -60, 60, 560, 116);
            else UIKit.Button(_buttons, L.T("res.retry"), Palette.Orange, () => GM.StartMission(GM.Mission), 44, Color.white).Place(UIKit.BR, -60, 60, 560, 116);
            if (!tutorialFail) UIKit.Button(_buttons, L.T("res.hq"), Palette.White, GM.GoToHeadquarters, 34).Place(UIKit.BR, -640, 60, 380, 96);
            UIKit.Button(_buttons, L.T("res.share"), Palette.Sky, () => StartCoroutine(Share()), 32, Color.white).Place(UIKit.BL, 60, 60, 330, 96);
            var brand = UIKit.Round(transform, Palette.Navy).Place(UIKit.TR, -60, -206, 620, 50);
            UIKit.Text(brand.transform, (GM.Localization.IsThai ? L.T("game.title") + "  |  " : "") + "COSPLAY RESCUE", 26, Color.white, TextAlignmentOptions.Center, true).Stretch(16, 0, 16, 0).Fit();

            if (Scene != null && Scene.hero != null)
            {
                Scene.hero.SetPose(ok ? CharacterPose.Cheer : CharacterPose.Sad);
                Scene.hero.SetExpression(ok ? Expression.Happy : Expression.Sad);
            }
        }

        static Color RankColor(MissionRank r) => r switch
        {
            MissionRank.S => Palette.Orange, MissionRank.A => Palette.Good, MissionRank.B => Palette.Sky,
            MissionRank.C => new Color32(0x8E, 0x4F, 0xE0, 255), _ => Palette.Bad
        };

        void Row(Transform p, string key, float v, float weight, int i)
        {
            float y = -88 - i * 66;
            UIKit.Text(p, L.T(key), 28, Palette.Navy, TextAlignmentOptions.Left, true).Place(UIKit.TL, 30, y, 260, 50).Fit();
            UIKit.Bar(p, v > 0.7f ? Palette.Good : v > 0.4f ? Palette.Yellow : Palette.Bad, out var f).Place(UIKit.TL, 296, y - 10, 260, 30);
            UIKit.SetFill(f, v);
            UIKit.Text(p, Mathf.RoundToInt(v * weight) + "/" + weight, 28, Palette.Navy, TextAlignmentOptions.Right, true).Place(UIKit.TL, 566, y, 110, 50);
        }

        void Update()
        {
            var r = GM.LastResult;
            if (_rank == null || r == null || GM.IsLoading) return;
            _t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((_t - 0.3f) / 0.8f);
            _total.text = Mathf.RoundToInt(r.score.total * k) + "/100";
            float s = _t < 0.9f ? 0 : Mathf.Lerp(2.4f, 1f, Mathf.Clamp01((_t - 0.9f) * 7));
            _rank.GetChild(0).localScale = Vector3.one * s;
            if (!_stamped && _t > 1.05f)
            {
                _stamped = true;
                GM.Audio.Play(r.stats.resolved ? Sfx.Success : Sfx.Fail);
                if (r.stats.resolved && Scene.hero != null) GM.Pool.Burst(GM.Content.confetti, Scene.hero.transform.position + Vector3.up * 2.6f);
            }
        }

        IEnumerator Share()
        {
            _buttons.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var png = tex.EncodeToPNG();
            Destroy(tex);
            _buttons.gameObject.SetActive(true);
            var r = GM.LastResult;
            string text = L.F("res.sharetext", r.score.rank, r.score.total, L.Time(r.stats.missionSeconds), r.excuse != null ? L.T(r.excuse.TextKey) : "-").Replace("\u200B", "");
            GM.Platform.CopyText(text);
            string where = GM.Platform.SaveImage("CosplayRescue_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png", png);
            GM.UI.Toast(L.F("res.shared", where), Palette.Good, Sfx.Shutter);
        }
    }
}
