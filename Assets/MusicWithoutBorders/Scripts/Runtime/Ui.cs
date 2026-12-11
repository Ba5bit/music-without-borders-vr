using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MusicWithoutBorders
{
    /// <summary>Building blocks for all of the museum's panels: rounded shapes, icons, labels, buttons, easing. Sprites are drawn in code, so nothing needs importing.</summary>
    public static class Ui
    {
        public static readonly Color Ink = new Color(0.055f, 0.05f, 0.075f, 0.985f), Ink2 = new Color(0.15f, 0.14f, 0.19f, 1f), Gold = new Color(1f, 0.79f, 0.42f), Paper = new Color(0.97f, 0.95f, 0.92f), Grey = new Color(0.74f, 0.72f, 0.76f);

        public static Color Accent(string id) =>
            id.StartsWith("KZ") ? new Color(0.13f, 0.86f, 0.70f) : id.StartsWith("KR") ? new Color(1f, 0.36f, 0.29f) : id.StartsWith("VN") ? new Color(0.71f, 0.45f, 1f) : Gold;
        public static string Country(string id) => id.StartsWith("KZ") ? "Kazakhstan" : id.StartsWith("KR") ? "Korea" : "Vietnam";

        static Font _font;
        public static Font Font => _font ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        // ------------------------------------------------------------------ easing
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float OutCubic(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
        public static float OutBack(float t) { t = Mathf.Clamp01(t) - 1f; return 1f + t * t * (2.4f * t + 1.4f); }
        /// <summary>Frame-rate independent follow: fraction to move this frame.</summary>
        public static float Damp(float speed) => 1f - Mathf.Exp(-speed * Time.deltaTime);

        // ------------------------------------------------------------------ sprites
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        static Sprite Draw(string key, int n, Func<float, float, float> alpha, Vector4 border = default)
        {
            if (Sprites.TryGetValue(key, out var s) && s) return s;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = key };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)) * 255));
            tex.SetPixels32(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            return Sprites[key] = s;
        }

        /// <summary>Rounded rectangle, 9-sliced.</summary>
        public static Sprite Round => Draw("round", 64, (x, y) =>
        {
            const float r = 0.75f; float dx = Mathf.Max(0, Mathf.Abs(x) - (1 - r)), dy = Mathf.Max(0, Mathf.Abs(y) - (1 - r));
            return (r - Mathf.Sqrt(dx * dx + dy * dy)) * 32f + 0.5f;
        }, new Vector4(26, 26, 26, 26));
        public static Sprite Circle => Draw("circle", 128, (x, y) => (0.98f - Mathf.Sqrt(x * x + y * y)) * 64f);
        public static Sprite Ring => Draw("ring", 128, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Mathf.Min((r - 0.76f) * 64f, (0.98f - r) * 64f); });
        public static Sprite Glow => Draw("glow", 128, (x, y) => { float r = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return r * r; });
        /// <summary>Opaque at the bottom, clear at the top.</summary>
        public static Sprite Fade => Draw("fade", 64, (x, y) => Mathf.Pow(Mathf.Clamp01((1f - y) * 0.5f), 0.8f));

        static float Box(float x, float y, float cx, float cy, float hx, float hy) => (Mathf.Min(hx - Mathf.Abs(x - cx), hy - Mathf.Abs(y - cy))) * 64f + 0.5f;
        public static Sprite Icon(string name)
        {
            switch (name)
            {
                case "play": return Draw("i_play", 128, (x, y) => Mathf.Min((x + 0.5f), (0.75f - x) * 0.55f - Mathf.Abs(y) * 0.85f + 0.02f) * 64f);
                case "pause": return Draw("i_pause", 128, (x, y) => Mathf.Max(Box(x, y, -0.3f, 0, 0.17f, 0.6f), Box(x, y, 0.3f, 0, 0.17f, 0.6f)));
                case "stop": return Draw("i_stop", 128, (x, y) => Box(x, y, 0, 0, 0.52f, 0.52f));
                case "next": return Draw("i_next", 128, (x, y) => (0.13f - Mathf.Abs(x - 0.35f + Mathf.Abs(y))) * 45f * (Mathf.Abs(y) < 0.62f ? 1 : 0));
                case "prev": return Draw("i_prev", 128, (x, y) => (0.13f - Mathf.Abs(x + 0.35f - Mathf.Abs(y))) * 45f * (Mathf.Abs(y) < 0.62f ? 1 : 0));
                case "replay":
                    return Draw("i_replay", 128, (x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
                        float arc = a > 35f && a < 85f ? 0 : Mathf.Min(r - 0.46f, 0.66f - r) * 64f;
                        float ax = x - 0.14f, ay = y - 0.56f; // arrow head pointing right at the top
                        return Mathf.Max(arc, Mathf.Min(ax + 0.02f, (0.42f - ax) * 0.6f - Mathf.Abs(ay) * 0.9f) * 64f);
                    });
                case "check": return Draw("i_check", 128, (x, y) =>
                    {
                        float a = 0.13f - Mathf.Abs((x + 0.3f) + (y + 0.1f)) * 0.7f; if (x > -0.12f || x < -0.62f) a = -1;
                        float b = 0.13f - Mathf.Abs((x + 0.12f) * 1.15f - (y + 0.35f)) * 0.62f; if (x < -0.25f || x > 0.6f) b = -1;
                        return Mathf.Max(a, b) * 64f;
                    });
                case "close": return Draw("i_close", 128, (x, y) => Mathf.Max(0.11f - Mathf.Abs(x - y) * 0.7f, 0.11f - Mathf.Abs(x + y) * 0.7f) * 64f * (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 0.55f ? 1 : 0));
                default: // note
                    return Draw("i_note", 128, (x, y) =>
                    {
                        float hx = x + 0.18f, hy = y + 0.55f; float head = (0.30f - Mathf.Sqrt(hx * hx * 0.75f + hy * hy * 1.5f + hx * hy * -0.5f)) * 64f;
                        float stem = Box(x, y, 0.1f, 0.12f, 0.055f, 0.66f);
                        float fx = x - 0.12f, fy = 0.78f - y; float flag = fx > 0 && fx < 0.42f ? (0.16f - Mathf.Abs(fy - fx * 0.9f - 0.08f)) * 64f : -1;
                        return Mathf.Max(head, Mathf.Max(stem, flag));
                    });
            }
        }

        // ------------------------------------------------------------------ building
        /// <summary>World-space canvas, px × px at the given metres per pixel.</summary>
        public static RectTransform World(string name, Transform parent, float w, float h, float metresPerPx = 0.001f, bool interactive = false, int order = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.worldCamera = Camera.main; c.sortingOrder = order;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2.5f;
            if (interactive) { go.AddComponent<TrackedDeviceGraphicRaycaster>(); go.AddComponent<GraphicRaycaster>(); }
            var g = go.AddComponent<CanvasGroup>(); g.blocksRaycasts = interactive; g.interactable = interactive;
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(w, h); rt.localScale = Vector3.one * metresPerPx;
            return rt;
        }

        /// <summary>px rect measured from the parent's top-left corner.</summary>
        public static RectTransform Place(RectTransform parent, string name, Rect px)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(px.x + px.width / 2, -px.y - px.height / 2); r.sizeDelta = px.size;
            return r;
        }

        public static Image Panel(RectTransform parent, Rect px, Color c, float radius = 16f, bool block = false, string name = "Panel")
        {
            var img = Place(parent, name, px).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = block;
            if (radius > 0) { img.sprite = Round; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 24f / radius; }
            return img;
        }

        public static Image Picture(RectTransform parent, Rect px, Sprite s, Color c, string name = "Image")
        {
            var img = Place(parent, name, px).gameObject.AddComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
            return img;
        }

        public static Text Label(RectTransform parent, string s, int size, Rect px, Color c, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, bool fit = false)
        {
            var t = Place(parent, "Text", px).gameObject.AddComponent<Text>();
            t.font = Font; t.text = s ?? ""; t.fontSize = size; t.fontStyle = style; t.color = c; t.alignment = anchor; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = fit ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            if (fit) { t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(9, size * 2 / 3); t.resizeTextMaxSize = size; }
            return t;
        }

        public static UiButton Button(RectTransform parent, Rect px, string label, string icon, Color fill, Action onClick, int size = 18, float radius = 14f)
        {
            var bg = Panel(parent, px, fill, radius, true, "Button_" + (label ?? icon));
            var b = bg.gameObject.AddComponent<UiButton>();
            b.image = bg; b.fill = fill; b.onClick = onClick;
            var rt = bg.rectTransform;
            bool dark = fill.grayscale > 0.6f && fill.a > 0.5f; var ink = dark ? new Color(0.08f, 0.06f, 0.08f) : Paper;
            if (icon != null)
            {
                float s = Mathf.Min(px.height * 0.5f, 34f); float tw = string.IsNullOrEmpty(label) ? 0 : label.Length * size * 0.52f + 8;
                float x = string.IsNullOrEmpty(label) ? (px.width - s) / 2 : Mathf.Max(10, (px.width - s - tw) / 2);
                b.icon = Picture(rt, new Rect(x, (px.height - s) / 2, s, s), Icon(icon), ink, "Icon");
                if (!string.IsNullOrEmpty(label)) b.label = Label(rt, label, size, new Rect(x + s + 8, 0, px.width - x - s - 10, px.height), ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            else b.label = Label(rt, label, size, new Rect(4, 0, px.width - 8, px.height), ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            return b;
        }
    }

    /// <summary>A button that grows a little and brightens when pointed at, dips when pressed, ticks, and buzzes the controller.</summary>
    public class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Image image, icon;
        public Text label;
        public Color fill;
        public Action onClick;
        float _s = 1f, _v; bool _over, _down;

        public void OnPointerEnter(PointerEventData e) { _over = true; Sfx.Play("hover", 0.25f); Buzz(e, 0.15f, 0.02f); }
        public void OnPointerExit(PointerEventData e) { _over = _down = false; }
        public void OnPointerDown(PointerEventData e) { _down = true; }
        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerClick(PointerEventData e) { Sfx.Play("click", 0.5f); Buzz(e, 0.4f, 0.04f); onClick?.Invoke(); }

        static void Buzz(PointerEventData e, float a, float s)
        {
            if (e is TrackedDeviceEventData t && t.interactor is MonoBehaviour m) ExhibitAudio.Haptic(MuseumGame.IsLeft(m.transform), a, s);
        }

        void OnDisable() { _over = _down = false; _s = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            float want = _down ? 0.95f : _over ? 1.06f : 1f;
            _s = Mathf.SmoothDamp(_s, want, ref _v, 0.06f, Mathf.Infinity, Time.unscaledDeltaTime);
            transform.localScale = new Vector3(_s, _s, 1f);
            if (image) image.color = Color.Lerp(image.color, _over ? Color.Lerp(fill, Color.white, fill.grayscale > 0.6f ? 0.35f : 0.2f) : fill, Ui.Damp(16f));
        }
    }

    /// <summary>Short interface sounds, synthesised once in the museum's own key (D pentatonic).</summary>
    public static class Sfx
    {
        static AudioSource _src;
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        public static void Play(string name, float volume = 0.6f)
        {
            if (!_src)
            {
                var go = new GameObject("MWB_Sfx"); _src = go.AddComponent<AudioSource>(); _src.spatialBlend = 0f; _src.playOnAwake = false;
            }
            if (!Clips.TryGetValue(name, out var c) || !c) Clips[name] = c = Make(name);
            _src.PlayOneShot(c, volume);
        }

        static AudioClip Make(string name)
        {
            const int R = ProceduralAudio.Rate;
            float[] d;
            void Tone(float at, float hz, float len, float amp, float harm = 0.2f)
            {
                int s0 = (int)(at * R), n = (int)(len * R);
                for (int i = 0; i < n && s0 + i < d.Length; i++)
                {
                    float t = i / (float)R; float env = Mathf.Clamp01(t * 400f) * Mathf.Exp(-t * 5f / len);
                    d[s0 + i] += (Mathf.Sin(6.2832f * hz * t) + harm * Mathf.Sin(6.2832f * hz * 2f * t) + harm * 0.5f * Mathf.Sin(6.2832f * hz * 3f * t)) * env * amp;
                }
            }
            switch (name)
            {
                case "hover": d = new float[R / 12]; Tone(0, 1480f, 0.06f, 0.25f, 0.05f); break;
                case "click": d = new float[R / 6]; Tone(0, 587f, 0.09f, 0.5f); Tone(0.03f, 880f, 0.1f, 0.35f); break;
                case "open": d = new float[R / 2]; Tone(0, 440f, 0.3f, 0.3f); Tone(0.07f, 587f, 0.3f, 0.3f); Tone(0.14f, 880f, 0.35f, 0.3f); break;
                case "close": d = new float[R / 3]; Tone(0, 587f, 0.2f, 0.25f); Tone(0.07f, 440f, 0.25f, 0.25f); break;
                case "chime": d = new float[(int)(1.6f * R)]; Tone(0, 587f, 1.2f, 0.35f); Tone(0.12f, 880f, 1.2f, 0.35f); Tone(0.24f, 1175f, 1.3f, 0.35f); break;
                case "whoosh":
                    d = new float[(int)(0.9f * R)]; uint seed = 77; float lp = 0;
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)d.Length; seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; float n = (seed & 0xFFFF) / 32768f - 1f; float k = Mathf.Lerp(0.02f, 0.18f, Mathf.Sin(t * Mathf.PI)); lp += k * (n - lp); d[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.9f; }
                    break;
                default: // fanfare
                    d = new float[(int)(3.2f * R)]; float[] hz = { 293.66f, 369.99f, 440f, 587.33f, 739.99f, 880f, 1174.66f };
                    for (int i = 0; i < hz.Length; i++) { Tone(i * 0.11f, hz[i], 1.8f, 0.3f, 0.35f); Tone(i * 0.11f, hz[i] / 2f, 1.8f, 0.2f, 0.35f); }
                    break;
            }
            var c = AudioClip.Create("sfx_" + name, d.Length, 1, R, false); c.SetData(d, 0);
            return c;
        }
    }
}
