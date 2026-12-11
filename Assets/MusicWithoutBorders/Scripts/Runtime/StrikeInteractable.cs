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

        void Awake()
        {
            var si = GetComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(a => Strike(a.interactorObject));
            if (playOnHover) si.hoverEntered.AddListener(a => Strike(a.interactorObject));
        }

        void Strike(IXRInteractor who)
        {
            if (Time.time - _last < cooldown) return;
            _last = Time.time;
            if (target) target.PlayNote(semitones);
            bool left = who != null && who.transform.name.ToLower().Contains("left");
            ExhibitAudio.Haptic(left, 0.7f, 0.15f);
            if (swing) StartCoroutine(Swing());
        }

        IEnumerator Swing()
        {
            Vector3 p0 = swing.localPosition;
            Vector3 dir = swingDirection.normalized;
            for (float t = 0; t < 1.8f; t += Time.deltaTime)
            {
                // pull back, swing into the bell, bounce and settle
                float x = swingMetres * Mathf.Cos(t * 6f) * Mathf.Exp(-t * 2.2f) * (t < 0.26f ? -1f : 1f) * Mathf.Min(1f, t * 8f);
                swing.localPosition = p0 + dir * Mathf.Min(0f, x);
                yield return null;
            }
            swing.localPosition = p0;
        }
    }
}
