using TMPro;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Upgrades bought only with coins earned in play.</summary>
    public sealed class ShopScreen : ModalScreen
    {
        protected override string TitleKey => "hq.shop";

        protected override void HeaderExtras(RectTransform head) =>
            UIKit.Text(head, L.F("hq.coins", Data.coins), 34, Color.white, TextAlignmentOptions.Right, true).Place(UIKit.MR, -120, 0, 420, 60).Fit();

        protected override void BuildBody(RectTransform body)
        {
            var list = UIKit.Scroll(body, 12, out _);
            foreach (var a in GM.Content.abilities)
            {
                var def = a;
                int lv = GM.Progression.AbilityLevelOf(a.type);
                int cost = GM.Progression.NextAbilityCost(a);
                bool locked = lv == 0 && GM.Progression.Level < a.unlockLevel;
                Row(list, a.color, L.T(a.NameKey), L.T(a.DescKey), lv, a.MaxLevel, cost,
                    locked ? L.F("shop.level", a.unlockLevel) : null, () => GM.Progression.TryBuyAbility(def));
            }
            foreach (UpgradeType u in System.Enum.GetValues(typeof(UpgradeType)))
            {
                var up = u;
                int lv = GM.Progression.UpgradeLevel(u);
                int cost = lv >= ProgressionManager.MaxUpgrade ? -1 : ProgressionManager.UpgradeCost(lv);
                Row(list, Palette.Sky, L.T("upg." + u + ".n"), L.T("upg." + u + ".d"), lv, ProgressionManager.MaxUpgrade, cost, null, () => GM.Progression.TryBuyUpgrade(up));
            }
        }

        void Row(Transform list, Color color, string name, string desc, int level, int max, int cost, string locked, System.Func<bool> buy)
        {
            var row = UIKit.Round(list, new Color32(0xF0, 0xF4, 0xFA, 255), "Row");
            row.Height(124);
            var icon = UIKit.Round(row.transform, color).Place(UIKit.ML, 16, 0, 92, 92);
            UIKit.Text(icon.transform, level + "/" + max, 32, Color.white, TextAlignmentOptions.Center, true);
            UIKit.Text(row.transform, name, 34, Palette.Navy, TextAlignmentOptions.TopLeft, true).Stretch(128, 66, 300, 8).Fit();
            UIKit.Text(row.transform, desc, 26, Palette.NavyLight, TextAlignmentOptions.TopLeft).Stretch(128, 6, 300, 58).Fit(16);
            string label = locked ?? (cost < 0 ? L.T("shop.max") : cost == 0 ? L.T("shop.free") : L.F(level == 0 ? "shop.unlock" : "shop.upgrade", cost));
            var b = UIKit.Button(row.transform, label, Palette.Orange, () =>
            {
                bool ok = buy();
                GM.Audio.Play(ok ? Sfx.Coin : Sfx.Fail);
                if (ok) Rebuild();
            }, 28, Color.white);
            b.Place(UIKit.MR, -18, 0, 260, 76);
            b.interactable = locked == null && cost >= 0 && Data.coins >= cost;
        }
    }
}
