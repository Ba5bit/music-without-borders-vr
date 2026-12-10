using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
    /// <summary>Which stage pad an instrument belongs to: KR (red, rhythm), KZ (teal, harmony), VN (violet, melody).</summary>
    public class MuseumInstrument : MonoBehaviour
    {
        public string padId = "KZ";
        public string displayName = "Dombra";
        public string country = "Kazakhstan";
    }

    /// <summary>
    /// Hero instrument: pick it up, carry it to its pad. Dropped anywhere else, it falls to the floor and
    /// returns to its room plinth after <see cref="returnAfter"/> seconds, so nobody gets stuck.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HeroInstrument : MonoBehaviour
    {
        public float returnAfter = 10f;
        Vector3 _homePos;
        Quaternion _homeRot;
        Transform _homeParent;
        XRGrabInteractable _grab;
        Rigidbody _rb;
        Coroutine _pending;

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _rb = GetComponent<Rigidbody>();
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _homeParent = transform.parent;
            _grab.selectEntered.AddListener(_ => { if (_pending != null) StopCoroutine(_pending); _pending = null; });
            _grab.selectExited.AddListener(OnReleased);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            if (_pending != null) StopCoroutine(_pending);
            _pending = StartCoroutine(AfterRelease());
        }

        IEnumerator AfterRelease()
        {
            yield return null;
            yield return new WaitForFixedUpdate();
            if (_grab.isSelected) yield break; // a socket (stage pad) took it
            _rb.isKinematic = false;
            _rb.useGravity = true;
            float t = 0f;
            while (t < returnAfter)
            {
                if (_grab.isSelected) yield break;
                if (transform.position.y < -5f) break;
                t += Time.deltaTime;
                yield return null;
            }
            ReturnHome();
        }

        public void ReturnHome()
        {
            if (!_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            _rb.isKinematic = true;
            _rb.useGravity = false;
            transform.SetParent(_homeParent, true);
            transform.SetPositionAndRotation(_homePos, _homeRot);
            _pending = null;
        }
    }

    /// <summary>Side exhibit: "inspect" by grabbing it; when released it glides back to its vitrine/stand.</summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class InspectReturn : MonoBehaviour
    {
        public float returnTime = 0.6f;
        Vector3 _homePos;
        Quaternion _homeRot;
        XRGrabInteractable _grab;
        Coroutine _co;

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _grab.selectEntered.AddListener(_ => { if (_co != null) StopCoroutine(_co); });
            _grab.selectExited.AddListener(_ => _co = StartCoroutine(Glide()));
        }

        IEnumerator Glide()
        {
            yield return null;
            if (_grab.isSelected) yield break;
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / returnTime)
            {
                float e = t * t * (3f - 2f * t);
                transform.SetPositionAndRotation(Vector3.Lerp(p0, _homePos, e), Quaternion.Slerp(r0, _homeRot, e));
                yield return null;
            }
            transform.SetPositionAndRotation(_homePos, _homeRot);
        }
    }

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

    /// <summary>
    /// Stage pad. Accepts only the instrument with the matching padId; a wrong one doesn't snap and the
    /// pad ring blinks as a hint. Tells the StageBand when its instrument arrives or leaves.
    /// </summary>
    public class PadSocket : XRSocketInteractor
    {
        [Header("Music Without Borders")]
        public string padId = "KZ";
        public StageBand band;
        public Renderer ring;
        public Light spot;
        public GameObject beam;
        float _lastBlink = -10f;

        bool Matches(IXRInteractable i)
        {
            var mi = i?.transform.GetComponent<MuseumInstrument>();
            return mi != null && mi.padId == padId;
        }

        public override bool CanHover(UnityEngine.XR.Interaction.Toolkit.Interactables.IXRHoverInteractable interactable)
        {
            bool ok = base.CanHover(interactable) && Matches(interactable);
            if (!ok && interactable != null && interactable.transform.GetComponent<MuseumInstrument>() != null && Time.time - _lastBlink > 1.5f)
            {
                _lastBlink = Time.time;
                StartCoroutine(Blink());
            }
            return ok;
        }

        public override bool CanSelect(IXRSelectInteractable interactable) => base.CanSelect(interactable) && Matches(interactable);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (band) band.SetPad(padId, true, args.interactableObject.transform.GetComponent<MuseumInstrument>());
            if (spot) spot.enabled = true;
            if (beam) beam.SetActive(true);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (band) band.SetPad(padId, false, null);
            if (spot) spot.enabled = false;
            if (beam) beam.SetActive(false);
        }

        IEnumerator Blink()
        {
            if (!ring) yield break;
            for (int i = 0; i < 6; i++)
            {
                ring.enabled = !ring.enabled;
                yield return new WaitForSeconds(0.12f);
            }
            ring.enabled = true;
        }
    }
}
