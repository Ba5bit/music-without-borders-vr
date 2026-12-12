using System;
using UnityEngine;
using UnityEngine.UI;

namespace MusicWithoutBorders
{
    /// <summary>
    /// On the head camera. Look at an exhibit for a moment (a ring fills in the middle of the view) and its
    /// info card appears in front of you: title, story, a music player (play, pause, stop, replay) and, for a room's
    /// hero, "Send to the stage". The card always faces you, comes along when you walk, and holds still while you read or press buttons,
    /// and fades away when you look elsewhere for a couple of seconds, walk off, or press ×.
    /// </summary>
    public class GazeInfo : MonoBehaviour
    {
        public float dwellSeconds = 1.2f;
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

        static readonly RaycastHit[] Hits = new RaycastHit[32];

        void Start()
        {
            _cam = GetComponent<Camera>();
            if (!_cam) _cam = Camera.main;
            var origin = GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            _rig = origin ? origin.transform : transform.root;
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
            if (target && target != _shown && OnStage(target) && hitDist > 1.6f) target = null; // playing in the band: no card unless you come close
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
                bool keep = onCard || target == _shown || Vector3.Angle(head.forward, toCard) < 50f;
                _lookAway = keep ? 0f : _lookAway + Time.deltaTime;
                float walked = Vector3.Distance(head.position, _shown.WorldBounds().center);
                if (walked > maxDistance + 1f) Close();          // walked off: the card and its music go
                else if (_lookAway > hideAfterLookingAway) Hide(); // only looked away: the music keeps playing
                else
                {
                    // walked away from the card, right up to it, or to where it covers the instrument: bring it back to a comfortable distance
                    if (toCard.magnitude > cardDistance * 1.5f || toCard.magnitude < cardDistance * 0.55f || Vector3.Angle(toCard, Spot() - head.position) > 18f) _follow = true;
                    if (_follow) _follow = !Place(true);
                    Face(head.position, Ui.Damp(10f));
                }
            }
            _cardAlpha = Mathf.MoveTowards(_cardAlpha, _shown ? 1f : 0f, Time.deltaTime * 4f);
            if (_card)
            {
                UpdatePlayer();
                _cardGroup.alpha = Ui.Smooth(_cardAlpha);
                _cardGroup.interactable = _cardGroup.blocksRaycasts = _cardAlpha > 0.5f;
                float s = _shown ? Mathf.Lerp(0.7f, 1f, Ui.OutBack(_cardAlpha)) : Mathf.Lerp(0.9f, 1f, Ui.Smooth(_cardAlpha));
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

        static bool OnStage(ExhibitInfo e)
        {
            var g = e.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            return g && g.isSelected && g.firstInteractorSelecting is PadSocket;
        }

        // ------------------------------------------------------------------ card
        public void Show(ExhibitInfo e)
        {
            _shown = e;
            _lookAway = 0f;
            if (!_card) BuildCardShell();
            Fill(e);
            _card.SetActive(true);
            _cardAlpha = 0f;
            _follow = false; Place(false);
            Sfx.Play("open", 0.4f);
            MuseumGame.RaiseCard(e);
        }

        /// <summary>Close the card and stop its exhibit's performance (the × button, or walking away).</summary>
        public void Close()
        {
            if (_shown && _audio) _audio.StopAll();
            Hide();
        }

        public void Hide()
        {
            if (_shown) Sfx.Play("close", 0.3f);
            if (_shown) _suppressed = _shown; // don't reopen it until the gaze has left it
            _shown = null;
        }

        /// <summary>Card at eye level beside the exhibit, so the instrument stays free to look at and to play.</summary>
        Vector3 Spot()
        {
            var head = _cam.transform;
            var flat = head.forward;
            float side = 0f;
            if (_shown)
            {
                var b = _shown.WorldBounds();
                flat = b.center - head.position; flat.y = 0;
                float dist = Mathf.Max(0.6f, flat.magnitude); var across = Vector3.Cross(Vector3.up, flat.normalized);
                float half = Mathf.Abs(across.x) * b.extents.x + Mathf.Abs(across.z) * b.extents.z;
                side = Mathf.Clamp(Mathf.Atan2(half + 0.05f, dist) * Mathf.Rad2Deg + Mathf.Atan2(W * 0.0005f, cardDistance) * Mathf.Rad2Deg + 2f, 22f, 34f);
            }
            flat.y = 0;
            if (flat.sqrMagnitude < 1e-4f) { flat = head.up; flat.y = 0; }
            var dir = Quaternion.AngleAxis(side, Vector3.up) * flat.normalized;
            return head.position + dir * cardDistance + Vector3.down * 0.07f;
        }

        /// <summary>Puts the card in its spot, at once or gliding there. True once it is there.</summary>
        bool Place(bool smooth)
        {
            var pos = Spot();
            _card.transform.position = smooth ? Vector3.Lerp(_card.transform.position, pos, Ui.Damp(5f)) : pos;
            if (!smooth) Face(_cam.transform.position, 1f);
            return Vector3.Distance(_card.transform.position, pos) < 0.04f;
        }

        bool _follow;

        /// <summary>Turns the card straight at the visitor, upright.</summary>
        void Face(Vector3 eyes, float k)
        {
            var t = _card.transform; var d = t.position - eyes; if (new Vector2(d.x, d.z).sqrMagnitude < 0.01f) return;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d, Vector3.up), k);
        }

        const float W = 520f, H = 430f; // canvas px; 1 px = 1 mm
        UiButton _playBtn; Image _bar; Text _time; ExhibitAudio _audio;

        void BuildCardShell()
        {
            _cardRt = Ui.World("MWB_InfoCard", null, W, H, 0.001f, true, 100);
            _card = _cardRt.gameObject;
            _cardGroup = _card.GetComponent<CanvasGroup>();
        }

        void Fill(ExhibitInfo e)
        {
            for (int i = _cardRt.childCount - 1; i >= 0; i--) Destroy(_cardRt.GetChild(i).gameObject);
            var t = e.Text;
            var accent = Ui.Accent(e.exhibitId);
            _audio = e.audioTarget; _playBtn = null; _bar = null;

            Ui.Panel(_cardRt, new Rect(0, 0, W, H), Ui.Ink, 26, true); // the ray stops on the card instead of passing through to the room
            Ui.Panel(_cardRt, new Rect(24, 26, 5, 72), accent, 3);
            Ui.Label(_cardRt, Ui.Country(e.exhibitId).ToUpper(), 14, new Rect(42, 20, W - 130, 20), accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(_cardRt, t.title, 34, new Rect(42, 38, W - 120, 42), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            Ui.Label(_cardRt, t.native, 19, new Rect(42, 78, W - 64, 26), Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Italic, true);
            Ui.Label(_cardRt, t.origin, 15, new Rect(24, 110, W - 48, 22), Ui.Grey, TextAnchor.MiddleLeft, FontStyle.Normal, true);
            var body = Ui.Label(_cardRt, t.body, 18, new Rect(24, 138, W - 48, 148), Ui.Paper, TextAnchor.UpperLeft, FontStyle.Normal, true);
            body.lineSpacing = 1.08f;
            Ui.Button(_cardRt, new Rect(W - 62, 22, 40, 40), null, "close", Ui.Ink2, Close, 18, 20);

            var audio = _audio;
            if (audio)
            {
                // player: play / pause, stop, from the start, and how far along it is
                Ui.Panel(_cardRt, new Rect(18, 296, W - 36, 62), new Color(1, 1, 1, 0.055f), 18);
                _playBtn = Ui.Button(_cardRt, new Rect(26, 304, 46, 46), null, "play", accent, () => audio.TogglePerformance(), 18, 23);
                Ui.Button(_cardRt, new Rect(80, 304, 46, 46), null, "stop", Ui.Ink2, () => audio.StopAll(), 18, 23);
                Ui.Button(_cardRt, new Rect(134, 304, 46, 46), null, "replay", Ui.Ink2, () => audio.ReplayPerformance(), 18, 23);
                Ui.Label(_cardRt, "Listen", 15, new Rect(194, 302, 120, 22), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                _time = Ui.Label(_cardRt, "", 13, new Rect(W - 130, 302, 92, 22), Ui.Grey, TextAnchor.MiddleRight);
                Ui.Panel(_cardRt, new Rect(194, 332, W - 232, 6), new Color(1, 1, 1, 0.15f), 3);
                _bar = Ui.Panel(_cardRt, new Rect(194, 332, 6, 6), accent, 3);
                _bar.rectTransform.pivot = new Vector2(0, 0.5f); _bar.rectTransform.anchoredPosition = new Vector2(194, -335);
            }
            if (e.isHero && !OnStage(e))
            {
                var id = e.exhibitId;
                Ui.Button(_cardRt, new Rect(18, 368, W - 36, 44), "Send to the stage", "play", new Color(accent.r * 0.62f, accent.g * 0.62f, accent.b * 0.62f, 1f), () => { HeroInstrument.SendToStage(id); Hide(); }, 18);
            }
            else if (audio)
                Ui.Label(_cardRt, (e.Strike ? "Point at it and " : "Point along it and ") + (MuseumGame.Desktop ? "click" : "pull the trigger") + (e.Strike ? " to ring it" : " to play"), 14, new Rect(24, 368, W - 48, 44), Ui.Grey, TextAnchor.MiddleCenter, FontStyle.Italic);
        }

        void UpdatePlayer()
        {
            if (!_audio || !_playBtn) return;
            _playBtn.icon.sprite = Ui.Icon(_audio.PerformancePlaying ? "pause" : "play");
            float p = _audio.PerformanceActive ? _audio.PerformanceProgress : 0f, len = _audio.PerformanceLength;
            _bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(6, (W - 232) * p), 6);
            string T(float x) => Mathf.FloorToInt(x / 60f) + ":" + Mathf.FloorToInt(x % 60f).ToString("00");
            _time.text = len > 0 ? T(p * len) + " / " + T(len) : "";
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
            var back = Img(_reticle, Ui.Ring, new Color(1, 1, 1, 0.25f));
            _ringFill = Img(_reticle, Ui.Ring, new Color(1f, 0.8f, 0.45f, 0.95f));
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
    }
}
