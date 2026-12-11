using System;
using UnityEngine;
using UnityEngine.XR;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Sound of one exhibit, spatialised from the object itself.
    /// Assign real clips when you have them; empty slots fall back to ProceduralAudio placeholders.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ExhibitAudio : MonoBehaviour
    {
        [Tooltip("Placeholder synth voice used while the clips below are empty")]
        public Voice voice = Voice.Pluck;
        [Tooltip("Base pitch of the placeholder voice in Hz (D3 = 146.8)")]
        public float baseHz = 146.83f;
        [Tooltip("2-5 s sample for the panel's Sound button")]
        public AudioClip sample;
        [Tooltip("30-60 s real recording for the panel's Performance button")]
        public AudioClip performance;
        [Tooltip("Optional one-shot used when strings / drum heads are touched. Pitched per zone.")]
        public AudioClip noteClip;
        [Range(0, 1)] public float volume = 0.9f;

        /// <summary>Raised whenever an instrument sounds because the visitor played it.</summary>
        public static event Action<ExhibitAudio> Played;

        AudioSource _src;
        AudioSource _perf;

        public AudioSource Source => _src ? _src : (_src = GetComponent<AudioSource>());

        void Awake()
        {
            Setup(Source);
            _perf = gameObject.AddComponent<AudioSource>();
            Setup(_perf);
        }

        static void Setup(AudioSource s)
        {
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f;
            s.maxDistance = 12f;
            s.dopplerLevel = 0f;
        }

        /// <summary>Play one note: semitones relative to the base pitch.</summary>
        public void PlayNote(float semitones, float velocity = 1f)
        {
            float ratio = Mathf.Pow(2f, semitones / 12f);
            Played?.Invoke(this);
            if (noteClip != null)
            {
                Source.pitch = ratio;
                Source.PlayOneShot(noteClip, volume * velocity);
                return;
            }
            Source.pitch = 1f;
            Source.PlayOneShot(ProceduralAudio.Note(voice, baseHz * ratio), volume * velocity);
        }

        /// <summary>Play a degree of the D pentatonic scale (0 = D). Used by the panel's note buttons.</summary>
        public void PlayScaleDegree(int degree)
        {
            int[] p = ProceduralAudio.Pentatonic;
            int semis = p[((degree % 5) + 5) % 5] + 12 * Mathf.FloorToInt(degree / 5f);
            // keep the instrument's register: transpose so degree 0 is the D nearest baseHz
            float dRef = 146.83f * Mathf.Pow(2f, Mathf.Round(Mathf.Log(baseHz / 146.83f, 2f)));
            PlayNoteHz(dRef * Mathf.Pow(2f, semis / 12f));
        }

        public void PlayNoteHz(float hz)
        {
            if (noteClip != null) { PlayNote(12f * Mathf.Log(hz / baseHz, 2f)); return; }
            Played?.Invoke(this);
            Source.pitch = 1f;
            Source.PlayOneShot(ProceduralAudio.Note(voice, hz), volume);
        }

        public void PlaySample()
        {
            if (sample != null) { Source.pitch = 1f; Source.PlayOneShot(sample, volume); }
            else PlayNote(0f);
        }

        // ------------------------------------------------------------------ the longer performance, with play / pause / stop / replay
        static ExhibitAudio _playing;
        bool _paused;

        /// <summary>A performance is loaded: playing, or paused part-way.</summary>
        public bool PerformanceActive => _perf && (_perf.isPlaying || _paused);
        public bool PerformancePlaying => _perf && _perf.isPlaying;
        /// <summary>0..1 through the performance.</summary>
        public float PerformanceProgress => _perf && _perf.clip ? Mathf.Clamp01(_perf.time / _perf.clip.length) : 0f;
        public float PerformanceLength => _perf && _perf.clip ? _perf.clip.length : 0f;

        /// <summary>Play, pause or resume. Only one performance plays at a time in the museum.</summary>
        public void TogglePerformance()
        {
            if (_perf.isPlaying) { _perf.Pause(); _paused = true; return; }
            if (_paused) { _paused = false; Solo(); _perf.UnPause(); return; }
            ReplayPerformance();
        }

        public void ReplayPerformance()
        {
            Solo(); _paused = false;
            _perf.clip = performance != null ? performance : ProceduralAudio.Phrase(voice, baseHz, name.GetHashCode() & 0xffff);
            _perf.volume = volume; _perf.time = 0f;
            _perf.Play();
            Played?.Invoke(this);
        }

        /// <summary>Stops the performance and any note still ringing.</summary>
        public void StopAll()
        {
            _paused = false;
            if (_perf) { _perf.Stop(); _perf.time = 0f; }
            Source.Stop();
            if (_playing == this) _playing = null;
        }

        void Solo() { if (_playing && _playing != this) _playing.StopAll(); _playing = this; }

        public static void Haptic(bool left, float amplitude = 0.5f, float seconds = 0.08f)
        {
            var dev = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            if (dev.isValid) dev.SendHapticImpulse(0u, amplitude, seconds);
        }
    }
}
