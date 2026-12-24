using System;
using UnityEngine;

namespace Mercurialz
{
    public sealed class ReputationManager : MonoBehaviour
    {
        SaveManager _save;
        public event Action<int, int> Changed; // value, delta
        public int Value => _save.Data.reputation;

        public void Init(SaveManager save) => _save = save;

        public void Add(int delta)
        {
            int before = Value;
            _save.Data.reputation = Mathf.Clamp(before + delta, 0, 100);
            if (Value != before) Changed?.Invoke(Value, Value - before);
        }

        /// <summary>Reputation gives a modest coin bonus, never a requirement to keep playing.</summary>
        public float CoinMultiplier => Mathf.Lerp(0.8f, 1.2f, Value / 100f);
        public string TitleKey => Value >= 85 ? "rep.4" : Value >= 65 ? "rep.3" : Value >= 40 ? "rep.2" : Value >= 20 ? "rep.1" : "rep.0";
    }
}
