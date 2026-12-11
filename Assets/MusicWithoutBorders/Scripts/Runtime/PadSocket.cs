using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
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
