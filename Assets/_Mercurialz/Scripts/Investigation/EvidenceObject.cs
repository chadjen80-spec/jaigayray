using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Evidence prop, or a marker over a witness. Explicit media is only ever a censored thumbnail.</summary>
    [RequireComponent(typeof(Interactable))]
    public sealed class EvidenceObject : MonoBehaviour
    {
        [SerializeField] MeshFilter prop;
        [SerializeField] SpriteRenderer halo;
        static readonly Dictionary<EvidenceType, Mesh> Meshes = new Dictionary<EvidenceType, Mesh>();

        EvidenceItem _item;
        NPCController _witness;
        float _highlightUntil, _t;

        public MeshFilter Prop { get => prop; set => prop = value; }
        public SpriteRenderer Halo { get => halo; set => halo = value; }

        public void Setup(EvidenceManager m, EvidenceItem item, NPCController witness)
        {
            _item = item; _witness = witness;
            if (!Meshes.TryGetValue(item.entry.type, out var mesh) || mesh == null) Meshes[item.entry.type] = mesh = BuildProp(item.entry.type);
            prop.sharedMesh = mesh;
            _t = item.position.x;
            var it = GetComponent<Interactable>();
            it.promptKey = witness != null ? "prompt.witness" : "prompt.evidence";
            it.priority = 2;
            it.Available = () => !_item.collected && IncidentManager.Instance != null && IncidentManager.Instance.Phase == MissionPhase.Investigate;
            it.Action = () =>
            {
                if (_witness != null)
                {
                    _witness.Face(IncidentManager.Instance.Player.transform.position);
                    _witness.Say(L.T("npc.witness"), 2.4f, "npc.witness");
                }
                m.Collect(_item);
            };
        }

        public void Highlight(float seconds) => _highlightUntil = Time.time + seconds;

        void Update()
        {
            _t += Time.deltaTime;
            var pos = _witness != null ? _witness.transform.position + Vector3.up * 1.75f : _item.position + Vector3.up * 0.75f;
            prop.transform.position = pos + Vector3.up * (Mathf.Sin(_t * 3) * 0.1f);
            prop.transform.rotation = Quaternion.Euler(0, _t * 90, 0);
            // Passers-by can push a witness aside, so the arrow and the map must follow the person.
            if (_witness != null) transform.position = _item.position = _witness.transform.position;
            bool hl = Time.time < _highlightUntil;
            float s = (hl ? 2.6f : 1.5f) + Mathf.Sin(_t * (hl ? 9 : 4)) * 0.2f;
            halo.transform.localScale = Vector3.one * s;
            halo.color = hl ? (Color)Palette.Orange : new Color(1f, 0.84f, 0f, 0.75f);
        }

        public void OnCollected()
        {
            var gm = GameManager.Instance;
            gm.Pool.Burst(gm.Content.stars, prop.transform.position);
            gm.Audio.Play(Sfx.Pickup);
            Retire();
        }

        public void Retire()
        {
            if (_witness != null) _witness.Wander();
            gameObject.SetActive(false);
        }

        static Mesh BuildProp(EvidenceType t)
        {
            var b = new MeshBuilder();
            var white = Palette.White;
            switch (t)
            {
                case EvidenceType.ChatLog:
                case EvidenceType.AccountRecord:
                    b.Box(Vector3.zero, new Vector3(0.36f, 0.66f, 0.07f), Palette.Navy);
                    b.Box(new Vector3(0, 0, 0.03f), new Vector3(0.3f, 0.54f, 0.03f), Palette.Glow(Palette.Sky));
                    b.Box(new Vector3(-0.04f, 0.13f, 0.045f), new Vector3(0.18f, 0.08f, 0.02f), Palette.Glow(white));
                    b.Box(new Vector3(0.04f, 0, 0.045f), new Vector3(0.18f, 0.08f, 0.02f), Palette.Glow(Palette.Yellow));
                    b.Box(new Vector3(-0.04f, -0.13f, 0.045f), new Vector3(0.18f, 0.08f, 0.02f), Palette.Glow(white));
                    break;
                case EvidenceType.CensoredImage:
                    b.Box(Vector3.zero, new Vector3(0.6f, 0.5f, 0.05f), white);
                    b.Box(new Vector3(0, 0.04f, 0.02f), new Vector3(0.5f, 0.34f, 0.03f), Palette.Muted);
                    b.Box(new Vector3(0, 0.04f, 0.04f), new Vector3(0.52f, 0.1f, 0.03f), Palette.Glow(Palette.Bad));
                    b.Box(new Vector3(0, 0.04f, -0.03f), new Vector3(0.52f, 0.1f, 0.03f), Palette.Glow(Palette.Bad));
                    break;
                case EvidenceType.CctvStill:
                    b.Box(new Vector3(0, 0, 0.05f), new Vector3(0.24f, 0.22f, 0.5f), white);
                    b.Cylinder(new Vector3(0, 0, 0.3f), 0.09f, 0.11f, 0.08f, Palette.Navy, 10, Quaternion.Euler(90, 0, 0));
                    b.Sphere(new Vector3(0.08f, 0.13f, -0.1f), Vector3.one * 0.035f, Palette.Glow(Palette.Bad), 6, 4);
                    break;
                case EvidenceType.WitnessStatement:
                    b.Cylinder(new Vector3(0, 0.02f, 0), 0.06f, 0.12f, 0.42f, Palette.Glow(Palette.Yellow), 8);
                    b.Sphere(new Vector3(0, -0.12f, 0), Vector3.one * 0.085f, Palette.Glow(Palette.Yellow), 8, 6);
                    break;
                default:
                    b.Box(Vector3.zero, new Vector3(0.5f, 0.36f, 0.04f), white);
                    b.Box(new Vector3(0, 0.12f, 0.01f), new Vector3(0.5f, 0.1f, 0.04f), Palette.Orange);
                    b.Box(new Vector3(-0.13f, -0.05f, 0.02f), new Vector3(0.14f, 0.16f, 0.03f), Palette.Navy);
                    break;
            }
            return b.Build("Evidence_" + t);
        }
    }
}
