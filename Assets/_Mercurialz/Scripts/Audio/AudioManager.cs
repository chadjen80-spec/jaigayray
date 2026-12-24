using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Central mixer. Volumes are applied in code because AudioMixer snapshots are limited on WebGL.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const int Voices = 12;
        AudioSource _musicA, _musicB, _ambient, _voice;
        readonly List<AudioSource> _pool = new List<AudioSource>();
        readonly Dictionary<Sfx, AudioLibrary.SfxEntry> _sfx = new Dictionary<Sfx, AudioLibrary.SfxEntry>();
        readonly Dictionary<string, AudioClip> _voices = new Dictionary<string, AudioClip>();
        AudioLibrary _lib;
        SettingsData _settings;
        MusicTrack _track;
        float _ambientTarget;
        int _next;

        public MusicTrack CurrentTrack => _track;
        public bool HasVoices => _voices.Count > 0 || _sfx.ContainsKey(Sfx.Babble);
        public bool HasAmbience => _lib != null && _lib.ambience != null;

        public void Init(AudioLibrary lib, SettingsData settings)
        {
            _lib = lib;
            _settings = settings;
            AudioListener.volume = 0.8f; // Headroom, so music, crowd, voice and an effect together do not clip.
            _musicA = Source(true); _musicB = Source(true); _ambient = Source(true); _voice = Source(false);
            for (int i = 0; i < Voices; i++) _pool.Add(Source(false));
            if (lib == null) return;
            foreach (var s in lib.sfx) _sfx[s.id] = s;
            foreach (var v in lib.voices) if (v.clip != null) _voices[v.dialogueKey] = v.clip;
            _ambient.clip = lib.ambience;
            _ambient.volume = 0;
            if (_ambient.clip != null) _ambient.Play();
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0;
            return s;
        }

        public void Bind(SettingsData s) => _settings = s;

        public void Play(Sfx id, float pitch = 1f, float volume = 1f)
        {
            if (_settings == null || !_sfx.TryGetValue(id, out var e) || e.clip == null) return;
            float v = _settings.master * _settings.sfx * e.volume * volume;
            if (v <= 0.001f) return;
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            s.pitch = pitch * Random.Range(0.96f, 1.04f);
            s.volume = v;
            s.clip = e.clip;
            s.Play();
        }

        /// <summary>Plays a recorded line if one is registered for the key, otherwise a comedic babble placeholder.</summary>
        public void Speak(string dialogueKey, float pitch = 1f)
        {
            if (_settings == null) return;
            AudioClip clip = null;
            if (dialogueKey != null) _voices.TryGetValue(dialogueKey, out clip);
            if (clip == null && _sfx.TryGetValue(Sfx.Babble, out var b)) clip = b.clip;
            if (clip == null || (_voice.isPlaying && _voice.clip == clip)) return; // Restarting mid-word clicks.
            _voice.clip = clip;
            _voice.pitch = pitch;
            _voice.volume = _settings.master * _settings.voice * 0.5f;
            _voice.Play();
        }

        public void Music(MusicTrack t)
        {
            if (_track == t || _lib == null) return;
            _track = t;
            AudioClip clip = null;
            foreach (var m in _lib.music) if (m.id == t) clip = m.clip;
            (_musicA, _musicB) = (_musicB, _musicA);
            _musicA.clip = clip;
            _musicA.volume = 0;
            if (clip != null) _musicA.Play();
        }

        public void Ambience(float level) => _ambientTarget = level;
        public void SetMusicPitch(float p) { if (_musicA != null) _musicA.pitch = p; }

        void Update()
        {
            if (_settings == null) return;
            float dt = Time.unscaledDeltaTime;
            float mv = _settings.master * _settings.music * 0.6f;
            _musicA.volume = Mathf.MoveTowards(_musicA.volume, mv, dt * 1.6f);
            _musicB.volume = Mathf.MoveTowards(_musicB.volume, 0, dt * 1.6f);
            if (_musicB.volume <= 0 && _musicB.isPlaying) _musicB.Stop();
            _ambient.volume = Mathf.MoveTowards(_ambient.volume, _ambientTarget * _settings.master * _settings.ambient, dt);
        }
    }
}
