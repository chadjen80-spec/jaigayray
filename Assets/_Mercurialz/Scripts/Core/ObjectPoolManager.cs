using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Pools particle bursts and other short-lived prefabs. Instances live under this object across scenes.</summary>
    public sealed class ObjectPoolManager : MonoBehaviour
    {
        readonly Dictionary<Component, Stack<Component>> _free = new Dictionary<Component, Stack<Component>>();
        readonly List<(Component prefab, Component inst, float until)> _live = new List<(Component, Component, float)>();

        public T Get<T>(T prefab, Vector3 pos, float lifetime) where T : Component
        {
            if (prefab == null) return null;
            if (!_free.TryGetValue(prefab, out var stack)) _free[prefab] = stack = new Stack<Component>();
            Component c = null;
            while (stack.Count > 0 && c == null) c = stack.Pop();
            if (c == null) c = Instantiate(prefab, transform);
            c.transform.position = pos;
            c.gameObject.SetActive(true);
            _live.Add((prefab, c, Time.time + lifetime));
            return (T)c;
        }

        public void Burst(ParticleSystem prefab, Vector3 pos)
        {
            var p = Get(prefab, pos, 1.6f);
            if (p == null) return;
            p.Clear(true);
            p.Play(true);
        }

        void Update()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
                if (Time.time >= _live[i].until) Release(i);
        }

        void Release(int i)
        {
            var e = _live[i];
            _live[i] = _live[_live.Count - 1];
            _live.RemoveAt(_live.Count - 1);
            if (e.inst == null) return;
            e.inst.gameObject.SetActive(false);
            _free[e.prefab].Push(e.inst);
        }

        public void ReleaseAll()
        {
            for (int i = _live.Count - 1; i >= 0; i--) Release(i);
        }

        public int LiveCount => _live.Count;
    }
}
