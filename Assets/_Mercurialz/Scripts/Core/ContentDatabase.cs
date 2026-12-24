using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Single reference point for generated content.</summary>
    [CreateAssetMenu(menuName = "Mercurialz/Content Database")]
    public sealed class ContentDatabase : ScriptableObject
    {
        [Header("Gameplay data")]
        public IncidentDefinition tutorial;
        public List<IncidentDefinition> incidents = new List<IncidentDefinition>();
        public List<AbilityDefinition> abilities = new List<AbilityDefinition>();
        public List<CharacterDefinition> characters = new List<CharacterDefinition>();
        public List<CostumeDefinition> costumes = new List<CostumeDefinition>();
        public List<AchievementDefinition> achievements = new List<AchievementDefinition>();
        public List<ExcuseDefinition> excuses = new List<ExcuseDefinition>();

        [Header("Prefabs")]
        public GameObject player;
        public GameObject npc;
        public GameObject evidence;
        public GameObject cart;
        public GameObject barrier;
        public ParticleSystem puff;
        public ParticleSystem stars;
        public ParticleSystem dust;
        public ParticleSystem confetti;

        [Header("Presentation")]
        public TMP_FontAsset font;
        public TMP_FontAsset fontBold;
        public Material toonMaterial;
        public Sprite roundedSprite;
        public Sprite circleSprite;
        public Sprite arrowSprite;
        public Sprite haloSprite;
        public Sprite ringSprite;
        public Sprite logoSprite;
        public TextAsset strings;
        public AudioLibrary audio;

        public IncidentDefinition FindIncident(string id)
        {
            if (tutorial != null && tutorial.id == id) return tutorial;
            return incidents.Find(i => i.id == id);
        }

        public AbilityDefinition FindAbility(AbilityType t) => abilities.Find(a => a.type == t);
        public ExcuseDefinition FindExcuse(string id) => excuses.Find(e => e.id == id);
        public CharacterDefinition FindCharacter(string id) => characters.Find(c => c.id == id) ?? characters[0];
        public CostumeDefinition FindCostume(string id) => costumes.Find(c => c.id == id) ?? costumes[0];
    }
}
