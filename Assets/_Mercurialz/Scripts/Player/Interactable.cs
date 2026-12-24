using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>World object with one context-sensitive action.</summary>
    public sealed class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> All = new List<Interactable>();
        public string promptKey;
        public float range = 2.2f;
        public int priority;
        public Action Action;
        public Func<bool> Available;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Interactable Best(Vector3 pos)
        {
            Interactable best = null;
            float bestScore = float.MaxValue;
            foreach (var i in All)
            {
                if (i.Action == null || (i.Available != null && !i.Available())) continue;
                float d = Vector3.Distance(pos, i.transform.position);
                if (d > i.range) continue;
                float score = d - i.priority * 10;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }
    }
}
