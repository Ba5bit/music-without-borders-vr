using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MusicWithoutBorders
{
    /// <summary>
    /// An exhibit the visitor can learn about by looking at it (see GazeInfo on the camera).
    /// Shows a small floating name tag above the exhibit that brightens while it is being looked at.
    /// Text comes from Resources/exhibits.json by exhibitId.
    /// </summary>
    public class ExhibitInfo : MonoBehaviour
    {
        public string exhibitId;
        public ExhibitAudio audioTarget;
        public bool isHero;
        [Tooltip("Name tag shows when the visitor is closer than this (metres)")]
        public float tagDistance = 4.5f;

        public static readonly List<ExhibitInfo> All = new List<ExhibitInfo>();

        /// <summary>0 = not looked at, 0..1 = gaze dwell progress, 1 = info card open. Set by GazeInfo.</summary>
        [System.NonSerialized] public float focus;
        /// <summary>True while GazeInfo shows this exhibit's card (the tag hides then).</summary>
        [System.NonSerialized] public bool cardOpen;

        ExhibitText _text;
        public ExhibitText Text => _text ?? (_text = InfoPanel.Lookup(exhibitId) ?? new ExhibitText { id = exhibitId, title = exhibitId, body = "" });

        Transform _tag;
        CanvasGroup _tagGroup;
        Text _title, _hint;
        Vector3 _anchorOffset;
        float _halfWidth;
        XRBaseInteractable _interactable;
        StrikeInteractable _strike; bool _looked;
        Transform _model; Vector3 _modelScale; float _nudge;

        /// <summary>Set if this exhibit is struck (bell, bronze drum) rather than played note by note.</summary>
        public StrikeInteractable Strike { get { if (!_looked) { _looked = true; _strike = GetComponentInChildren<StrikeInteractable>(true); } return _strike; } }

        /// <summary>A little bounce when a note is played.</summary>
        public void Nudge() { _nudge = 1f; }
        static Font _font;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); if (_tag) _tag.gameObject.SetActive(false); }
        void OnDestroy() { if (_tag) Destroy(_tag.gameObject); }

        void Start()
        {
            _interactable = GetComponent<XRBaseInteractable>();
            foreach (var t in GetComponentsInChildren<Transform>()) if (t != transform && t.name.EndsWith("_Model")) { _model = t; _modelScale = t.localScale; break; }
            var b = WorldBounds();
            // tag floats just above the exhibit, but never higher than eye level (bell, tall frames)
            float y = Mathf.Min(b.max.y + 0.16f, 1.95f);
            _anchorOffset = new Vector3(b.center.x, y, b.center.z) - transform.position;
            _halfWidth = y < b.max.y ? Mathf.Max(b.extents.x, b.extents.z) + 0.08f : 0f;
            BuildTag();
        }

        public Bounds WorldBounds()
        {
            Bounds b = new Bounds(transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        void BuildTag()
        {
            _font = _font ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            const float ppm = 500f;
            var size = new Vector2(0.7f, 0.15f);
            var go = new GameObject("NameTag_" + exhibitId, typeof(RectTransform));
            _tag = go.transform; // a root object: it follows the exhibit without inheriting grab rotations
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            _tagGroup = go.AddComponent<CanvasGroup>();
            _tagGroup.alpha = 0f;
            _tagGroup.interactable = false;
            _tagGroup.blocksRaycasts = false;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size * ppm;
            rt.localScale = Vector3.one / ppm;

            _title = Label(rt, Text.title, 52, FontStyle.Bold, new Vector2(0, 0.42f), new Vector2(1, 1), Color.white);
            _hint = Label(rt, "", 26, FontStyle.Italic, new Vector2(0, 0), new Vector2(1, 0.42f), new Color(1f, 0.85f, 0.6f));
        }

        static Text Label(RectTransform parent, string s, int size, FontStyle style, Vector2 min, Vector2 max, Color c)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
            var t = go.AddComponent<Text>();
            t.font = _font; t.text = s ?? ""; t.fontSize = size; t.fontStyle = style; t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.8f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        void LateUpdate()
        {
            if (_model && _nudge > 0f)
            {
                _nudge = Mathf.MoveTowards(_nudge, 0f, Time.deltaTime * 3f);
                _model.localScale = _modelScale * (1f + 0.025f * _nudge * Mathf.Sin(_nudge * 18f));
            }
            if (!_tag) return;
            var cam = Camera.main;
            if (!cam) return;
            var camPos = cam.transform.position;
            var anchor = transform.position + _anchorOffset;
            var toCam = camPos - anchor; toCam.y = 0;
            float dist = toCam.magnitude;
            if (dist > 1e-3f) toCam /= dist;
            // tall exhibits: the tag sits in front of them, on the visitor's side
            var pos = anchor + toCam * _halfWidth;
            _tag.position = pos;
            var look = pos - camPos; look.y = 0;
            if (look.sqrMagnitude > 1e-4f) _tag.rotation = Quaternion.LookRotation(look, Vector3.up);

            bool held = _interactable && _interactable.isSelected;
            float want = (held || cardOpen || dist > tagDistance) ? 0f : Mathf.Lerp(0.55f, 1f, focus);
            _tagGroup.alpha = Mathf.MoveTowards(_tagGroup.alpha, want, Time.deltaTime * 3f);
            float s = 1f + 0.12f * focus;
            _tag.localScale = Vector3.one / 500f * s;
            if (_hint) _hint.text = focus > 0.01f && focus < 1f ? "keep looking…" : "";
            if (_title) _title.color = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.45f), focus);
        }
    }
}
