using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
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
}
