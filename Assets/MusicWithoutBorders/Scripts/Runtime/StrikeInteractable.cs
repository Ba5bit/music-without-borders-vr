using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Historic sound objects and simple "do one thing" exhibits: select (trigger/grip, ray or hand) or poke plays
    /// the sound; optional swing animation (Divine Bell striking log), optional hover-to-play (Korkyt Ata wind).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class StrikeInteractable : MonoBehaviour
    {
        public ExhibitAudio target;
        public float semitones;
        [Tooltip("Optional: transform pulled back and released when struck (bell log)")]
        public Transform swing;
        [Tooltip("Direction (in the swing object's parent space) towards the thing being struck")]
        public Vector3 swingDirection = Vector3.right;
        public float swingMetres = 0.35f;
        [Tooltip("Also play when the visitor just points at / waves over it")]
        public bool playOnHover;
        public float cooldown = 1.0f;
        float _last = -10f;
        Vector3 _rest;

        void Awake()
        {
            var si = GetComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(a => Strike(a.interactorObject));
            if (playOnHover) si.hoverEntered.AddListener(a => Strike(a.interactorObject));
            if (swing) _rest = swing.localPosition;
        }

        void Strike(IXRInteractor who)
        {
            Ring(who != null && MuseumGame.IsLeft(who.transform), transform.position);
        }

        /// <summary>Strike it: the log swings back and hits the bell (the sound comes on impact), or the drum just sounds.</summary>
        public void Ring(bool left, Vector3 at)
        {
            if (Time.time - _last < cooldown) return;
            _last = Time.time;
            if (swing) { StopAllCoroutines(); StartCoroutine(Swing(left)); ExhibitAudio.Haptic(left, 0.25f, 0.05f); }
            else Sound(left, at);
        }

        void Sound(bool left, Vector3 at)
        {
            if (target) target.PlayNote(semitones);
            ExhibitAudio.Haptic(left, 0.8f, 0.2f);
            var info = GetComponentInParent<ExhibitInfo>();
            if (info) MuseumGame.Pop(at, "", Ui.Accent(info.exhibitId), 1.1f);
        }

        /// <summary>Pull back, swing into the bell, ring on impact, rebound a few times and settle.</summary>
        IEnumerator Swing(bool left)
        {
            var dir = swingDirection.normalized;
            const float pull = 0.55f, hit = 0.28f, settle = 2.2f;
            for (float t = 0; t < 1f; t += Time.deltaTime / pull) { swing.localPosition = _rest - dir * (swingMetres * Ui.Smooth(t)); yield return null; }
            for (float t = 0; t < 1f; t += Time.deltaTime / hit) { swing.localPosition = _rest - dir * (swingMetres * (1f - t * t)); yield return null; }
            swing.localPosition = _rest;
            Sound(left, swing.position);
            for (float t = 0; t < settle; t += Time.deltaTime)
            {
                swing.localPosition = _rest - dir * (swingMetres * 0.35f * Mathf.Abs(Mathf.Sin(t * 3.4f)) * Mathf.Exp(-t * 2f));
                yield return null;
            }
            swing.localPosition = _rest;
        }
    }
}
