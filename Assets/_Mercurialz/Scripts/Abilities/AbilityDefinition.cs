using UnityEngine;

namespace Mercurialz
{
    [CreateAssetMenu(menuName = "Mercurialz/Ability")]
    public sealed class AbilityDefinition : ScriptableObject
    {
        public AbilityType type;
        public int unlockLevel = 1;
        public int unlockCost;
        public int[] upgradeCosts = { 150, 300 };
        public float cooldown = 15;
        public float duration = 4;
        public float power = 1;
        [Tooltip("Fractional improvement per upgrade level.")]
        public float upgradeBonus = 0.25f;
        public Color color = Color.white;

        public int MaxLevel => upgradeCosts.Length + 1;
        public string NameKey => "abi." + type + ".n";
        public string DescKey => "abi." + type + ".d";
        public string ShortKey => "abi." + type + ".s";
        public float PowerAt(int level) => power * (1 + upgradeBonus * (level - 1));
        public float DurationAt(int level) => duration * (1 + upgradeBonus * (level - 1));
        public float CooldownAt(int level) => cooldown * (1 - 0.12f * (level - 1));
    }
}
