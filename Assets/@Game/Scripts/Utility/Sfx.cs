using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace ProjectTA.Utility
{
    /// <summary>
    /// One-shot sound from Assets/@Game/Resources/Audio, addressed by file name ("swipe",
    /// "foley_footstep_gravel_1"). Clips load once on first use and a round-robin voice pool keeps overlapping
    /// hits from cutting each other off. Every voice rides the mixer's SFX group, so the settings
    /// toggle mutes them.
    /// </summary>
    public static class SfxPlayer
    {
        private const string CLIP_ROOT = "Audio/";
        private const int VOICE_COUNT = 8;
        private const string GROUP_NAME = "SFX";

        private static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private static AudioSource[] _voices;
        private static AudioMixerGroup _group;
        private static int _next;

        public static void SetMixer(AudioMixer mixer)
        {
            if (mixer == null)
            {
                return;
            }

            AudioMixerGroup[] groups = mixer.FindMatchingGroups(GROUP_NAME);
            _group = groups.Length > 0 ? groups[0] : null;

            if (_voices == null)
            {
                return;
            }

            foreach (AudioSource voice in _voices)
            {
                voice.outputAudioMixerGroup = _group;
            }
        }

        public static void Play(string clipName, float volume = 0.7f, float pitch = 1f)
        {
            AudioClip clip = Load(clipName);
            if (clip == null)
            {
                return;
            }

            AudioSource voice = NextVoice();
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        /// <summary>One of the given clips, with a touch of pitch drift so repeats do not machine-gun.</summary>
        public static void PlayOneOf(float volume, params string[] clipNames)
        {
            if (clipNames == null || clipNames.Length == 0)
            {
                return;
            }

            Play(clipNames[Random.Range(0, clipNames.Length)], volume, Random.Range(0.95f, 1.05f));
        }

        private static AudioClip Load(string clipName)
        {
            if (string.IsNullOrEmpty(clipName))
            {
                return null;
            }

            if (_clips.TryGetValue(clipName, out AudioClip cached))
            {
                return cached;
            }

            AudioClip clip = Resources.Load<AudioClip>(CLIP_ROOT + clipName);
            if (clip == null)
            {
                Debug.LogWarning("Sfx: no clip at Resources/" + CLIP_ROOT + clipName);
            }

            _clips[clipName] = clip;
            return clip;
        }

        private static AudioSource NextVoice()
        {
            // The voice root is DontDestroyOnLoad, but the statics outlive it whenever the domain is
            // kept alive (play-mode tests, "Enter Play Mode Options" with reload off): the cached
            // wrappers then point at destroyed sources and the next pitch/PlayOneshot throws.
            if (_voices == null || _voices[0] == null)
            {
                GameObject root = new GameObject("SfxVoices");
                Object.DontDestroyOnLoad(root);

                _voices = new AudioSource[VOICE_COUNT];
                for (int i = 0; i < VOICE_COUNT; i++)
                {
                    AudioSource voice = root.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 0f;
                    voice.outputAudioMixerGroup = _group;
                    _voices[i] = voice;
                }
            }

            AudioSource next = _voices[_next];
            _next = (_next + 1) % VOICE_COUNT;
            return next;
        }
    }
}
