using System;
using System.Collections.Generic;

namespace Mercurialz
{
    [Serializable]
    public sealed class SettingsData
    {
        public float master = 0.8f, music = 0.6f, sfx = 0.9f, voice = 0.8f, ambient = 0.5f;
        public string language = "th";
        public bool southern;
        public int quality = -1; // -1: choose per platform on first run
        public bool fullscreen = true;
        public int width, height;
        public bool cameraShake = true;
        public float zoom = 8.5f;
    }

    [Serializable] public sealed class AbilityLevel { public AbilityType type; public int level; }
    [Serializable] public sealed class IncidentRecord { public string id; public int completed; public int bestScore; public float bestTime; }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int xp;
        public int coins;
        public int reputation = 50;
        public bool tutorialDone;
        public string character = "som";
        public string costume = "standard";
        public AbilityType equipped = AbilityType.SprintBurst;
        public List<AbilityLevel> abilities = new List<AbilityLevel>();
        public int staminaLevel, speedLevel, dashLevel;
        public List<string> costumes = new List<string>();
        public List<IncidentRecord> incidents = new List<IncidentRecord>();
        public List<string> achievements = new List<string>();
        public List<string> excuses = new List<string>();
        public int casesClosed;
        public int perfectCases;
        public string dailyDate = "";
        public int dailyBest;
        public SettingsData settings = new SettingsData();
    }
}
