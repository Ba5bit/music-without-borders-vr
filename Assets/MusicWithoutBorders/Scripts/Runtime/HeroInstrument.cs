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
                    h.transform.SetPositionAndRotation(pad.attachTransform.position, pad.attachTransform.rotation);
                    pad.interactionManager.SelectEnter((IXRSelectInteractor)pad, (IXRSelectInteractable)h._grab);
                    return;
                }
            }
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
}
