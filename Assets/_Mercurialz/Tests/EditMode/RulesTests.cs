using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Mercurialz.Tests
{
    public sealed class ScoreTests
    {
        static MissionStats Perfect() => new MissionStats
        {
            relevantTotal = 4, relevantSubmitted = 4, intercepted = true, chaseSeconds = 20, chaseLimit = 100,
            missionSeconds = 90, missionLimit = 320, resolved = true, accusationPenalty = 0.3f
        };

        [Test] public void Weights_AddUpToOneHundred() =>
            Assert.AreEqual(100, ScoreCalculator.EvidenceWeight + ScoreCalculator.InterceptWeight + ScoreCalculator.TimeWeight + ScoreCalculator.SafetyWeight);

        [Test] public void PerfectCase_IsRankS()
        {
            var b = ScoreCalculator.Calculate(Perfect());
            Assert.AreEqual(100, b.total);
            Assert.AreEqual(MissionRank.S, b.rank);
        }

        [Test] public void WrongAccusation_LowersEvidenceScoreAndRank()
        {
            var s = Perfect(); s.wrongAccusations = 1;
            var b = ScoreCalculator.Calculate(s);
            Assert.AreEqual(0.7f, b.evidence, 0.001f);
            Assert.AreEqual(88, b.total);
            Assert.AreEqual(MissionRank.A, b.rank);
        }

        [Test] public void IrrelevantEvidence_LowersScore()
        {
            var s = Perfect(); s.irrelevantSubmitted = 2;
            Assert.Less(ScoreCalculator.Calculate(s).total, 100);
        }

        [Test] public void Bumps_LowerSafety_NeverBelowZero()
        {
            var s = Perfect(); s.collisions = 50;
            Assert.AreEqual(0f, ScoreCalculator.Calculate(s).safety);
        }

        [Test] public void UnresolvedCase_IsAlwaysRankD_AndCapped()
        {
            var s = Perfect(); s.resolved = false;
            var b = ScoreCalculator.Calculate(s);
            Assert.AreEqual(MissionRank.D, b.rank);
            Assert.LessOrEqual(b.total, ScoreCalculator.UnresolvedCap);
        }

        [Test] public void EmptyStats_DoNotDivideByZero() => Assert.AreEqual(MissionRank.D, ScoreCalculator.Calculate(default).rank);

        [TestCase(90, MissionRank.S)] [TestCase(89, MissionRank.A)] [TestCase(78, MissionRank.A)] [TestCase(77, MissionRank.B)]
        [TestCase(62, MissionRank.B)] [TestCase(61, MissionRank.C)] [TestCase(45, MissionRank.C)] [TestCase(44, MissionRank.D)]
        public void RankThresholds(int score, MissionRank rank) => Assert.AreEqual(rank, ScoreCalculator.RankFor(score));
    }

    public sealed class SuspectTransitionTests
    {
        [Test] public void FullPath_IsLegal()
        {
            var path = new[] { SuspectState.Idle, SuspectState.Wander, SuspectState.Suspicious, SuspectState.Alert, SuspectState.Flee, SuspectState.Hide,
                SuspectState.Flee, SuspectState.Surrender, SuspectState.Intercepted, SuspectState.CaseCompleted };
            for (int i = 1; i < path.Length; i++) Assert.IsTrue(SuspectTransitions.CanTransition(path[i - 1], path[i]), path[i - 1] + " -> " + path[i]);
        }

        [Test] public void FairnessRules()
        {
            Assert.IsFalse(SuspectTransitions.CanTransition(SuspectState.Wander, SuspectState.Flee), "must show an alert before running");
            Assert.IsFalse(SuspectTransitions.CanTransition(SuspectState.Surrender, SuspectState.Flee), "surrender is final");
            Assert.IsFalse(SuspectTransitions.CanTransition(SuspectState.Flee, SuspectState.Wander));
            foreach (SuspectState to in Enum.GetValues(typeof(SuspectState))) Assert.IsFalse(SuspectTransitions.CanTransition(SuspectState.CaseCompleted, to));
        }
    }

    public sealed class MemoryStorage : ISaveStorage
    {
        public string Json;
        public string Read() => Json;
        public void Write(string json) => Json = json;
        public void Delete() => Json = null;
        public string Describe => "memory";
    }

    public sealed class SaveTests
    {
        string _dir;
        [SetUp] public void Up() { _dir = Path.Combine(Path.GetTempPath(), "cosplayrescue_test_" + Guid.NewGuid().ToString("N")); }
        [TearDown] public void Down() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Test] public void RoundTrip_KeepsEverything()
        {
            var d = new SaveData { xp = 321, coins = 77, reputation = 63, tutorialDone = true, equipped = AbilityType.FirmGrip };
            d.abilities.Add(new AbilityLevel { type = AbilityType.FirmGrip, level = 2 });
            d.incidents.Add(new IncidentRecord { id = "clip_spree", completed = 3, bestScore = 91, bestTime = 80.5f });
            d.excuses.Add("cat");
            d.settings.language = "en"; d.settings.music = 0.25f;
            var f = new FileSaveStorage(Path.Combine(_dir, "save.json"));
            f.Write(JsonUtility.ToJson(d));
            var r = SaveManager.Load(new FileSaveStorage(Path.Combine(_dir, "save.json")));
            Assert.AreEqual(JsonUtility.ToJson(d), JsonUtility.ToJson(r));
        }

        [Test] public void CorruptSave_FallsBackToBackup()
        {
            string p = Path.Combine(_dir, "save.json");
            var f = new FileSaveStorage(p);
            f.Write(JsonUtility.ToJson(new SaveData { coins = 10 }));
            f.Write(JsonUtility.ToJson(new SaveData { coins = 20 }));
            File.WriteAllText(p, "{ broken");
            Assert.AreEqual(10, SaveManager.Load(f).coins);
        }

        [Test] public void MissingOrEmptySave_StartsFresh()
        {
            Assert.AreEqual(0, SaveManager.Load(new MemoryStorage()).coins);
            Assert.AreEqual(0, SaveManager.Load(new MemoryStorage { Json = "   " }).coins);
        }

        [Test] public void Version1_IsMigrated()
        {
            var d = SaveManager.Parse("{\"version\":1,\"reputation\":720,\"coins\":-5,\"xp\":50}");
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
            Assert.AreEqual(72, d.reputation);
            Assert.AreEqual(0, d.coins);
            Assert.AreEqual(50, d.xp);
        }
    }

    public sealed class DailyTests
    {
        [Test] public void SameDay_GivesSameChallenge()
        {
            var list = Content.Db.incidents;
            var day = new DateTime(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);
            var a = DailyChallenge.Create(list, day); var b = DailyChallenge.Create(list, day.AddHours(10));
            Assert.AreSame(a.incident, b.incident);
            Assert.AreEqual(a.seed, b.seed);
            Assert.AreEqual(a.modifier, b.modifier);
            Assert.AreNotEqual(MissionModifier.None, a.modifier);
        }

        [Test] public void DayChanges_AtBangkokMidnight()
        {
            Assert.AreEqual("20261224", DailyChallenge.DateKey(new DateTime(2026, 12, 24, 16, 59, 0, DateTimeKind.Utc)));
            Assert.AreEqual("20261225", DailyChallenge.DateKey(new DateTime(2026, 12, 24, 17, 0, 0, DateTimeKind.Utc)));
        }
    }

    public sealed class ProgressionTests
    {
        GameObject _go; SaveManager _save; ProgressionManager _p; ReputationManager _rep;

        [SetUp] public void Up()
        {
            SaveManager.StorageOverride = new MemoryStorage();
            _go = new GameObject("p");
            _save = _go.AddComponent<SaveManager>(); _save.Init();
            _rep = _go.AddComponent<ReputationManager>(); _rep.Init(_save);
            _p = _go.AddComponent<ProgressionManager>(); _p.Init(_save, Content.Db);
        }
        [TearDown] public void Down() { SaveManager.StorageOverride = null; UnityEngine.Object.DestroyImmediate(_go); }

        static MissionResult Win(IncidentDefinition i, int score = 95) => new MissionResult
        {
            incident = i, stats = new MissionStats { resolved = true, missionSeconds = 80, collisions = 1 },
            score = new ScoreBreakdown { total = score, rank = ScoreCalculator.RankFor(score) }, excuse = Content.Db.excuses[0]
        };

        [Test] public void Levels_NeverGoDown_AsXpGrows()
        {
            int last = 1;
            for (int xp = 0; xp < 30000; xp += 37) { int l = ProgressionManager.LevelFromXp(xp); Assert.GreaterOrEqual(l, last); last = l; }
            Assert.AreEqual(ProgressionManager.MaxLevel, last);
        }

        [Test] public void Win_PaysAndIsSaved()
        {
            _p.Apply(Win(Content.Db.incidents[0]), _rep);
            Assert.Greater(_save.Data.coins, 0);
            Assert.AreEqual(1, _save.Data.casesClosed);
            Assert.Greater(_save.Data.reputation, 50);
            var reloaded = SaveManager.Load(SaveManager.StorageOverride);
            Assert.AreEqual(_save.Data.coins, reloaded.coins);
            Assert.AreEqual(1, reloaded.incidents.Count);
        }

        [Test] public void Loss_PaysLess_AndDoesNotCloseCase()
        {
            var r = Win(Content.Db.incidents[0]); r.stats.resolved = false; r.score.rank = MissionRank.D;
            _p.Apply(r, _rep);
            Assert.AreEqual(0, _save.Data.casesClosed);
            Assert.Less(_save.Data.reputation, 50);
            Assert.Less(r.coins, Content.Db.incidents[0].rewardCoins * 0.5f);
        }

        [Test] public void Shop_NeedsCoinsAndLevel()
        {
            var shout = Content.Db.FindAbility(AbilityType.StopShout);
            Assert.IsFalse(_p.TryBuyAbility(shout), "no coins");
            _save.Data.coins = 1000;
            Assert.IsTrue(_p.TryBuyAbility(shout));
            Assert.AreEqual(1000 - shout.unlockCost, _save.Data.coins);
            Assert.IsFalse(_p.TryBuyAbility(Content.Db.FindAbility(AbilityType.FirmGrip)), "level locked");
        }

        [Test] public void Upgrades_StopAtMaximum()
        {
            _save.Data.coins = 100000;
            for (int i = 0; i < ProgressionManager.MaxUpgrade; i++) Assert.IsTrue(_p.TryBuyUpgrade(UpgradeType.Stamina));
            Assert.IsFalse(_p.TryBuyUpgrade(UpgradeType.Stamina));
        }

        [Test] public void ThreeBosses_UnlockAchievement()
        {
            foreach (var id in new[] { "clip_spree", "low_angle", "shadow_fan" }) _p.Apply(Win(Content.Db.FindIncident(id)), _rep);
            CollectionAssert.Contains(_save.Data.achievements, "bosses");
        }

        [Test] public void Achievement_PaysOnce()
        {
            Assert.IsTrue(_p.Unlock("first_case")); int c = _save.Data.coins;
            Assert.IsFalse(_p.Unlock("first_case")); Assert.AreEqual(c, _save.Data.coins);
        }

        [Test] public void NextIncident_IsUnlocked_AndNeverAnImmediateRepeat()
        {
            var r = new System.Random(5);
            for (int i = 0; i < 200; i++)
            {
                var q = IncidentGenerator.Next(Content.Db.incidents, _save.Data, 1, "clip_spree", r);
                Assert.LessOrEqual(q.incident.unlockLevel, 1);
                Assert.AreNotEqual("clip_spree", q.incident.id);
            }
        }
    }
}
