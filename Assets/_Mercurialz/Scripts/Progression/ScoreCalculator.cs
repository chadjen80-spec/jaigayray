using System;
using UnityEngine;

namespace Mercurialz
{
    [Serializable]
    public struct MissionStats
    {
        public int relevantTotal, relevantSubmitted, irrelevantSubmitted;
        public int wrongAccusations;
        public float accusationPenalty; // points of evidence accuracy lost per wrong accusation
        public bool intercepted;
        public float chaseSeconds, chaseLimit;
        public float missionSeconds, missionLimit;
        public int collisions;
        public int nearMisses;
        public bool resolved;
    }

    public struct ScoreBreakdown
    {
        public float evidence, interception, time, safety; // each 0..1
        public int total;                                  // 0..100
        public MissionRank rank;
    }

    /// <summary>Evidence 40, interception 25, time 20, attendee safety 15.</summary>
    public static class ScoreCalculator
    {
        public const float EvidenceWeight = 40, InterceptWeight = 25, TimeWeight = 20, SafetyWeight = 15;
        public const float CollisionPenalty = 0.125f;
        public const int UnresolvedCap = 45;

        public static ScoreBreakdown Calculate(MissionStats s)
        {
            var b = new ScoreBreakdown();
            float ev = s.relevantTotal > 0 ? s.relevantSubmitted / (float)s.relevantTotal : 0;
            ev -= s.irrelevantSubmitted * 0.15f;
            ev -= s.wrongAccusations * (s.accusationPenalty > 0 ? s.accusationPenalty : 0.3f);
            b.evidence = Mathf.Clamp01(ev);

            if (s.intercepted)
            {
                float used = s.chaseLimit > 0 ? Mathf.Clamp01(s.chaseSeconds / s.chaseLimit) : 0;
                b.interception = Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(0.35f, 1f, used));
            }

            if (s.resolved && s.missionLimit > 0)
                b.time = Mathf.Clamp01(1f - Mathf.InverseLerp(0.4f, 1f, s.missionSeconds / s.missionLimit) * 0.85f);

            // Near misses are flavour, but skilful weaving can offset one bump.
            float safety = 1f - s.collisions * CollisionPenalty + Mathf.Min(s.nearMisses, 10) * 0.0125f;
            b.safety = Mathf.Clamp01(safety);

            float total = b.evidence * EvidenceWeight + b.interception * InterceptWeight + b.time * TimeWeight + b.safety * SafetyWeight;
            b.total = Mathf.RoundToInt(total);
            if (!s.resolved) b.total = Mathf.Min(b.total, UnresolvedCap);
            b.rank = s.resolved ? RankFor(b.total) : MissionRank.D;
            return b;
        }

        public static MissionRank RankFor(int score) =>
            score >= 90 ? MissionRank.S : score >= 78 ? MissionRank.A : score >= 62 ? MissionRank.B : score >= 45 ? MissionRank.C : MissionRank.D;

        public static float RewardMultiplier(MissionRank r) =>
            r switch { MissionRank.S => 1.5f, MissionRank.A => 1.25f, MissionRank.B => 1f, MissionRank.C => 0.75f, _ => 0.25f };
    }
}
