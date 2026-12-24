using UnityEngine;
using UnityEngine.Rendering;

namespace Mercurialz
{
    /// <summary>Procedurally animated chibi rig. No Animator is used, so a crowd costs only a few transforms.</summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        [SerializeField] Material material;
        [SerializeField] CharacterLook look;
        [SerializeField] bool buildOnAwake;

        Transform _root, _hip, _head, _armL, _armR, _legL, _legR;
        MeshFilter _body, _headF, _face, _armLF, _armRF, _legLF, _legRF;
        MeshRenderer[] _renderers;
        MaterialPropertyBlock _mpb;
        float _phase, _time, _poseTime, _expressionUntil, _flash;
        Expression _baseExpression, _shown = (Expression)(-1);
        bool _built, _hasBlock;

        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        public CharacterLook Look => look;
        public CharacterPose Pose { get; private set; }
        public Transform HeadTransform => _head;
        public Material Material { get => material; set => material = value; }

        /// <summary>Raised on each footfall so the owner can play a step sound.</summary>
        public System.Action Footstep;

        void Awake()
        {
            if (buildOnAwake) Apply(look);
        }

        void Update()
        {
            // Stand-alone menu characters animate themselves; gameplay characters are ticked by their owner.
            if (buildOnAwake) Tick(Time.deltaTime, 0f);
        }

        public void Apply(CharacterLook l)
        {
            look = l;
            EnsureBuilt();
            _body.sharedMesh = CharacterMeshFactory.Body(l);
            _headF.sharedMesh = CharacterMeshFactory.Head(l);
            _armLF.sharedMesh = _armRF.sharedMesh = CharacterMeshFactory.Arm(l);
            _legLF.sharedMesh = _legRF.sharedMesh = CharacterMeshFactory.Leg(l);
            ShowFace(_baseExpression);
        }

        void EnsureBuilt()
        {
            if (_built) return;
            _built = true;
            _root = Node("Rig", transform, Vector3.zero);
            _hip = Node("Hip", _root, new Vector3(0, 0.16f, 0));
            _body = Part("Body", _hip, Vector3.zero);
            _head = Node("Head", _hip, new Vector3(0, 1.08f, 0));
            _headF = Part("HeadMesh", _head, Vector3.zero);
            _face = Part("Face", _head, Vector3.zero);
            _armL = Node("ArmL", _hip, new Vector3(-0.29f, 0.64f, 0));
            _armR = Node("ArmR", _hip, new Vector3(0.29f, 0.64f, 0));
            _armLF = Part("Mesh", _armL, Vector3.zero);
            _armRF = Part("Mesh", _armR, Vector3.zero);
            _legL = Node("LegL", _root, new Vector3(-0.13f, 0.31f, 0));
            _legR = Node("LegR", _root, new Vector3(0.13f, 0.31f, 0));
            _legLF = Part("Mesh", _legL, Vector3.zero);
            _legRF = Part("Mesh", _legR, Vector3.zero);
            _renderers = GetComponentsInChildren<MeshRenderer>(true);
            _mpb = new MaterialPropertyBlock();
            _phase = Random.value * 6f;
            _time = Random.value * 6f;
        }

        static Transform Node(string n, Transform p, Vector3 pos)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.localPosition = pos;
            return t;
        }

        MeshFilter Part(string n, Transform p, Vector3 pos)
        {
            var t = Node(n, p, pos);
            t.gameObject.layer = gameObject.layer;
            var f = t.gameObject.AddComponent<MeshFilter>();
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.shadowCastingMode = n == "Face" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            return f;
        }

        public void SetShadows(bool on)
        {
            EnsureBuilt();
            foreach (var r in _renderers)
                if (r.name != "Face") r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        public void SetVisible(bool on)
        {
            EnsureBuilt();
            _root.gameObject.SetActive(on);
        }

        public void SetLayer(int layer)
        {
            EnsureBuilt();
            foreach (var r in _renderers) r.gameObject.layer = layer;
        }

        public void SetPose(CharacterPose p)
        {
            if (Pose == p) return;
            Pose = p;
            _poseTime = 0;
        }

        public void SetExpression(Expression e, float seconds = 0)
        {
            if (seconds <= 0) _baseExpression = e;
            else _expressionUntil = Time.time + seconds;
            ShowFace(e);
        }

        void ShowFace(Expression e)
        {
            EnsureBuilt();
            if (_shown == e && _face.sharedMesh != null) return;
            _shown = e;
            _face.sharedMesh = CharacterMeshFactory.Face(e);
        }

        public void Flash() => _flash = 1f;

        public void SetFade(float fade)
        {
            _mpb.SetFloat(FadeId, fade);
            ApplyBlock(fade < 0.99f || _flash > 0);
        }

        void ApplyBlock(bool on)
        {
            if (!on && !_hasBlock) return;
            _hasBlock = on;
            foreach (var r in _renderers) r.SetPropertyBlock(on ? _mpb : null);
        }

        public void Tick(float dt, float speed)
        {
            if (!_built) return;
            _time += dt;
            _poseTime += dt;
            if (_expressionUntil > 0 && Time.time > _expressionUntil)
            {
                _expressionUntil = 0;
                ShowFace(_baseExpression);
            }
            if (_flash > 0)
            {
                _flash = Mathf.Max(0, _flash - dt * 4f);
                _mpb.SetFloat(FlashId, _flash);
                if (!_hasBlock) _mpb.SetFloat(FadeId, 1f);
                ApplyBlock(_flash > 0);
            }

            var hipRot = Quaternion.identity;
            var headRot = Quaternion.identity;
            float hipY = 0.16f, armL = 0, armR = 0, spreadL = 12, spreadR = -12, legL = 0, legR = 0;
            var rootRot = Quaternion.identity;
            var rootPos = Vector3.zero;

            switch (Pose)
            {
                case CharacterPose.Locomotion:
                    if (speed > 0.15f)
                    {
                        float before = _phase;
                        float run = Mathf.InverseLerp(2.5f, 7.5f, speed);
                        _phase += dt * Mathf.Lerp(7f, 21f, Mathf.Clamp01(speed / 8f));
                        if (Mathf.FloorToInt(before / Mathf.PI) != Mathf.FloorToInt(_phase / Mathf.PI)) Footstep?.Invoke();
                        float sw = Mathf.Sin(_phase);
                        float amp = Mathf.Lerp(28, 68, run);
                        legL = sw * amp; legR = -sw * amp;
                        // Sprinting switches to the "ninja" arms-back run.
                        armL = Mathf.Lerp(-sw * 34f, 95f + sw * 9f, run);
                        armR = Mathf.Lerp(sw * 34f, 95f - sw * 9f, run);
                        spreadL = Mathf.Lerp(12, 26, run); spreadR = -spreadL;
                        hipY += Mathf.Abs(Mathf.Cos(_phase)) * Mathf.Lerp(0.05f, 0.13f, run);
                        hipRot = Quaternion.Euler(Mathf.Lerp(3, 24, run), 0, sw * Mathf.Lerp(3, 6, run));
                        headRot = Quaternion.Euler(-Mathf.Lerp(2, 20, run), 0, -sw * 5);
                    }
                    else
                    {
                        hipY += Mathf.Sin(_time * 2.4f) * 0.012f;
                        headRot = Quaternion.Euler(Mathf.Sin(_time * 1.2f) * 2, Mathf.Sin(_time * 0.7f) * 9, 0);
                        armL = Mathf.Sin(_time * 2.4f) * 4; armR = -armL;
                    }
                    break;
                case CharacterPose.Surrender:
                    armL = armR = -168 + Mathf.Sin(_time * 22) * 5;
                    spreadL = 20; spreadR = -20;
                    hipRot = Quaternion.Euler(0, 0, Mathf.Sin(_time * 26) * 2.5f);
                    break;
                case CharacterPose.Stumble:
                    float k = Mathf.Clamp01(_poseTime / 0.7f);
                    rootRot = Quaternion.Euler(-Mathf.Sin(k * Mathf.PI) * 48, k * 360, 0);
                    rootPos = Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
                    armL = armR = -130 + Mathf.Sin(_time * 30) * 30;
                    if (_poseTime > 0.75f) SetPose(CharacterPose.Locomotion);
                    break;
                case CharacterPose.Photo:
                    hipRot = Quaternion.Euler(10, 0, 0);
                    armL = armR = -84; spreadL = -16; spreadR = 16;
                    break;
                case CharacterPose.Cheer:
                    float j = Mathf.Abs(Mathf.Sin(_time * 6));
                    rootPos = Vector3.up * (j * 0.35f);
                    armL = armR = -160 + j * 25; spreadL = 25; spreadR = -25;
                    legL = j * 20; legR = -j * 20;
                    break;
                case CharacterPose.Sad:
                    hipRot = Quaternion.Euler(16, 0, 0);
                    headRot = Quaternion.Euler(18 + Mathf.Sin(_time * 2) * 3, 0, 0);
                    armL = armR = -16;
                    break;
                case CharacterPose.Talk:
                    armR = -60 + Mathf.Sin(_time * 9) * 28; armL = -14;
                    headRot = Quaternion.Euler(Mathf.Sin(_time * 8) * 5, 0, Mathf.Sin(_time * 5) * 4);
                    break;
                case CharacterPose.Type:
                    armL = -62 + Mathf.Sin(_time * 24) * 8; armR = -62 - Mathf.Sin(_time * 24) * 8;
                    spreadL = -14; spreadR = 14;
                    headRot = Quaternion.Euler(20, Mathf.Sin(_time * 3) * 4, 0);
                    break;
                case CharacterPose.Sneak:
                    hipRot = Quaternion.Euler(30, Mathf.Sin(_time * 3) * 14, 0);
                    headRot = Quaternion.Euler(-20, Mathf.Sin(_time * 3) * 28, 0);
                    hipY -= 0.07f; armL = armR = -55;
                    break;
                case CharacterPose.Showoff:
                    armL = -158; armR = 24; spreadL = 34; spreadR = -34;
                    hipRot = Quaternion.Euler(0, Mathf.Sin(_time * 1.6f) * 16, 6);
                    headRot = Quaternion.Euler(0, 0, -8);
                    break;
            }

            float s = 1 - Mathf.Exp(-18 * dt);
            _root.localRotation = Pose == CharacterPose.Stumble ? rootRot : Quaternion.Slerp(_root.localRotation, rootRot, s);
            _root.localPosition = rootPos;
            _hip.localPosition = new Vector3(0, hipY, 0);
            _hip.localRotation = Quaternion.Slerp(_hip.localRotation, hipRot, s);
            _head.localRotation = Quaternion.Slerp(_head.localRotation, headRot, s);
            _armL.localRotation = Quaternion.Slerp(_armL.localRotation, Quaternion.Euler(armL, 0, -spreadL), s);
            _armR.localRotation = Quaternion.Slerp(_armR.localRotation, Quaternion.Euler(armR, 0, -spreadR), s);
            _legL.localRotation = Quaternion.Euler(legL, 0, 0);
            _legR.localRotation = Quaternion.Euler(legR, 0, 0);
        }
    }
}
