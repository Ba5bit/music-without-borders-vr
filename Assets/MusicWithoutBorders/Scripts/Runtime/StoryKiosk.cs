using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MusicWithoutBorders
{
    /// <summary>
    /// A story screen: a slideshow about the music of one country. Point and pull the trigger on the arrows, or let it run.
    /// Texts come from Resources/Stories/stories.json, photos from Resources/Stories/&lt;image&gt;
    /// (swap one by replacing the file, and change its credit in stories.json and Docs/PHOTO_CREDITS.md).
    /// </summary>
    public class StoryKiosk : MonoBehaviour
    {
        [Serializable] public class Slide { public string title, body, image, photo, source; }
        [Serializable] public class Story { public string country, title, subtitle; public Slide[] slides; }
        [Serializable] class Db { public Story[] stories; }

        static float _watched = -10f;
        /// <summary>The visitor is in front of a story that is open (other floating panels keep out of the way).</summary>
        public static bool Watching => Mathf.Abs(Time.time - _watched) < 0.3f;

        public string country = "KZ";
        public Vector2 size = new Vector2(1.7f, 1.04f);
        [Tooltip("Seconds per slide when it runs by itself")] public float secondsPerSlide = 11f;

        Story _story; Color _accent;
        RectTransform _rt, _textBox; Image _picA, _picB, _shade; CanvasGroup _textGroup, _cover, _controls; Text _title, _body, _count, _credit; UiButton _auto; Image _bar;
        readonly List<Image> _dots = new List<Image>();
        int _at = -1; float _since, _fade = 1f; bool _running; float _W, _H;

        void Start()
        {
            var ta = Resources.Load<TextAsset>("Stories/stories");
            _story = ta ? JsonUtility.FromJson<Db>(ta.text).stories.FirstOrDefault(s => s.country == country) : null;
            if (_story == null) { enabled = false; return; }
            _accent = Ui.Accent(country);
            Build();
        }

        static Sprite Pic(string name)
        {
            var t = Resources.Load<Texture2D>("Stories/" + name);
            return t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f)) : null;
        }

        void Build()
        {
            _W = size.x * 700f; _H = size.y * 700f; float W = _W, H = _H;
            _rt = Ui.World("Screen", transform, W, H, 1f / 700f, true, 10);
            _rt.localPosition = Vector3.zero; _rt.localRotation = Quaternion.identity;
            var bg = Ui.Panel(_rt, new Rect(0, 0, W, H), new Color(0.03f, 0.03f, 0.045f, 1f), 0, true);
            bg.gameObject.AddComponent<RectMask2D>();
            float ph = W * 0.625f, py = (H - ph) / 2f; // 16:10 pictures
            _picA = Ui.Picture(bg.rectTransform, new Rect(0, py, W, ph), null, Color.white, "PicA"); _picB = Ui.Picture(bg.rectTransform, new Rect(0, py, W, ph), null, Color.white, "PicB");
            Ui.Picture(_rt, new Rect(0, H * 0.36f, W, H * 0.64f), Ui.Fade, new Color(0.02f, 0.015f, 0.03f, 0.97f));

            _shade = Ui.Picture(_rt, new Rect(0, H * 0.5f, W, H * 0.5f), Ui.Fade, new Color(0.02f, 0.015f, 0.03f, 0f)); // a second shade while there is text, so it reads on bright photos
            _textBox = Ui.Place(_rt, "Text", new Rect(0, 0, W, H)); _textGroup = _textBox.gameObject.AddComponent<CanvasGroup>(); _textGroup.blocksRaycasts = false;
            Ui.Panel(_textBox, new Rect(52, H - 262, 6, 46), _accent, 3);
            _title = Ui.Label(_textBox, "", 46, new Rect(74, H - 270, W - 140, 62), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            _body = Ui.Label(_textBox, "", 28, new Rect(52, H - 204, W - 104, 112), new Color(0.93f, 0.91f, 0.9f), TextAnchor.UpperLeft, FontStyle.Normal, true);

            // controls
            var ctl = Ui.Place(_rt, "Controls", new Rect(0, 0, W, H)); _controls = ctl.gameObject.AddComponent<CanvasGroup>();
            Ui.Button(ctl, new Rect(W - 180, H - 82, 62, 62), null, "prev", Ui.Ink2, () => Go(_at - 1), 18, 31);
            Ui.Button(ctl, new Rect(W - 104, H - 82, 62, 62), null, "next", _accent, () => { if (_at >= _story.slides.Length - 1) Close(); else Go(_at + 1); }, 18, 31);
            _auto = Ui.Button(ctl, new Rect(52, H - 82, 62, 62), null, "pause", Ui.Ink2, () => { _running = !_running; }, 18, 31);
            _count = Ui.Label(ctl, "", 20, new Rect(W - 330, H - 82, 136, 62), Ui.Grey, TextAnchor.MiddleRight);
            for (int i = 0; i < _story.slides.Length; i++) _dots.Add(Ui.Picture(ctl, new Rect(140 + i * 30, H - 59, 16, 16), Ui.Circle, Ui.Grey));
            Ui.Panel(ctl, new Rect(0, 0, W, 36), new Color(0.02f, 0.015f, 0.03f, 0.85f), 0);
            _credit = Ui.Label(ctl, "", 19, new Rect(20, 0, W - 40, 36), new Color(0.86f, 0.84f, 0.82f), TextAnchor.MiddleLeft, FontStyle.Normal, true);
            Ui.Panel(_rt, new Rect(0, H - 6, W, 6), new Color(1, 1, 1, 0.12f), 0); _bar = Ui.Panel(_rt, new Rect(0, H - 6, W, 6), _accent, 0); _bar.rectTransform.pivot = new Vector2(0, 0.5f); _bar.rectTransform.anchoredPosition = new Vector2(0, -H + 3);

            // cover
            var cov = Ui.Place(_rt, "Cover", new Rect(0, 0, W, H)); _cover = cov.gameObject.AddComponent<CanvasGroup>();
            Ui.Panel(cov, new Rect(0, 0, W, H), new Color(0.02f, 0.015f, 0.03f, 0.55f), 0);
            Ui.Label(cov, Ui.Country(country).ToUpper(), 26, new Rect(60, H * 0.22f, W - 120, 36), _accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(cov, _story.title, 74, new Rect(60, H * 0.28f, W - 120, 96), Ui.Paper, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            Ui.Label(cov, _story.subtitle, 30, new Rect(100, H * 0.28f + 98, W - 200, 48), new Color(0.9f, 0.88f, 0.86f), TextAnchor.MiddleCenter, FontStyle.Italic, true);
            Ui.Button(cov, new Rect(W / 2 - 170, H * 0.64f, 340, 88), "Watch the story", "play", _accent, Open, 30, 40);

            SetPic(_picB, 0); _picA.color = Color.clear; _cover.alpha = 1; _controls.alpha = 0; _controls.blocksRaycasts = false; _textGroup.alpha = 0;
        }

        void SetPic(Image im, int i)
        {
            im.sprite = Pic(_story.slides[i].image); im.color = im.sprite ? Color.white : new Color(_accent.r * 0.3f, _accent.g * 0.3f, _accent.b * 0.3f, 1f);
        }

        static string Credit(Slide s)
        {
            string p = string.IsNullOrEmpty(s.photo) ? "" : "Photo: " + s.photo, t = string.IsNullOrEmpty(s.source) ? "" : "Story: " + s.source;
            return p + (p != "" && t != "" ? "     " : "") + t;
        }

        void Open() { Sfx.Play("open", 0.5f); _running = true; _cover.blocksRaycasts = false; _controls.blocksRaycasts = true; _at = -1; Go(0); }

        void Close() { _running = false; _at = -1; _since = 0; _cover.blocksRaycasts = true; _controls.blocksRaycasts = false; Swap(0); }

        void Go(int i)
        {
            i = Mathf.Clamp(i, 0, _story.slides.Length - 1); if (i == _at) return;
            _at = i; _since = 0f;
            var s = _story.slides[i]; _title.text = s.title; _body.text = s.body; _credit.text = Credit(s); _textGroup.alpha = 0;
            _count.text = (i + 1) + " / " + _story.slides.Length;
            Swap(i);
            if (i == _story.slides.Length - 1) MuseumGame.RaiseStory(country);
        }

        void Swap(int i)
        {
            var q = _picA; _picA = _picB; _picB = q; // B comes in over A
            _picB.transform.SetAsLastSibling(); SetPic(_picB, i); _fade = 0f;
        }

        void Update()
        {
            if (_story == null) return;
            bool open = _at >= 0;
            _cover.alpha = Mathf.MoveTowards(_cover.alpha, open ? 0 : 1, Time.deltaTime * 2.5f);
            _controls.alpha = Mathf.MoveTowards(_controls.alpha, open ? 1 : 0, Time.deltaTime * 2.5f);
            _textGroup.alpha = Mathf.MoveTowards(_textGroup.alpha, open && _fade > 0.3f ? 1 : 0, Time.deltaTime * 2.2f);
            _textBox.anchoredPosition = new Vector2(_W / 2, -_H / 2 - 22f * (1f - Ui.OutCubic(_textGroup.alpha)));

            _shade.color = new Color(0.02f, 0.015f, 0.03f, 0.92f * _controls.alpha);

            // cross-fade, with a slow push in on the picture
            _fade = Mathf.MoveTowards(_fade, 1f, Time.deltaTime / 0.9f); float f = Ui.Smooth(_fade);
            var c = _picB.color; c.a = f; _picB.color = c;
            float drift = open ? Mathf.Clamp01(_since / secondsPerSlide) : 0.5f + 0.5f * Mathf.Sin(Time.time * 0.15f);
            _picB.rectTransform.localScale = Vector3.one * (1f + 0.07f * drift);
            _picB.rectTransform.anchoredPosition = new Vector2(_W / 2 + ((_at & 1) == 0 ? 14f : -14f) * drift, -_H / 2);

            for (int i = 0; i < _dots.Count; i++) { bool on = i == _at; _dots[i].color = Color.Lerp(_dots[i].color, on ? _accent : new Color(1, 1, 1, 0.3f), Ui.Damp(10)); _dots[i].rectTransform.localScale = Vector3.one * (on ? 1.25f : 0.8f); }
            _auto.icon.sprite = Ui.Icon(_running ? "pause" : "play");
            if (open)
            {
                var cam = Camera.main; bool near = cam && Vector3.Distance(cam.transform.position, transform.position) < 5f;
                if (near) _watched = Time.time;
                if (_running && near) _since += Time.deltaTime;
                if (_since >= secondsPerSlide) { if (_at < _story.slides.Length - 1) Go(_at + 1); else _running = false; }
            }
            float per = open ? Mathf.Clamp01(_since / secondsPerSlide) : 0f;
            _bar.rectTransform.sizeDelta = new Vector2(_W * (open ? (_at + per) / _story.slides.Length : 0f), 6);
        }
    }
}
