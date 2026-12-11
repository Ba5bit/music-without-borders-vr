using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Shows what can be pressed, only when it matters: near an exhibit, a stage pad, the stage console or a story screen a small
    /// strip with the right buttons floats in front of it (Quest button names in the headset, keys on desktop).
    /// </summary>
    public class Prompts : MonoBehaviour
    {
        public float range = 2.6f;

        struct Spot { public Vector3 pos; public List<(string key, string what)> items; public Color accent; public Object id; }

        RectTransform _rt; CanvasGroup _group; Image _bg, _line; readonly List<(Image chip, Text key, Text what)> _rows = new List<(Image, Text, Text)>();
        float _k; Object _shown; string _sig = ""; Vector3 _pos;

        void Start()
        {
            _rt = Ui.World("MWB_Prompt", null, 600, 56, 0.00125f, false, 110);
            _bg = Ui.Panel(_rt, new Rect(0, 0, 600, 56), Ui.Ink, 26);
            _line = Ui.Panel(_rt, new Rect(0, 58, 60, 4), Ui.Gold, 2);
            for (int i = 0; i < 4; i++)
            {
                var chip = Ui.Panel(_rt, new Rect(0, 10, 60, 36), Ui.Paper, 10);
                var key = Ui.Label(chip.rectTransform, "", 19, new Rect(0, 0, 60, 36), new Color(0.08f, 0.07f, 0.1f), TextAnchor.MiddleCenter, FontStyle.Bold);
                var r = key.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                var what = Ui.Label(_rt, "", 20, new Rect(0, 10, 60, 36), Ui.Paper); what.horizontalOverflow = HorizontalWrapMode.Overflow;
                _rows.Add((chip, key, what));
            }
            _group = _rt.GetComponent<CanvasGroup>(); _group.alpha = 0;
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (!cam || !_rt) return;
            bool has = Best(cam.transform, out var s);
            string sig = has ? s.id.GetInstanceID() + string.Join("|", s.items) : "";
            bool same = has && sig == _sig;
            if (has && !same && _k < 0.05f) { _sig = sig; _shown = s.id; Fill(s); _pos = s.pos; same = true; }
            _k = Mathf.MoveTowards(_k, same ? 1f : 0f, Time.deltaTime * (same ? 4f : 7f));
            _group.alpha = Ui.Smooth(_k);
            _rt.gameObject.SetActive(_k > 0f);
            if (_k <= 0f) return;
            if (same) _pos = Vector3.Lerp(_pos, s.pos, Ui.Damp(10f));
            var p = _pos + Vector3.down * (0.05f * (1 - Ui.OutCubic(_k)));
            _rt.SetPositionAndRotation(p, Quaternion.LookRotation(p - cam.transform.position, Vector3.up));
            _rt.localScale = Vector3.one * (0.00125f * Mathf.Lerp(0.85f, 1f, Ui.OutBack(_k)));
        }

        bool Best(Transform cam, out Spot best)
        {
            float bestScore = float.MaxValue;
            void Offer(Object id, Vector3 pos, Vector3 look, Color accent, List<(string, string)> items, float reach)
            {
                var to = look - cam.position; float flat = new Vector2(to.x, to.z).magnitude; if (flat > reach) return;
                float ang = Vector3.Angle(cam.forward, to); if (ang > 48f) return;
                float score = flat + ang * 0.05f; if (score >= bestScore) return;
                bestScore = score; _best = new Spot { id = id, pos = pos, accent = accent, items = items };
            }
            _best = default;
            foreach (var e in ExhibitInfo.All)
            {
                if (e.cardOpen) continue;
                var grab = e.GetComponent<XRGrabInteractable>(); var b = e.WorldBounds(); var accent = Ui.Accent(e.exhibitId);
                var to = cam.position - b.center; to.y = 0; var n = to.normalized; // towards the visitor
                float front = Mathf.Abs(n.x) * b.extents.x + Mathf.Abs(n.z) * b.extents.z + 0.12f;
                if (grab && grab.isSelected)
                {
                    if (grab.firstInteractorSelecting is PadSocket) continue;
                    var mi = e.GetComponent<MuseumInstrument>(); var held = new List<(string, string)> { ("TRIGGER", "play") };
                    held.Add(("GRIP", mi ? "let go over its glowing pad" : "let go to put it back"));
                    Offer(e, cam.position + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 0.8f + Vector3.down * 0.42f, b.center, accent, held, 2f);
                    continue;
                }
                var items = new List<(string, string)>();
                if (e.Strike) items.Add(("TRIGGER", "strike")); else if (e.audioTarget) items.Add(("TRIGGER", "play notes"));
                if (grab) items.Add(("GRIP", "pick up"));
                items.Add(("LOOK", "its story"));
                // between the visitor and the exhibit, just under it: never inside a plinth, never over the instrument
                var flat = -n; float reach = Mathf.Clamp(to.magnitude - front - 0.15f, 0.55f, 0.95f);
                float down = Mathf.Clamp((cam.position.y - (b.min.y - 0.12f)) / Mathf.Max(0.4f, to.magnitude - front), 0.38f, 0.85f);
                Offer(e, cam.position + flat * reach + Vector3.down * (reach * down), b.center, accent, items, range + b.extents.magnitude * 0.5f);
            }
            foreach (var s in PromptSpot.All)
            {
                var items = s.Items(); if (items == null || items.Count == 0) continue;
                Offer(s, s.transform.position + Vector3.down * s.drop + (s.drop > 0 ? -Vector3.ProjectOnPlane(s.transform.forward, Vector3.up).normalized * 0.16f : Vector3.zero), s.transform.position, s.accent, items, s.range);
            }
            best = _best;
            return best.id;
        }
        Spot _best;

        void Fill(Spot s)
        {
            float x = 14;
            for (int i = 0; i < _rows.Count; i++)
            {
                var (chip, key, what) = _rows[i]; bool on = i < s.items.Count;
                chip.gameObject.SetActive(on); what.gameObject.SetActive(on); if (!on) continue;
                key.text = MuseumGame.Key(s.items[i].key); what.text = s.items[i].what;
                bool noKey = string.IsNullOrEmpty(s.items[i].key); chip.gameObject.SetActive(!noKey);
                if (!noKey) { float kw = Mathf.Max(38, key.preferredWidth + 22); Set(chip.rectTransform, x, 10, kw, 36); x += kw + 10; }
                float ww = what.preferredWidth; Set(what.rectTransform, x, 10, ww + 2, 36); x += ww + 24;
            }
            float w = x - 6; _rt.sizeDelta = new Vector2(w, 56);
            Set(_bg.rectTransform, 0, 0, w, 56); Set(_line.rectTransform, w / 2 - 30, 60, 60, 4); _line.color = s.accent;
        }

        static void Set(RectTransform r, float x, float y, float w, float h) { r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x + w / 2, -y - h / 2); }
    }
}
