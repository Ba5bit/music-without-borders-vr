using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MusicWithoutBorders
{
    /// <summary>
    /// On the head camera. Look at an exhibit for a moment (a ring fills in the middle of the view) and its
    /// info card appears in front of you: title, story, Sound / Performance / note buttons and, for a room's
    /// hero, "Send to stage". The card stays put while you read or press buttons (point the controller ray at it),
    /// and fades away when you look elsewhere for a couple of seconds, walk off, or press ×.
    /// </summary>
    public class GazeInfo : MonoBehaviour
    {
        public float dwellSeconds = 1.8f;
        public float maxDistance = 6f;
        [Tooltip("Extra tolerance around the gaze ray, so thin instruments are easy to look at")]
        public float gazeRadius = 0.08f;
        public float cardDistance = 0.75f;
        public float hideAfterLookingAway = 2.5f;

        Camera _cam;
        Transform _rig;
        ExhibitInfo _candidate, _shown, _suppressed;
        float _dwell, _lookAway;
        GameObject _card;
        RectTransform _cardRt;
        CanvasGroup _cardGroup;
        float _cardAlpha;
        Vector3 _cardAnchorCam;
        RectTransform _reticle;
        Image _ringFill;
        CanvasGroup _reticleGroup;

        static Font _font;
        static Sprite _ring, _blank;

        static readonly RaycastHit[] Hits = new RaycastHit[32];

        void Start()
        {
            _cam = GetComponent<Camera>();
            if (!_cam) _cam = Camera.main;
            var origin = GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            _rig = origin ? origin.transform : transform.root;
            _font = _font ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildReticle();
        }

        void Update()
        {
            if (!_cam) { _cam = Camera.main; if (!_cam) return; }
            var head = _cam.transform;
            var ray = new Ray(head.position, head.forward);
            bool onCard = _card && _cardAlpha > 0.3f && RayHitsCard(ray);
            float hitDist = 0f;
            var target = onCard ? null : Pick(ray, out hitDist);
            if (onCard) hitDist = 0;

            if (target != _suppressed) _suppressed = null;
            if (target != null && target != _shown && target != _suppressed)
            {
                if (target != _candidate) { _candidate = target; _dwell = 0f; }
                _dwell += Time.deltaTime;
                if (_dwell >= dwellSeconds) { Show(target); _candidate = null; _dwell = 0f; }
            }
            else { _candidate = null; _dwell = 0f; }

            float progress = _candidate ? Mathf.Clamp01(_dwell / dwellSeconds) : 0f;
            foreach (var e in ExhibitInfo.All)
            {
                e.focus = e == _shown ? 1f : e == _candidate ? progress : 0f;
                e.cardOpen = e == _shown;
            }
            UpdateReticle(progress, hitDist);

            if (_shown)
            {
                var toCard = _card.transform.position - head.position;
                bool keep = onCard || target == _shown || Vector3.Angle(head.forward, toCard) < 40f;
                _lookAway = keep ? 0f : _lookAway + Time.deltaTime;
                float walked = Vector3.Distance(head.position, _shown.WorldBounds().center);
                if (_lookAway > hideAfterLookingAway || walked > maxDistance + 1f) Hide();
                else if (toCard.magnitude > cardDistance * 2.2f) Place(true); // walked away from the card: bring it along
            }
            _cardAlpha = Mathf.MoveTowards(_cardAlpha, _shown ? 1f : 0f, Time.deltaTime * 4f);
            if (_card)
            {
                _cardGroup.alpha = _cardAlpha;
                _cardGroup.interactable = _cardGroup.blocksRaycasts = _cardAlpha > 0.5f;
                float s = Mathf.Lerp(0.92f, 1f, _cardAlpha);
                _card.transform.localScale = Vector3.one * 0.001f * s;
                if (_cardAlpha <= 0f && !_shown) _card.SetActive(false);
            }
        }

        /// <summary>Exhibit under the gaze ray (or close to it), unless a wall or other solid thing is clearly in front.</summary>
        ExhibitInfo Pick(Ray ray, out float distance)
        {
            distance = maxDistance;
            float solid = maxDistance;
            ExhibitInfo direct = null;
            int n = Physics.RaycastNonAlloc(ray, Hits, maxDistance, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(Hits, 0, n, HitComparer.Instance);
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider;
                if (_rig && c.transform.IsChildOf(_rig)) continue;
                var e = c.GetComponentInParent<ExhibitInfo>();
                if (e && e.isActiveAndEnabled) { direct = e; distance = Hits[i].distance; break; }
                if (c.isTrigger) continue;
                solid = Hits[i].distance; distance = solid; break;
            }
            if (direct) return direct;

            ExhibitInfo best = null;
            float bestD = float.MaxValue;
            n = Physics.SphereCastNonAlloc(ray, gazeRadius, Hits, maxDistance, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                if (h.distance <= 0f || h.distance > solid + 0.35f || h.distance >= bestD) continue;
                if (_rig && h.collider.transform.IsChildOf(_rig)) continue;
                var e = h.collider.GetComponentInParent<ExhibitInfo>();
                if (e && e.isActiveAndEnabled) { best = e; bestD = h.distance; }
            }
            if (best) distance = bestD;
            return best;
        }

        class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitComparer Instance = new HitComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        bool RayHitsCard(Ray ray)
        {
            var t = _card.transform;
            var plane = new Plane(-t.forward, t.position);
            if (!plane.Raycast(ray, out float d) || d > 3f) return false;
            var local = _cardRt.InverseTransformPoint(ray.GetPoint(d));
            return _cardRt.rect.Contains(new Vector2(local.x, local.y));
        }

        // ------------------------------------------------------------------ card
        public void Show(ExhibitInfo e)
        {
            _shown = e;
            _lookAway = 0f;
            if (!_card) BuildCardShell();
            Fill(e);
            _card.SetActive(true);
            Place(false);
        }

        public void Hide()
        {
            if (_shown) _suppressed = _shown; // don't reopen it until the gaze has left it
            _shown = null;
        }

        /// <summary>Card in front of the eyes, a little low and to the right, so the exhibit itself stays in view.</summary>
        void Place(bool smooth)
        {
            var head = _cam.transform;
            var fwd = head.forward;
            float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg, -30f, 15f) - 8f;
            var flat = fwd; flat.y = 0;
            if (flat.sqrMagnitude < 1e-4f) flat = head.up; flat.y = 0;
            flat.Normalize();
            var dir = Quaternion.AngleAxis(-pitch, Vector3.Cross(Vector3.up, flat)) * flat;
            var right = Vector3.Cross(Vector3.up, flat).normalized;
            var pos = head.position + dir * cardDistance + right * 0.22f;
            var rot = Quaternion.LookRotation(pos - head.position, Vector3.up);
            if (smooth)
            {
                _card.transform.position = Vector3.Lerp(_card.transform.position, pos, Time.deltaTime * 3f);
                _card.transform.rotation = Quaternion.Slerp(_card.transform.rotation, rot, Time.deltaTime * 3f);
            }
            else _card.transform.SetPositionAndRotation(pos, rot);
        }

        const float W = 480f, H = 400f; // canvas px; 1 px = 1 mm

        void BuildCardShell()
        {
            _card = new GameObject("MWB_InfoCard", typeof(RectTransform));
            var canvas = _card.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _cam;
            canvas.sortingOrder = 100;
            _card.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            _card.AddComponent<TrackedDeviceGraphicRaycaster>();
            _card.AddComponent<GraphicRaycaster>();
            _cardGroup = _card.AddComponent<CanvasGroup>();
            _cardRt = (RectTransform)_card.transform;
            _cardRt.sizeDelta = new Vector2(W, H);
            _cardRt.localScale = Vector3.one * 0.001f;
        }

        static Color Accent(string id) =>
            id.StartsWith("KZ") ? new Color(0.1f, 0.85f, 0.7f) : id.StartsWith("KR") ? new Color(0.95f, 0.3f, 0.25f) : new Color(0.68f, 0.4f, 1f);

        static string Country(string id) => id.StartsWith("KZ") ? "KAZAKHSTAN" : id.StartsWith("KR") ? "KOREA" : "VIETNAM";

        void Fill(ExhibitInfo e)
        {
            for (int i = _cardRt.childCount - 1; i >= 0; i--) Destroy(_cardRt.GetChild(i).gameObject);
            var t = e.Text;
            var accent = Accent(e.exhibitId);

            var bg = Panel(_cardRt, new Rect(0, 0, W, H), new Color(0.055f, 0.05f, 0.06f, 0.93f));
            bg.raycastTarget = true; // ray stops on the card instead of passing through to the room
            Panel(_cardRt, new Rect(0, 0, W, 8), accent);
            Label(_cardRt, Country(e.exhibitId), 15, FontStyle.Bold, new Rect(22, 18, W - 100, 20), TextAnchor.UpperLeft, accent);
            Label(_cardRt, t.title, 36, FontStyle.Bold, new Rect(22, 38, W - 100, 44), TextAnchor.UpperLeft, Color.white);
            Label(_cardRt, t.native, 22, FontStyle.Italic, new Rect(22, 82, W - 44, 28), TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.55f));
            Label(_cardRt, t.origin, 16, FontStyle.Normal, new Rect(22, 110, W - 44, 24), TextAnchor.UpperLeft, new Color(0.78f, 0.78f, 0.78f));
            var body = Label(_cardRt, t.body, 18, FontStyle.Normal, new Rect(22, 140, W - 44, H - 140 - 112), TextAnchor.UpperLeft, Color.white);
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 13; body.resizeTextMaxSize = 18;
            body.lineSpacing = 1.05f;

            Button(_cardRt, "×", new Rect(W - 62, 18, 42, 42), Hide, 30, new Color(1, 1, 1, 0.08f));

            var audio = e.audioTarget;
            int cols = e.isHero ? 3 : 2;
            float gap = 8f, bw = (W - 44 - gap * (cols - 1)) / cols;
            if (audio)
            {
                Button(_cardRt, "▶ Sound", new Rect(22, H - 104, bw, 42), () => audio.PlaySample());
                Button(_cardRt, "▶ Performance", new Rect(22 + bw + gap, H - 104, bw, 42), () => audio.TogglePerformance());
            }
            if (e.isHero)
            {
                var id = e.exhibitId;
                Button(_cardRt, "Send to stage ▶", new Rect(22 + 2 * (bw + gap), H - 104, bw, 42), () => { HeroInstrument.SendToStage(id); Hide(); }, 17, new Color(accent.r * 0.55f, accent.g * 0.55f, accent.b * 0.55f, 1f));
            }
            if (audio)
            {
                string[] notes = { "D", "E", "F#", "A", "B", "D'" };
                float nw = (W - 44 - 5 * 6) / 6f;
                for (int i = 0; i < notes.Length; i++)
                {
                    int deg = i;
                    Button(_cardRt, notes[i], new Rect(22 + i * (nw + 6), H - 54, nw, 38), () => audio.PlayScaleDegree(deg), 18);
                }
            }
        }

        // ------------------------------------------------------------------ reticle
        void BuildReticle()
        {
            var go = new GameObject("MWB_GazeReticle", typeof(RectTransform));
            go.transform.SetParent(_cam ? _cam.transform : transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 200;
            _reticleGroup = go.AddComponent<CanvasGroup>();
            _reticleGroup.alpha = 0f;
            _reticleGroup.blocksRaycasts = false;
            _reticle = (RectTransform)go.transform;
            _reticle.sizeDelta = new Vector2(100, 100);
            var back = Img(_reticle, RingSprite(), new Color(1, 1, 1, 0.25f));
            _ringFill = Img(_reticle, RingSprite(), new Color(1f, 0.8f, 0.45f, 0.95f));
            _ringFill.type = Image.Type.Filled;
            _ringFill.fillMethod = Image.FillMethod.Radial360;
            _ringFill.fillOrigin = (int)Image.Origin360.Top;
            _ringFill.fillClockwise = true;
            back.raycastTarget = _ringFill.raycastTarget = false;
        }

        void UpdateReticle(float progress, float hitDist)
        {
            if (!_reticle) return;
            _reticleGroup.alpha = Mathf.MoveTowards(_reticleGroup.alpha, progress > 0.06f ? 1f : 0f, Time.deltaTime * 6f);
            _ringFill.fillAmount = progress;
            // in front of whatever is looked at, constant angular size (about 2.5 degrees)
            float d = Mathf.Clamp(hitDist * 0.85f, 0.35f, 1.5f);
            _reticle.localPosition = new Vector3(0, 0, d);
            _reticle.localRotation = Quaternion.identity;
            _reticle.localScale = Vector3.one * (0.044f * d / 100f);
        }

        static Image Img(RectTransform parent, Sprite s, Color c)
        {
            var go = new GameObject("Ring", typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = s; img.color = c;
            return img;
        }

        static Sprite RingSprite()
        {
            if (_ring) return _ring;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - 0.70f) / 0.04f) * Mathf.Clamp01((0.98f - r) / 0.04f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            _ring = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return _ring;
        }

        // ------------------------------------------------------------------ ui helpers
        static void Place(RectTransform parent, RectTransform r, Rect px)
        {
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(px.x, -px.y);
            r.sizeDelta = new Vector2(px.width, px.height);
        }

        static Image Panel(RectTransform parent, Rect px, Color c)
        {
            var go = new GameObject("Panel", typeof(RectTransform));
            Place(parent, (RectTransform)go.transform, px);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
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

        static void Button(RectTransform parent, string s, Rect px, Action onClick, int fontSize = 17, Color? fill = null)
        {
            var go = new GameObject("Button_" + s, typeof(RectTransform));
            Place(parent, (RectTransform)go.transform, px);
            var img = go.AddComponent<Image>();
            img.color = fill ?? new Color(0.2f, 0.19f, 0.22f, 0.98f);
            var b = go.AddComponent<UnityEngine.UI.Button>();
            var cb = b.colors;
            cb.highlightedColor = new Color(1f, 0.75f, 0.4f);
            cb.selectedColor = cb.normalColor;
            cb.pressedColor = new Color(1f, 0.55f, 0.2f);
            b.colors = cb;
            b.onClick.AddListener(() => onClick());
            Label((RectTransform)go.transform, s, fontSize, FontStyle.Bold, new Rect(0, 0, px.width, px.height), TextAnchor.MiddleCenter, Color.white);
        }
    }
}
