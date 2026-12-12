using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Build a Band: three stems start together at volume 0 on the same DSP clock, so they never drift.
    /// Placing an instrument on its pad fades its stem in; lifting it fades it out. All three pads filled
    /// triggers the finale (hall lights up, banner + "cousins" panel).
    /// Stems: the slots, else Resources/Sounds/Stems/{rhythm,harmony,melody} (48 kHz, same length, 8 bars at 90 BPM,
    /// recorded from the Sonic Pi stage script), else procedural placeholder loops.
    /// </summary>
    public class StageBand : MonoBehaviour
    {
        [System.Serializable]
        public class Part
        {
            public string padId;
            public string role;
            public AudioClip stem;
            [HideInInspector] public AudioSource source;
            [HideInInspector] public bool on;
            [System.NonSerialized] public bool muted;
        }

        public List<Part> parts = new List<Part>
        {
            new Part { padId = "KR", role = "rhythm" },
            new Part { padId = "KZ", role = "harmony" },
            new Part { padId = "VN", role = "melody" },
        };
        public float fadeSeconds = 1.5f;
        [Range(0, 1)] public float stemVolume = 0.8f;
        [Tooltip("Lights that rise for the finale")]
        public List<Light> finaleLights = new List<Light>();
        public GameObject finaleBanner;
        public UnityEngine.UI.Text nowPlayingLabel;

        readonly Dictionary<string, string> _labels = new Dictionary<string, string>();
        float[] _finaleBase;
        Coroutine _finaleCo;

        /// <summary>The whole band is on hold (stage console).</summary>
        public bool Paused { get; private set; }
        public bool AnyOn => parts.Exists(p => p.on);

        public void SetPaused(bool paused)
        {
            Paused = paused;
            foreach (var p in parts) if (p.source) { if (paused) p.source.Pause(); else p.source.UnPause(); }
        }

        /// <summary>All parts again from the first bar, still locked together.</summary>
        public void Restart()
        {
            Paused = false;
            double t0 = AudioSettings.dspTime + 0.15;
            foreach (var p in parts) if (p.source) { p.source.Stop(); p.source.time = 0f; p.source.PlayScheduled(t0); }
        }

        /// <summary>Mute or unmute one instrument that is standing on its pad.</summary>
        public void SetMuted(string padId, bool muted)
        {
            var p = parts.Find(x => x.padId == padId); if (p == null) return;
            p.muted = muted;
            if (p.source) StartCoroutine(Fade(p.source, p.on && !muted ? stemVolume : 0f));
        }

        IEnumerator Start()
        {
            double t0 = AudioSettings.dspTime + 0.5;
            foreach (var p in parts)
            {
                var go = new GameObject("Stem_" + p.role);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 2f;
                p.source = go.AddComponent<AudioSource>();
                var clip = p.stem != null ? p.stem : InstrumentSounds.Stem(p.role); // recorded from the Sonic Pi stage script
                p.source.clip = clip != null ? clip : ProceduralAudio.Stem(p.role);
                p.source.loop = true;
                p.source.volume = 0f;
                p.source.spatialBlend = 0.6f;
                p.source.minDistance = 4f;
                p.source.maxDistance = 30f;
                p.source.rolloffMode = AudioRolloffMode.Linear;
                p.source.playOnAwake = false;
                p.source.PlayScheduled(t0);
            }
            _finaleBase = new float[finaleLights.Count];
            for (int i = 0; i < finaleLights.Count; i++) _finaleBase[i] = finaleLights[i] ? finaleLights[i].intensity : 0;
            if (finaleBanner) finaleBanner.SetActive(false);
            UpdateLabel();
            yield break;
        }

        public void SetPad(string padId, bool on, MuseumInstrument inst)
        {
            var p = parts.Find(x => x.padId == padId);
            if (p == null) return;
            p.on = on; p.muted = false;
            MuseumGame.RaisePad(padId, on);
            if (on && Paused) SetPaused(false);
            if (on && inst != null) _labels[padId] = inst.displayName + " — " + inst.country;
            else _labels.Remove(padId);
            if (p.source) StartCoroutine(Fade(p.source, on ? stemVolume : 0f));
            UpdateLabel();
            bool all = parts.TrueForAll(x => x.on);
            if (finaleBanner) finaleBanner.SetActive(all);
            if (all) { Sfx.Play("fanfare", 0.6f); MuseumGame.Confetti(transform.position + Vector3.up * 2.4f, 110); }
            if (_finaleCo != null) StopCoroutine(_finaleCo);
            _finaleCo = StartCoroutine(FinaleLights(all ? 2.2f : 1f));
        }

        void UpdateLabel()
        {
            if (!nowPlayingLabel) return;
            nowPlayingLabel.text = _labels.Count == 0
                ? "Bring one instrument from each room"
                : string.Join("\n", _labels.Values) + (_labels.Count < 3 ? "\n…" + (3 - _labels.Count) + " more to go" : "");
        }

        IEnumerator Fade(AudioSource s, float to)
        {
            float from = s.volume;
            for (float t = 0; t < 1f; t += Time.deltaTime / fadeSeconds)
            {
                s.volume = Mathf.Lerp(from, to, t);
                yield return null;
            }
            s.volume = to;
        }

        IEnumerator FinaleLights(float mult)
        {
            if (_finaleBase == null) yield break;
            var start = new float[finaleLights.Count];
            for (int i = 0; i < finaleLights.Count; i++) start[i] = finaleLights[i] ? finaleLights[i].intensity : 0;
            for (float t = 0; t < 1f; t += Time.deltaTime / 2f)
            {
                for (int i = 0; i < finaleLights.Count; i++)
                    if (finaleLights[i]) finaleLights[i].intensity = Mathf.Lerp(start[i], _finaleBase[i] * mult, t);
                yield return null;
            }
        }
    }
}
