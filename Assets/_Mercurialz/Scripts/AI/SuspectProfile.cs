using UnityEngine;

namespace Mercurialz
{
    /// <summary>Tunable behaviour of a suspect or boss archetype.</summary>
    [CreateAssetMenu(menuName = "Mercurialz/Suspect Profile")]
    public sealed class SuspectProfile : ScriptableObject
    {
        public string id;
        public bool isBoss;
        public SuspectAbilityType ability;
        [Tooltip("How many successful interceptions are needed before the suspect surrenders.")]
        public int composure = 2;
        public float fleeSpeed = 6.1f;
        public float burstSpeed = 8.4f;
        public float burstDuration = 1.3f;
        public float abilityCooldown = 11f;
        public float abilityWindup = 0.8f;
        public float abilityDuration = 6f;
        public CharacterPose idlePose = CharacterPose.Type;
        [Range(1, 6)] public int lineCount = 3;

        public string NameKey => "sus." + id + ".n";
        public string LineKey(int i) => "sus." + id + ".l" + (1 + Mathf.Abs(i) % lineCount);
        public string SignatureKey => "sus." + id + ".l1";
    }
}
