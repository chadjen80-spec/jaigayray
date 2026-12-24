using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    public sealed class ProgressionManager : MonoBehaviour
    {
        public const int MaxLevel = 20;
        public const int MaxUpgrade = 5;

        SaveManager _save;
        ContentDatabase _content;
        SaveData D => _save.Data;

        public event Action<AchievementDefinition> AchievementUnlocked;

        public void Init(SaveManager save, ContentDatabase content)
        {
            _save = save;
            _content = content;
            EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (AbilityLevelOf(AbilityType.SprintBurst) == 0) SetAbility(AbilityType.SprintBurst, 1);
            if (!D.costumes.Contains("standard")) D.costumes.Add("standard");
            if (AbilityLevelOf(D.equipped) == 0) D.equipped = AbilityType.SprintBurst;
        }

        // ---- Level ----
        public static int XpForLevel(int level) => 60 * (level - 1) * level; // 0, 120, 360, 720 ...
        public static int LevelFromXp(int xp)
        {
            int l = 1;
            while (l < MaxLevel && xp >= XpForLevel(l + 1)) l++;
            return l;
        }

        public int Level => LevelFromXp(D.xp);
        public float LevelProgress
        {
            get
            {
                int l = Level;
                return l >= MaxLevel ? 1 : Mathf.InverseLerp(XpForLevel(l), XpForLevel(l + 1), D.xp);
            }
        }

        // ---- Abilities ----
        public int AbilityLevelOf(AbilityType t)
        {
            foreach (var a in D.abilities) if (a.type == t) return a.level;
            return 0;
        }

        void SetAbility(AbilityType t, int level)
        {
            foreach (var a in D.abilities) if (a.type == t) { a.level = level; return; }
            D.abilities.Add(new AbilityLevel { type = t, level = level });
        }

        public int NextAbilityCost(AbilityDefinition a)
        {
            int l = AbilityLevelOf(a.type);
            return l == 0 ? a.unlockCost : l < a.MaxLevel ? a.upgradeCosts[l - 1] : -1;
        }

        public bool TryBuyAbility(AbilityDefinition a)
        {
            int l = AbilityLevelOf(a.type);
            if (l == 0 && Level < a.unlockLevel) return false;
            int cost = NextAbilityCost(a);
            if (cost < 0 || !Spend(cost)) return false;
            SetAbility(a.type, l + 1);
            CheckAchievements();
            _save.Save();
            return true;
        }

        public List<AbilityType> UnlockedAbilities()
        {
            var list = new List<AbilityType>();
            foreach (var a in _content.abilities) if (AbilityLevelOf(a.type) > 0) list.Add(a.type);
            return list;
        }

        // ---- Stat upgrades ----
        public int UpgradeLevel(UpgradeType u) => u switch
        {
            UpgradeType.Stamina => D.staminaLevel, UpgradeType.Speed => D.speedLevel, _ => D.dashLevel
        };

        public static int UpgradeCost(int level) => 80 + level * 70;

        public bool TryBuyUpgrade(UpgradeType u)
        {
            int l = UpgradeLevel(u);
            if (l >= MaxUpgrade || !Spend(UpgradeCost(l))) return false;
            if (u == UpgradeType.Stamina) D.staminaLevel++;
            else if (u == UpgradeType.Speed) D.speedLevel++;
            else D.dashLevel++;
            CheckAchievements();
            _save.Save();
            return true;
        }

        public float StaminaMultiplier => _content.FindCharacter(D.character).stamina * (1 + D.staminaLevel * 0.1f);
        public float SpeedMultiplier => _content.FindCharacter(D.character).speed * (1 + D.speedLevel * 0.02f);
        public float DashMultiplier => _content.FindCharacter(D.character).dash * (1 + D.dashLevel * 0.08f);

        // ---- Costumes ----
        public bool TryBuyCostume(CostumeDefinition c)
        {
            if (D.costumes.Contains(c.id)) return false;
            if (!Spend(c.cost)) return false;
            D.costumes.Add(c.id);
            CheckAchievements();
            _save.Save();
            return true;
        }

        public CharacterLook PlayerLook() => LookFor(D.character, D.costume);

        public CharacterLook LookFor(string character, string costume)
        {
            var look = _content.FindCharacter(character).look;
            var c = _content.FindCostume(costume);
            look.outfit = Outfit.RescueVest;
            look.accessory = c.accessory;
            if (c.overrideHair) look.hair = c.hair;
            return look;
        }

        bool Spend(int coins)
        {
            if (D.coins < coins) return false;
            D.coins -= coins;
            return true;
        }

        // ---- Mission results ----
        public void Apply(MissionResult r, ReputationManager rep)
        {
            var inc = r.incident;
            int levelBefore = Level;
            float mult = ScoreCalculator.RewardMultiplier(r.score.rank);
            r.coins = Mathf.RoundToInt(inc.rewardCoins * mult * rep.CoinMultiplier * (r.daily ? 1.5f : 1f));
            r.xp = Mathf.RoundToInt(inc.rewardXp * mult);
            r.reputationDelta += r.stats.resolved ? inc.reputationGain : -inc.reputationLoss;
            rep.Add(r.stats.resolved ? inc.reputationGain : -inc.reputationLoss);
            D.coins += r.coins;
            D.xp += r.xp;

            if (r.stats.resolved)
            {
                D.casesClosed++;
                if (inc.isTutorial) D.tutorialDone = true;
                if (r.score.rank == MissionRank.S) D.perfectCases++;
                var rec = D.incidents.Find(i => i.id == inc.id);
                if (rec == null) { rec = new IncidentRecord { id = inc.id }; D.incidents.Add(rec); }
                rec.completed++;
                if (r.score.total > rec.bestScore) { rec.bestScore = r.score.total; r.newBest = true; }
                if (rec.bestTime <= 0 || r.stats.missionSeconds < rec.bestTime) rec.bestTime = r.stats.missionSeconds;
                if (r.excuse != null && !D.excuses.Contains(r.excuse.id)) { D.excuses.Add(r.excuse.id); r.newExcuse = true; }
            }

            if (r.daily)
            {
                string today = DailyChallenge.DateKey(DateTime.UtcNow);
                if (D.dailyDate != today) { D.dailyDate = today; D.dailyBest = 0; }
                D.dailyBest = Mathf.Max(D.dailyBest, r.score.total);
            }

            r.levelUp = Level > levelBefore;
            if (r.stats.resolved && r.score.rank == MissionRank.S) Unlock("rank_s");
            if (r.stats.resolved && r.stats.collisions == 0 && !inc.isTutorial) Unlock("no_bump");
            if (r.stats.nearMisses >= 5) Unlock("near_miss");
            if (r.daily && r.stats.resolved) Unlock("daily");
            if (r.stats.resolved && inc.category == IncidentCategory.FalseAccusation) Unlock("truth");
            CheckAchievements();
            _save.Save();
        }

        // ---- Achievements ----
        public void CheckAchievements()
        {
            if (D.casesClosed >= 1) Unlock("first_case");
            if (D.casesClosed >= 10) Unlock("ten_cases");
            if (D.excuses.Count >= 5) Unlock("excuse_5");
            if (D.excuses.Count >= _content.excuses.Count && _content.excuses.Count > 0) Unlock("excuse_all");
            if (D.reputation >= 85) Unlock("famous");
            if (D.costumes.Count >= 4) Unlock("fashion");
            int bosses = 0;
            foreach (var i in _content.incidents)
                if (i.suspect != null && i.suspect.isBoss && D.incidents.Exists(x => x.id == i.id)) bosses |= 1 << (int)i.suspect.ability;
            if (bosses == ((1 << 1) | (1 << 2) | (1 << 3))) Unlock("bosses");
        }

        public bool Unlock(string id)
        {
            if (D.achievements.Contains(id)) return false;
            var def = _content.achievements.Find(a => a.id == id);
            if (def == null) return false;
            D.achievements.Add(id);
            D.coins += def.coins;
            AchievementUnlocked?.Invoke(def);
            return true;
        }
    }
}
