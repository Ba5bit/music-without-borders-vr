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
