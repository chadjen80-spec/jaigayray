using UnityEngine;

namespace Mercurialz
{
    /// <summary>Dither-fades a tall prop while it stands between the camera and the player. Sleeps when idle.</summary>
    public sealed class ObstructionFader : MonoBehaviour
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        float _fade = 1;
        public bool Hidden { get; set; }

        void Awake()
        {
            _renderers = GetComponentsInChildren<MeshRenderer>();
            _block = new MaterialPropertyBlock();
            enabled = false;
        }

        void Update()
        {
            _fade = Mathf.MoveTowards(_fade, Hidden ? 0.3f : 1f, Time.deltaTime * 5);
            bool solid = _fade >= 1f;
            _block.SetFloat(FadeId, _fade);
            foreach (var r in _renderers)
                if (r != null && r.GetComponent<TMPro.TMP_Text>() == null) r.SetPropertyBlock(solid ? null : _block);
            if (solid && !Hidden) enabled = false;
        }
    }
}
