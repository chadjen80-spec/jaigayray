using System;
using UnityEngine;

namespace Mercurialz
{
    [Serializable]
    public sealed class CharacterDefinition
    {
        public string id;
        public CharacterLook look;
        public float speed = 1f;
        public float stamina = 1f;
        public float dash = 1f;
        public string NameKey => "chr." + id + ".n";
        public string DescKey => "chr." + id + ".d";
    }

    /// <summary>Cosmetic only: costumes never change stats.</summary>
    [Serializable]
    public sealed class CostumeDefinition
    {
        public string id;
        public int cost;
        public Accessory accessory;
        public TraitColor hair;
        public bool overrideHair;
        public string NameKey => "cos." + id;
    }

    [Serializable]
    public sealed class AchievementDefinition
    {
        public string id;
        public int coins = 50;
        public string NameKey => "ach." + id + ".n";
        public string DescKey => "ach." + id + ".d";
    }

    [Serializable]
    public sealed class ExcuseDefinition
    {
        public string id;
        [Range(1, 5)] public int absurdity = 1;
        public string TextKey => "exc." + id + ".t";
        public string NoteKey => "exc." + id + ".n";
    }
}
