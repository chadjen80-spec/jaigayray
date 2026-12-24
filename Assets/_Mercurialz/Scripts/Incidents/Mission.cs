using System.Collections.Generic;

namespace Mercurialz
{
    public sealed class MissionRequest
    {
        public IncidentDefinition incident;
        public int seed;
        public bool daily;
        public MissionModifier modifier;
        public int extraDifficulty;
        public int Difficulty => incident.difficulty + extraDifficulty;
    }

    public sealed class MissionResult
    {
        public IncidentDefinition incident;
        public MissionStats stats;
        public ScoreBreakdown score;
        public ExcuseDefinition excuse;
        public string failKey;
        public bool daily, newBest, newExcuse, levelUp;
        public int coins, xp, reputationDelta;
    }

    /// <summary>Chooses the next incident: unlocked by level, least-played first, never an immediate repeat.</summary>
    public static class IncidentGenerator
    {
        public static List<IncidentDefinition> Available(List<IncidentDefinition> all, int level) =>
            all.FindAll(i => i.unlockLevel <= level);

        public static MissionRequest Next(List<IncidentDefinition> all, SaveData save, int level, string lastId, System.Random r)
        {
            var pool = Available(all, level);
            if (pool.Count > 1) pool.RemoveAll(i => i.id == lastId);
            int Completed(IncidentDefinition d) => save.incidents.Find(x => x.id == d.id)?.completed ?? 0;
            int min = int.MaxValue;
            foreach (var i in pool) min = System.Math.Min(min, Completed(i));
            pool.RemoveAll(i => Completed(i) > min + 1);
            return Create(pool[r.Next(pool.Count)], save, r);
        }

        public static MissionRequest Create(IncidentDefinition d, SaveData save, System.Random r)
        {
            int done = save.incidents.Find(x => x.id == d.id)?.completed ?? 0;
            return new MissionRequest
            {
                incident = d,
                seed = r.Next(),
                extraDifficulty = d.isTutorial ? 0 : System.Math.Min(3, done),
                modifier = !d.isTutorial && save.casesClosed >= 3 && r.NextDouble() < 0.5 ? (MissionModifier)(1 + r.Next(4)) : MissionModifier.None
            };
        }
    }
}
