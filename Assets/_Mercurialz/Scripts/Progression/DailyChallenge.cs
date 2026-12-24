using System;
using System.Collections.Generic;

namespace Mercurialz
{
    /// <summary>Deterministic incident, seed and modifier from the Bangkok calendar date.</summary>
    public static class DailyChallenge
    {
        public static string DateKey(DateTime utc) => utc.AddHours(7).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        public static int Seed(DateTime utc) => StableHash("cosplay-rescue-" + DateKey(utc));

        public static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) h = (h ^ c) * 16777619;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        public static MissionRequest Create(List<IncidentDefinition> incidents, DateTime utc)
        {
            int seed = Seed(utc);
            var r = new System.Random(seed);
            return new MissionRequest
            {
                incident = incidents[r.Next(incidents.Count)], seed = seed, daily = true,
                modifier = (MissionModifier)(1 + r.Next(4)), extraDifficulty = 1
            };
        }
    }
}
