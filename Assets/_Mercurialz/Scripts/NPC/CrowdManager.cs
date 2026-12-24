using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Spawns attendees, time-slices their decisions, and resolves bumps and near misses with the player.</summary>
    public sealed class CrowdManager : MonoBehaviour
    {
        const int ThinksPerFrame = 4;
        readonly List<NPCController> _npcs = new List<NPCController>();
        PlayerController _player;
        Camera _cam;
        int _cursor;

        public IReadOnlyList<NPCController> Npcs => _npcs;
        public event Action<NPCController> Bumped;
        public event Action<NPCController> NearMiss;
        public bool CountNearMisses { get; set; }

        public void Init(PlayerController player, Camera cam) { _player = player; _cam = cam; }

        public void Spawn(int count, WorldMap map, CharacterLook avoid, System.Random rng)
        {
            var gm = GameManager.Instance;
            for (int i = 0; i < count; i++)
            {
                var look = CharacterLook.Random(rng);
                // No innocent bystander may match the full suspect description.
                while (look.SharesAllTraits(avoid)) look = CharacterLook.Random(rng);
                var zone = map.zones[i % map.zones.Length];
                var npc = Create(look, zone.RandomPoint(rng), zone, rng);
                npc.BaseSpeed = 1.5f + (float)rng.NextDouble() * 1.2f;
                npc.Visual.SetShadows(gm.Platform.CrowdShadows);
            }
        }

        public NPCController Create(CharacterLook look, Vector3 pos, ZoneMarker zone, System.Random rng)
        {
            pos = WorldMap.SnapReachable(pos, _player.transform.position);
            var go = Instantiate(GameManager.Instance.Content.npc, pos, Quaternion.identity, transform);
            var npc = go.GetComponent<NPCController>();
            npc.Setup(look, pos, zone, rng);
            npc.Agent.avoidancePriority = 30 + _npcs.Count % 60;
            _npcs.Add(npc);
            return npc;
        }

        public void Remove(NPCController npc)
        {
            _npcs.Remove(npc);
            if (npc != null) Destroy(npc.gameObject);
        }

        /// <summary>Exempt an NPC from bump rules (suspects, officers, teammates).</summary>
        public readonly HashSet<NPCController> Exempt = new HashSet<NPCController>();

        void Update()
        {
            int n = _npcs.Count;
            if (n == 0 || _player == null) return;
            for (int k = 0; k < Mathf.Min(ThinksPerFrame, n); k++)
            {
                _cursor = (_cursor + 1) % n;
                var npc = _npcs[_cursor];
                npc.Think();
                var v = _cam.WorldToViewportPoint(npc.transform.position + Vector3.up);
                npc.SetOnScreen(v.x > -0.15f && v.x < 1.15f && v.y > -0.2f && v.y < 1.2f);
            }

            var p = _player.transform.position;
            float now = Time.time;
            bool fast = _player.Speed > 5.6f;
            for (int i = 0; i < n; i++)
            {
                var npc = _npcs[i];
                if (Exempt.Contains(npc)) continue;
                var d = npc.transform.position - p;
                d.y = 0;
                float sq = d.sqrMagnitude;
                if (sq > 2.6f) continue;
                if (sq < 0.55f)
                {
                    if (fast && now > npc.NextBump && !npc.IsStunned)
                    {
                        npc.NextBump = now + 2.5f;
                        npc.NextNearMiss = now + 2.5f;
                        npc.Stumble();
                        _player.Slow(0.45f, 0.45f);
                        Bumped?.Invoke(npc);
                    }
                    else npc.Nudge((sq > 0.0001f ? d.normalized : Vector3.right) * (2.5f * Time.deltaTime));
                }
                else if (fast && CountNearMisses && sq < 1.7f && now > npc.NextNearMiss && Vector3.Dot(d, _player.Velocity) < 0)
                {
                    // Already passed the attendee without touching them.
                    npc.NextNearMiss = now + 3f;
                    if (now > npc.NextBump) NearMiss?.Invoke(npc);
                }
            }
        }
    }
}
