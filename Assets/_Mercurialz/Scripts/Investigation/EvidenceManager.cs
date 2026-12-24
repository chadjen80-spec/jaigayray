using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>One collected or collectable piece of fictional evidence in the current mission.</summary>
    public sealed class EvidenceItem
    {
        public EvidenceEntry entry;
        public bool collected;
        public bool validated; // the lawyer ability exposed whether it is relevant
        public bool selected;
        public EvidenceObject view;
        public Vector3 position;
    }

    /// <summary>Spawns evidence, tracks what the player knows, and scores accuracy.</summary>
    public sealed class EvidenceManager : MonoBehaviour
    {
        readonly List<EvidenceItem> _items = new List<EvidenceItem>();
        IncidentDefinition _incident;

        public IReadOnlyList<EvidenceItem> Items => _items;
        public event Action<EvidenceItem> Collected;
        public CharacterLook SuspectLook { get; private set; }

        public void Init(IncidentDefinition incident, CharacterLook suspect, WorldMap map, CrowdManager crowd, System.Random rng)
        {
            _incident = incident;
            SuspectLook = suspect;
            var used = new HashSet<Vector3>();
            foreach (var e in incident.evidence)
            {
                var item = new EvidenceItem { entry = e, position = map.TakeEvidenceSpot(e.zone, rng, used) };
                var go = Instantiate(GameManager.Instance.Content.evidence, item.position, Quaternion.identity, transform);
                item.view = go.GetComponent<EvidenceObject>();
                NPCController witness = null;
                if (e.type == EvidenceType.WitnessStatement)
                {
                    var look = CharacterLook.Random(rng);
                    while (look.SharesAllTraits(suspect)) look = CharacterLook.Random(rng);
                    witness = crowd.Create(look, item.position, map.Zone(e.zone), rng);
                    witness.Stand(CharacterPose.Talk);
                    crowd.Exempt.Add(witness);
                }
                item.view.Setup(this, item, witness);
                _items.Add(item);
            }
        }

        public void Collect(EvidenceItem item)
        {
            if (item.collected) return;
            item.collected = true;
            item.view.OnCollected();
            Collected?.Invoke(item);
        }

        public int CollectedRelevant { get { int n = 0; foreach (var i in _items) if (i.collected && i.entry.relevant) n++; return n; } }
        public int CollectedCount { get { int n = 0; foreach (var i in _items) if (i.collected) n++; return n; } }
        public bool HasEnough => CollectedRelevant >= _incident.minEvidence;

        public bool Knows(TraitKind t)
        {
            foreach (var i in _items) if (i.collected && i.entry.relevant && i.entry.reveals == t) return true;
            return false;
        }

        public string Body(EvidenceItem i) => L.F(i.entry.BodyKey, TraitText(i.entry.reveals));

        public string TraitText(TraitKind t) => t switch
        {
            TraitKind.Hair => L.F("trait.hair", L.Color(SuspectLook.hair)),
            TraitKind.Top => L.F("trait.top", L.Color(SuspectLook.top)),
            TraitKind.Accessory => L.F("trait.accessory", L.Accessory(SuspectLook.accessory)),
            _ => ""
        };

        public void Highlight(float seconds)
        {
            foreach (var i in _items) if (!i.collected && i.entry.relevant) i.view.Highlight(seconds);
        }

        public void ValidateAll()
        {
            foreach (var i in _items) i.validated = true;
        }

        public void RemoveRemaining()
        {
            foreach (var i in _items) if (!i.collected && i.view != null) i.view.Retire();
        }

        public EvidenceItem Nearest(Vector3 p, bool relevantOnly)
        {
            EvidenceItem best = null;
            float bd = float.MaxValue;
            foreach (var i in _items)
            {
                if (i.collected || (relevantOnly && !i.entry.relevant)) continue;
                float d = (i.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
    }
}
