using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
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
            if (!isActiveAndEnabled) return; // leaving play mode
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
            yield return FlyHome();
        }

        /// <summary>Panel button: puts the hero straight onto its stage pad (for instruments too big to carry).</summary>
        public static void SendToStage(string exhibitId)
        {
            foreach (var h in FindObjectsByType<HeroInstrument>(FindObjectsSortMode.None))
            {
                if (h.name != exhibitId && !exhibitId.StartsWith(h.name) && !h.name.StartsWith(exhibitId)) continue;
                var mi = h.GetComponent<MuseumInstrument>();
                foreach (var pad in FindObjectsByType<PadSocket>(FindObjectsSortMode.None))
                {
                    if (mi == null || pad.padId != mi.padId) continue;
                    if (h._grab.isSelected)
                    {
                        if (h._grab.firstInteractorSelecting is PadSocket) return; // already there
                        h._grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)h._grab);
                    }
                    if (h._pending != null) { h.StopCoroutine(h._pending); h._pending = null; }
                    h._rb.isKinematic = true;
                    h._rb.useGravity = false;
                    h._pending = h.StartCoroutine(h.FlyTo(pad));
                    return;
                }
            }
        }

        /// <summary>Glides in an arc over people's heads and lands on its pad.</summary>
        IEnumerator FlyTo(PadSocket pad)
        {
            Sfx.Play("whoosh", 0.5f);
            Vector3 p0 = transform.position, p1 = pad.attachTransform.position; Quaternion r0 = transform.rotation, r1 = pad.attachTransform.rotation;
            float len = Mathf.Clamp(Vector3.Distance(p0, p1) * 0.16f, 1.6f, 3f), lift = Mathf.Max(0.4f, 2.2f - Mathf.Max(p0.y, p1.y));
            var accent = Ui.Accent(name); float spark = 0;
            for (float t = 0; t < 1f; t += Time.deltaTime / len)
            {
                if (_grab.isSelected) { _pending = null; yield break; }
                float e = Ui.Smooth(t);
                var p = Vector3.Lerp(p0, p1, e); p.y += lift * Mathf.Sin(Mathf.PI * e);
                transform.SetPositionAndRotation(p, Quaternion.Slerp(r0, r1, Ui.Smooth(t * 1.2f - 0.1f)));
                if ((spark -= Time.deltaTime) < 0f) { spark = 0.12f; MuseumGame.Pop(p, "", accent, 0.5f); }
                yield return null;
            }
            transform.SetPositionAndRotation(p1, r1);
            _pending = null;
            if (!_grab.isSelected) pad.interactionManager.SelectEnter((IXRSelectInteractor)pad, (IXRSelectInteractable)_grab);
        }

        /// <summary>Stage console: takes the instrument off its pad and flies it back to its room.</summary>
        public static void SendHome(string padId)
        {
            foreach (var h in FindObjectsByType<HeroInstrument>(FindObjectsSortMode.None))
            {
                var mi = h.GetComponent<MuseumInstrument>(); if (!mi || mi.padId != padId || !(h._grab.isSelected && h._grab.firstInteractorSelecting is PadSocket)) continue;
                h._leaving = true; // so its pad doesn't catch it again on the way out
                h._grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)h._grab);
                if (h._pending != null) h.StopCoroutine(h._pending);
                h._pending = h.StartCoroutine(h.FlyHome());
            }
        }

        bool _leaving;
        /// <summary>On its way back to its room: stage pads ignore it.</summary>
        public bool Leaving => _leaving;

        IEnumerator FlyHome()
        {
            Sfx.Play("whoosh", 0.4f);
            _leaving = true;
            _rb.isKinematic = true; _rb.useGravity = false; transform.SetParent(_homeParent, true);
            Vector3 p0 = transform.position; var r0 = transform.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.8f)
            {
                if (_grab.isSelected) { _pending = null; _leaving = false; yield break; }
                float e = Ui.Smooth(t); var p = Vector3.Lerp(p0, _homePos, e); p.y += 1.2f * Mathf.Sin(Mathf.PI * e);
                transform.SetPositionAndRotation(p, Quaternion.Slerp(r0, _homeRot, e)); yield return null;
            }
            ReturnHome();
        }

        public void ReturnHome()
        {
            _leaving = false;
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
}
