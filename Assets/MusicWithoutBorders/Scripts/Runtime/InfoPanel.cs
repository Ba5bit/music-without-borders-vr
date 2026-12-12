using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MusicWithoutBorders
{
    [Serializable]
    public class ExhibitText
    {
        public string id;          // e.g. "KR_Eunggo"
        public string title;       // "EUNGGO"
        public string native;      // "응고 · eunggo"
        public string origin;      // one line: origin and date
        public string body;        // <= 60 words: how and when it is played
        public string credit;      // model / recording credits (CC-BY etc.)
    }

    [Serializable]
    public class ExhibitTextList { public List<ExhibitText> exhibits = new List<ExhibitText>(); }

    /// <summary>
    /// The shared info panel (same in every room). Text comes from Resources/exhibits.json by id, so the
    /// content owner can edit the JSON without touching the scene. Buttons: Sound, Performance,
    /// five note buttons (D E F# A B, "play a simple tune") and, on hero instruments, a stage hint.
    /// The canvas is built at runtime in front of the panel board mesh.
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        public string exhibitId;
        public ExhibitAudio audioTarget;
        public bool isHero;
        [Tooltip("Panel face size in metres")]
        public Vector2 size = new Vector2(0.56f, 0.36f);
        [Tooltip("Hide the text until the visitor is this close (0 = always visible)")]
        public float showDistance = 0f;

        static ExhibitTextList _db;
        static Font _font;
        CanvasGroup _group;
        Transform _cam;

        public static ExhibitText Lookup(string id)
        {
            if (_db == null)
            {
                var ta = Resources.Load<TextAsset>("exhibits");
                _db = ta ? JsonUtility.FromJson<ExhibitTextList>(ta.text) : new ExhibitTextList();
            }
            return _db.exhibits.Find(e => e.id == id);
        }

        void Start()
        {
            _font = _font ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var data = Lookup(exhibitId) ?? new ExhibitText { title = exhibitId, body = "(add text to Resources/exhibits.json)" };
            Build(data);
            if (Camera.main) _cam = Camera.main.transform;
        }

        void Update()
        {
            if (showDistance <= 0f || _group == null) return;
            if (_cam == null) { if (Camera.main) _cam = Camera.main.transform; return; }
            float d = Vector3.Distance(_cam.position, transform.position);
            _group.alpha = Mathf.MoveTowards(_group.alpha, d < showDistance ? 1f : 0.15f, Time.deltaTime * 3f);
        }

        void Build(ExhibitText e)
        {
            const float ppm = 1000f; // canvas pixels per metre
            var canvasGo = new GameObject("PanelCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
            _group = canvasGo.AddComponent<CanvasGroup>();
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = size * ppm;
            rt.localScale = Vector3.one / ppm;

            float W = size.x * ppm, H = size.y * ppm;
            Label(rt, e.title, 34, FontStyle.Bold, new Rect(20, 12, W - 40, 44), TextAnchor.UpperLeft, Color.white);
            Label(rt, e.native, 22, FontStyle.Italic, new Rect(20, 56, W - 40, 30), TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.55f));
            Label(rt, e.origin, 17, FontStyle.Normal, new Rect(20, 86, W - 40, 26), TextAnchor.UpperLeft, new Color(0.8f, 0.8f, 0.8f));
            Label(rt, e.body, 16, FontStyle.Normal, new Rect(20, 112, W - 40, H - 112 - 104), TextAnchor.UpperLeft, Color.white);
            if (!string.IsNullOrEmpty(e.credit))
                Label(rt, e.credit, 10, FontStyle.Italic, new Rect(20, H - 106, W - 40, 14), TextAnchor.UpperLeft, new Color(0.6f, 0.6f, 0.6f));

            float bw = (W - 40 - 20) / 3f;
            Button(rt, "▶ Sound", new Rect(20, H - 88, bw, 38), () => audioTarget?.PlaySample());
            Button(rt, "▶ Performance", new Rect(30 + bw, H - 88, bw, 38), () => audioTarget?.TogglePerformance());
            if (isHero) Button(rt, "Send to stage ▶", new Rect(40 + 2 * bw, H - 88, bw, 38), () => HeroInstrument.SendToStage(exhibitId));
            string[] notes = audioTarget ? audioTarget.NoteNames : InstrumentPlayer.Notes;
            float nw = (W - 40 - (notes.Length - 1) * 6) / notes.Length;
            for (int i = 0; i < notes.Length; i++)
            {
                int deg = i;
                Button(rt, notes[i], new Rect(20 + i * (nw + 6), H - 44, nw, 34), () => audioTarget?.PlayScaleDegree(deg), notes[i].Length > 2 ? 15 : 18);
            }
        }

        static void Place(RectTransform parent, RectTransform r, Rect px)
        {
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(px.x, -px.y);
            r.sizeDelta = new Vector2(px.width, px.height);
        }

        static Text Label(RectTransform parent, string s, int fontSize, FontStyle style, Rect px, TextAnchor anchor, Color c)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            Place(parent, (RectTransform)go.transform, px);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = s ?? "";
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        static void Button(RectTransform parent, string s, Rect px, Action onClick, int fontSize = 16)
        {
            var go = new GameObject("Button_" + s, typeof(RectTransform));
            Place(parent, (RectTransform)go.transform, px);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.18f, 0.18f, 0.2f, 0.95f);
            var b = go.AddComponent<UnityEngine.UI.Button>();
            var cb = b.colors;
            cb.highlightedColor = new Color(1f, 0.75f, 0.4f);
            cb.pressedColor = new Color(1f, 0.55f, 0.2f);
            b.colors = cb;
            b.onClick.AddListener(() => onClick());
            var t = Label((RectTransform)go.transform, s, fontSize, FontStyle.Bold, new Rect(0, 0, px.width, px.height), TextAnchor.MiddleCenter, Color.white);
            t.raycastTarget = false;
        }
    }
}
