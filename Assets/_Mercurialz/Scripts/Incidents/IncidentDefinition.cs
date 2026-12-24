using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    [Serializable]
    public sealed class EvidenceEntry
    {
        public string id;
        public EvidenceType type;
        public TraitKind reveals;
        public bool relevant = true;
        public ZoneId zone;

        public string TitleKey => "ev." + id + ".t";
        public string BodyKey => "ev." + id + ".d";
    }

    /// <summary>Data-driven incident. All people, accounts and evidence are fictional.</summary>
    [CreateAssetMenu(menuName = "Mercurialz/Incident")]
    public sealed class IncidentDefinition : ScriptableObject
    {
        public string id;
        public IncidentCategory category;
        public SuspectProfile suspect;
        [Range(1, 5)] public int difficulty = 1;
        public float timeLimit = 300;
        public float chaseTimeLimit = 90;
        public ZoneId reporterZone;
        public ZoneId suspectZone;
        public int minEvidence = 3;
        public int candidateCount = 4;
        public List<EvidenceEntry> evidence = new List<EvidenceEntry>();
        [Tooltip("The report itself points at the wrong person; only evidence tells the truth.")]
        public bool misleadingReport;
        public bool isTutorial;
        public int unlockLevel = 1;
        public int rewardCoins = 100;
        public int rewardXp = 100;
        public int reputationGain = 6;
        public int reputationLoss = 8;
        public string[] excuseIds = Array.Empty<string>();

        public string TitleKey => "inc." + id + ".t";
        public string SummaryKey => "inc." + id + ".s";
        public string ReportKey => "inc." + id + ".r";
        public string ThanksKey => "inc." + id + ".k";
        public string CategoryKey => "cat." + category;

        public int RelevantCount
        {
            get { int n = 0; foreach (var e in evidence) if (e.relevant) n++; return n; }
        }

        public bool Validate(out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(id)) error = "missing id";
            else if (suspect == null) error = "missing suspect profile";
            else if (RelevantCount < minEvidence) error = "not enough relevant evidence";
            else if (candidateCount < 2) error = "needs at least two candidates";
            else if (excuseIds.Length == 0) error = "no excuse";
            else
            {
                bool h = false, t = false, a = false;
                foreach (var e in evidence)
                {
                    h |= e.relevant && e.reveals == TraitKind.Hair;
                    t |= e.relevant && e.reveals == TraitKind.Top;
                    a |= e.relevant && e.reveals == TraitKind.Accessory;
                }
                if (!(h && t && a)) error = "evidence must reveal hair, top and accessory";
            }
            return error == null;
        }
    }
}
