using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Stage pad. Accepts only the instrument with the matching padId; a wrong one doesn't snap and the pad ring blinks as a hint.
    /// While its instrument is being carried the ring breathes to say "here". When the instrument lands, the pad's own colour
    /// floods it: a beam grows, the spotlight comes up, and the band part joins in.
    /// </summary>
    public class PadSocket : XRSocketInteractor
    {
        [Header("Music Without Borders")]
        public string padId = "KZ";
        public StageBand band;
        public Renderer ring;
        public Light spot;
        public GameObject beam;
        float _lastBlink = -10f, _full, _k, _seek;
        MuseumInstrument _hero;
        Vector3 _ringScale; Renderer _beamR; MaterialPropertyBlock _mpb; Color _beamCol;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        protected override void Start()
        {
            base.Start();
            if (spot) _full = spot.intensity;
            if (ring) _ringScale = ring.transform.localScale;
            if (beam) { _beamR = beam.GetComponent<Renderer>(); _beamCol = _beamR.sharedMaterial.GetColor(BaseColor); _mpb = new MaterialPropertyBlock(); }
            foreach (var m in FindObjectsByType<MuseumInstrument>(FindObjectsSortMode.None)) if (m.padId == padId) _hero = m;
        }

        void LateUpdate()
        {
            // light and beam fade instead of switching
            _k = Mathf.MoveTowards(_k, hasSelection ? 1f : 0f, Time.deltaTime * (hasSelection ? 0.9f : 1.8f));
            bool lit = _k > 0.005f; float e = Ui.Smooth(_k);
            if (spot) { spot.enabled = lit; spot.intensity = _full * e; }
            if (_beamR)
            {
                if (beam.activeSelf != lit) beam.SetActive(lit);
                if (lit) { var c = _beamCol; c.a *= e * (0.88f + 0.12f * Mathf.Sin(Time.time * 2.1f + padId[0])); _mpb.SetColor(BaseColor, c); _beamR.SetPropertyBlock(_mpb); }
            }
            if (ring)
            {
                var g = _hero ? _hero.GetComponent<XRGrabInteractable>() : null;
                bool carried = g && g.isSelected && !hasSelection;
                _seek = Mathf.MoveTowards(_seek, carried ? 1 : 0, Time.deltaTime * 2f);
                ring.transform.localScale = _ringScale * (1f + _seek * (0.06f + 0.06f * Mathf.Sin(Time.time * 5f)));
            }
        }

        bool Matches(IXRInteractable i)
        {
            var mi = i?.transform.GetComponent<MuseumInstrument>();
            var hero = mi ? mi.GetComponent<HeroInstrument>() : null;
            return mi != null && mi.padId == padId && !(hero && hero.Leaving);
        }

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            bool ok = base.CanHover(interactable) && Matches(interactable);
            var other = interactable?.transform.GetComponent<MuseumInstrument>();
            if (!ok && other && other.padId != padId && Time.time - _lastBlink > 1.5f)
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
            Sfx.Play("chime", 0.6f);
            MuseumGame.Confetti(transform.position + Vector3.up * 0.5f, 26, Ui.Accent(padId), Ui.Gold);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (band) band.SetPad(padId, false, null);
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
