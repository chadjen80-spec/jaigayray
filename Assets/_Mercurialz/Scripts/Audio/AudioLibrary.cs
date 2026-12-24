using System;
using UnityEngine;

namespace Mercurialz
{
    [CreateAssetMenu(menuName = "Mercurialz/Audio Library")]
    public sealed class AudioLibrary : ScriptableObject
    {
        [Serializable] public struct SfxEntry { public Sfx id; public AudioClip clip; [Range(0, 1)] public float volume; }
        [Serializable] public struct MusicEntry { public MusicTrack id; public AudioClip clip; }
        /// <summary>Voice hook: drop a recorded clip here with the matching dialogue key to replace the babble placeholder.</summary>
        [Serializable] public struct VoiceEntry { public string dialogueKey; public AudioClip clip; }

        public SfxEntry[] sfx = Array.Empty<SfxEntry>();
        public MusicEntry[] music = Array.Empty<MusicEntry>();
        public VoiceEntry[] voices = Array.Empty<VoiceEntry>();
        public AudioClip ambience;
    }
}
