using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if MWB_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

namespace MusicWithoutBorders
{
    /// <summary>
    /// Play an instrument by pointing at it and pulling the trigger (left click on desktop). Where you point along the
    /// instrument chooses the note, from the instrument's own scale (ExhibitAudio.NoteNames; D E F# A B D' if it has none);
    /// the floating note circles can be pointed at too. Keep the trigger held and sweep to strum. Bells and drums are struck.
    /// </summary>
    public class InstrumentPlayer : MonoBehaviour
    {
        public static readonly string[] Notes = { "D", "E", "F#", "A", "B", "D'" };
        /// <summary>Instrument a hand is pointing at right now (either hand), for the prompts.</summary>
        public static ExhibitInfo Pointed { get; private set; }

        class Hand { public NearFarInteractor nf; public ExhibitInfo at; public int degree = -1; public Vector3 point; public bool wasDown, left; }

        readonly List<Hand> _hands = new List<Hand>();
        static readonly RaycastHit[] Hits = new RaycastHit[24];
        class ByDistance : IComparer<RaycastHit> { public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance); }
        static readonly ByDistance Cmp = new ByDistance();

        // the row of note dots shown along the instrument being pointed at
        class Pip { public RectTransform rt; public Image disc; public Text text; public float hit; }
        Pip[] _pips; float _pipK, _pipUntil; ExhibitInfo _pipFor; int _pipCount; const int MaxPips = 6;

        /// <summary>The notes of an instrument, low to high.</summary>
        static string[] NamesOf(ExhibitInfo e) => e && e.audioTarget ? e.audioTarget.NoteNames : Notes;

        void Start()
        {
            foreach (var nf in GetComponentsInChildren<NearFarInteractor>(true)) _hands.Add(new Hand { nf = nf, left = MuseumGame.IsLeft(nf.transform) });
            _pips = new Pip[MaxPips];
            for (int i = 0; i < _pips.Length; i++)
            {
                var rt = Ui.World("NotePip_" + i, null, 64, 64, 0.001f, false, 120);
                Ui.Picture(rt, new Rect(-14, -14, 92, 92), Ui.Glow, new Color(0, 0, 0, 0.55f));
                var disc = Ui.Picture(rt, new Rect(0, 0, 64, 64), Ui.Circle, Ui.Ink);
                var t = Ui.Label(rt, Notes[i], 30, new Rect(0, 0, 64, 64), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                _pips[i] = new Pip { rt = rt, disc = disc, text = t }; rt.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            Pointed = null;
            foreach (var h in _hands) Step(h);
            foreach (var h in _hands) if (h.at) { Pointed = h.at; break; }
            UpdatePips();
        }

        void Step(Hand h)
        {
            var nf = h.nf;
            if (!nf || !nf.isActiveAndEnabled) { h.at = null; h.wasDown = false; return; }
            bool down = nf.uiPressInput.ReadIsPerformed() || nf.activateInput.ReadIsPerformed();
            bool press = down && !h.wasDown; h.wasDown = down;
            bool overUi = nf.TryGetCurrentUIRaycastResult(out _);

            if (nf.hasSelection) // holding it: the trigger plays the next note of the scale
            {
                h.at = null;
                var held = nf.firstInteractableSelected?.transform.GetComponentInParent<ExhibitInfo>();
                if (held && held.audioTarget && press) { h.degree = (h.degree + 1) % NamesOf(held).Length; Play(held, h.degree, held.WorldBounds().center, h.left); }
                return;
            }
            var was = h.at; h.at = null;
            if (overUi) return;
            var o = nf.curveOrigin ? nf.curveOrigin : nf.transform;
            int pip = PipAt(new Ray(o.position, o.forward));
#if MWB_INPUTSYSTEM
            // on desktop the hand aims at what is behind the circle, so go by the mouse
            if (pip < 0 && MuseumGame.Desktop && !h.left && Mouse.current != null && Camera.main) pip = PipAt(Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()));
#endif
            if (pip >= 0)
            {
                h.at = _pipFor; h.point = _pips[pip].rt.position;
                if (press || (down && was == h.at && pip != h.degree && h.degree >= 0)) Play(h.at, pip, h.point, h.left);
                h.degree = pip; return;
            }
            int n = Physics.RaycastNonAlloc(o.position, o.forward, Hits, 7f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(Hits, 0, n, Cmp);
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                var e = c.GetComponentInParent<ExhibitInfo>();
                if (e && e.isActiveAndEnabled && e.audioTarget) { h.at = e; h.point = Hits[i].point; break; }
                if (!c.isTrigger) break;
            }
            if (!h.at) { h.degree = -1; return; }
            var strike = h.at.Strike;
            if (strike) { if (press) strike.Ring(h.left, h.point); return; }
            int deg = DegreeAt(h.at, h.point);
            bool changed = was == h.at && deg != h.degree;
            if (press || (down && changed && h.degree >= 0)) Play(h.at, deg, h.point, h.left);
            h.degree = deg;
        }

        /// <summary>The note circle this ray goes through, or -1.</summary>
        int PipAt(Ray ray)
        {
            if (!_pipFor || _pipK < 0.5f) return -1;
            int best = -1; float bestK = 1.25f;
            for (int i = 0; i < _pips.Length; i++)
            {
                var rt = _pips[i].rt; if (!rt.gameObject.activeSelf) continue;
                var to = rt.position - ray.origin; float along = Vector3.Dot(to, ray.direction); if (along <= 0f || along > 7f) continue;
                float k = (to - ray.direction * along).magnitude / (32f * rt.localScale.x);
                if (k < bestK) { bestK = k; best = i; }
            }
            return best;
        }

        static void Play(ExhibitInfo e, int deg, Vector3 at, bool left)
        {
            e.audioTarget.PlayScaleDegree(deg);
            ExhibitAudio.Haptic(left, 0.45f, 0.06f);
            var names = NamesOf(e);
            MuseumGame.Pop(at + (Camera.main.transform.position - at).normalized * 0.08f, names[Mathf.Clamp(deg, 0, names.Length - 1)], Ui.Accent(e.exhibitId), 0.55f);
            e.Nudge();
            if (Instance && Instance._pips != null && deg < Instance._pips.Length) Instance._pips[deg].hit = 1f;
        }

        static InstrumentPlayer Instance;
        void Awake() => Instance = this;

        // ------------------------------------------------------------------ where the notes sit on the instrument
        /// <summary>The line the six notes lie on: low at the bottom of an upright instrument, or on the visitor's left of a lying one.</summary>
        public static bool NoteLine(ExhibitInfo e, out Vector3 a, out Vector3 b)
        {
            a = b = e.transform.position;
            var box = e.GetComponent<BoxCollider>();
            if (!box) return false;
            var t = box.transform; var s = Vector3.Scale(box.size, Abs(t.lossyScale));
            int ax = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            var half = Vector3.zero; half[ax] = box.size[ax] * 0.46f;
            a = t.TransformPoint(box.center - half); b = t.TransformPoint(box.center + half);
            var d = (b - a).normalized; var cam = Camera.main;
            bool flip = Mathf.Abs(d.y) > 0.6f ? d.y < 0 : cam && Vector3.Dot(d, cam.transform.right) < 0;
            if (flip) { var q = a; a = b; b = q; }
            return true;
        }
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        static int DegreeAt(ExhibitInfo e, Vector3 p)
        {
            if (!NoteLine(e, out var a, out var b)) return 0;
            float t = Vector3.Dot(p - a, b - a) / Mathf.Max(1e-5f, (b - a).sqrMagnitude);
            int n = NamesOf(e).Length;
            return Mathf.Clamp(Mathf.FloorToInt(t * n), 0, n - 1);
        }

        void UpdatePips()
        {
            var want = Pointed && !Pointed.Strike ? Pointed : null;
            if (want && want != _pipFor && _pipK < 0.05f)
            {
                _pipFor = want;
                var names = NamesOf(want); _pipCount = Mathf.Min(names.Length, _pips.Length);
                for (int i = 0; i < _pips.Length; i++)
                {
                    if (i < _pipCount) { _pips[i].text.text = names[i]; _pips[i].text.fontSize = names[i].Length > 2 ? 18 : 30; }
                    else _pips[i].rt.gameObject.SetActive(false);
                }
            }
            if (want) _pipUntil = Time.time + 0.7f; // stay a moment, so the visitor can move from the instrument onto a circle
            bool show = want ? want == _pipFor : Time.time < _pipUntil;
            _pipK = Mathf.MoveTowards(_pipK, show ? 1f : 0f, Time.deltaTime * (show ? 4f : 6f));
            bool active = _pipK > 0.01f && _pipFor;
            Vector3 a = default, b = default;
            if (active) active = NoteLine(_pipFor, out a, out b);
            if (!active) { if (_pips[0].rt.gameObject.activeSelf) foreach (var p in _pips) p.rt.gameObject.SetActive(false); if (_pipK <= 0.01f) _pipFor = null; return; }
            var cam = Camera.main.transform; var bounds = _pipFor.WorldBounds(); var accent = Ui.Accent(_pipFor.exhibitId);
            for (int i = 0; i < _pipCount; i++)
            {
                var p = _pips[i]; if (!p.rt.gameObject.activeSelf) p.rt.gameObject.SetActive(true);
                var pos = Vector3.Lerp(a, b, (i + 0.5f) / _pipCount);
                var to = cam.position - pos; var flat = to; flat.y = 0; flat.Normalize();
                // just outside the instrument, on the visitor's side; above it when it lies flat
                float ext = Mathf.Abs(flat.x) * bounds.extents.x + Mathf.Abs(flat.z) * bounds.extents.z;
                bool lying = Mathf.Abs((b - a).normalized.y) < 0.6f;
                pos += lying ? Vector3.up * (bounds.max.y - pos.y + 0.07f) + flat * 0.05f : flat * Mathf.Min(0.18f, ext * 0.5f + 0.05f);
                bool hot = false; foreach (var h in _hands) hot |= h.at == _pipFor && h.degree == i;
                p.hit = Mathf.MoveTowards(p.hit, 0, Time.deltaTime * 3f);
                float stagger = Ui.OutBack(Mathf.Clamp01(_pipK * 2f - i * 0.16f));
                float spacing = (b - a).magnitude / _pipCount; // never wider than the gap between notes
                float size = Mathf.Min(spacing * 0.8f, 0.0011f * 64f) / 64f * (hot ? 1.3f : 1f) * (1f + 0.5f * p.hit) * stagger;
                p.rt.localScale = Vector3.one * Mathf.Max(0.00001f, size);
                p.rt.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - cam.position, Vector3.up));
                p.disc.color = Color.Lerp(p.disc.color, hot || p.hit > 0.1f ? accent : new Color(0.08f, 0.075f, 0.1f, 0.88f), Ui.Damp(18f));
                p.text.color = hot ? Color.black : Color.white;
            }
        }
    }
}
