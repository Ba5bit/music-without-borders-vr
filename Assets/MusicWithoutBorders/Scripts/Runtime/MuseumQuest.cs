using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MusicWithoutBorders
{
    /// <summary>
    /// The visitor's to-do list: a music passport. A slim tracker at the edge of the view shows the next thing to do; left Y (B on
    /// the keyboard) opens the whole list with a stamp for each country. Finishing everything sets off the confetti.
    /// </summary>
    public class MuseumQuest : MonoBehaviour
    {
        class Task { public string title, hint; public int goal; public Func<int> done; public int last; public bool complete; public float bar; }

        readonly List<Task> _tasks = new List<Task>();
        readonly HashSet<string> _met = new HashSet<string>(), _played = new HashSet<string>(), _stories = new HashSet<string>(), _pads = new HashSet<string>();
        bool _bell, _drum, _finished;
        float _ready;

        // tracker
        RectTransform _track; CanvasGroup _trackGroup; Text _trackTitle, _trackHint, _trackCount; Image _trackBar; Vector3 _dir; float _barK;
        // passport
        RectTransform _book; CanvasGroup _bookGroup; float _bookK; bool _open; Vector3 _bookPos;
        readonly List<(Image tick, Image box, Text title, Text count, Image bar)> _rows = new List<(Image, Image, Text, Text, Image)>();
        readonly Dictionary<string, (Image ring, Image glow, Image tick, Text count)> _stamps = new Dictionary<string, (Image, Image, Image, Text)>();
        readonly HashSet<string> _stamped = new HashSet<string>();
        static readonly string[] Countries = { "KZ", "KR", "VN" };

        void OnEnable()
        {
            MuseumGame.CardOpened += OnCard; MuseumGame.StoryFinished += OnStory; MuseumGame.PadChanged += OnPad; ExhibitAudio.Played += OnPlayed;
        }
        void OnDisable()
        {
            MuseumGame.CardOpened -= OnCard; MuseumGame.StoryFinished -= OnStory; MuseumGame.PadChanged -= OnPad; ExhibitAudio.Played -= OnPlayed;
        }

        void OnCard(ExhibitInfo e) { _met.Add(e.exhibitId); Check(); }
        void OnStory(string c) { _stories.Add(c); Check(); }
        void OnPad(string p, bool on) { if (on) _pads.Add(p); else _pads.Remove(p); Check(); }
        void OnPlayed(ExhibitAudio a)
        {
            var e = a.GetComponent<ExhibitInfo>(); if (!e) return;
            _played.Add(e.exhibitId);
            if (e.exhibitId == "KR_Bell") _bell = true;
            if (e.exhibitId == "VN_Drum") _drum = true;
            Check();
        }

        void Start()
        {
            int all = Mathf.Max(1, ExhibitInfo.All.Count);
            _tasks.Add(new Task { title = "Meet the instruments", hint = "Look at an instrument until the ring fills", goal = all, done = () => _met.Count });
            _tasks.Add(new Task { title = "Play eight different instruments", hint = "Point at one and pull the trigger", goal = Mathf.Min(8, all), done = () => _played.Count });
            _tasks.Add(new Task { title = "Ring the Divine Bell", hint = "It hangs at the back of the Korean room", goal = 1, done = () => _bell ? 1 : 0 });
            _tasks.Add(new Task { title = "Beat the Đông Sơn drum", hint = "At the back of the Vietnamese room", goal = 1, done = () => _drum ? 1 : 0 });
            _tasks.Add(new Task { title = "Watch the three music stories", hint = "Each country room has a story screen", goal = 3, done = () => _stories.Count });
            _tasks.Add(new Task { title = "Build a band on the stage", hint = "Bring the dombra, the eunggo and the đàn bầu", goal = 3, done = () => _pads.Count });
            BuildTracker(); BuildBook(); _ready = Time.time + 5f; Refresh();
        }

        void Check()
        {
            foreach (var t in _tasks)
            {
                int n = Mathf.Min(t.goal, t.done());
                if (n > t.last && n < t.goal) Sfx.Play("hover", 0.6f);
                t.last = t.complete ? t.goal : n;
                if (n >= t.goal && !t.complete)
                {
                    t.complete = true; Sfx.Play("chime", 0.7f);
                    MuseumGame.Toast("<b>Done!</b>   " + t.title, Ui.Accent("KZ"), 3.5f);
                }
            }
            foreach (var c in Countries)
                if (!_stamped.Contains(c) && Met(c) >= Total(c) && _stories.Contains(c))
                {
                    _stamped.Add(c); Sfx.Play("fanfare", 0.5f);
                    MuseumGame.Toast("<b>" + Ui.Country(c) + "</b> is stamped in your music passport", Ui.Accent(c), 4f);
                    var h = Camera.main.transform; MuseumGame.Confetti(h.position + h.forward * 1.6f + Vector3.down * 0.4f, 40, Ui.Accent(c), Ui.Gold);
                }
            if (!_finished && _tasks.Count > 0 && _tasks.TrueForAll(t => t.complete))
            {
                _finished = true; Sfx.Play("fanfare", 0.8f);
                MuseumGame.Toast("<b>You explored it all.</b>   Music really has no borders!", Ui.Gold, 8f);
                var h = Camera.main.transform; for (int i = -1; i <= 1; i++) MuseumGame.Confetti(h.position + Quaternion.Euler(0, i * 35, 0) * h.forward * 2f + Vector3.down * 0.5f, 70);
                if (!_open) Toggle();
            }
            Refresh();
        }

        int Met(string c) { int n = 0; foreach (var id in _met) if (id.StartsWith(c)) n++; return n; }
        static int Total(string c) { int n = 0; foreach (var e in ExhibitInfo.All) if (e.exhibitId.StartsWith(c)) n++; return n; }
        Task Next => _tasks.Find(t => !t.complete);

        // ------------------------------------------------------------------ tracker
        void BuildTracker()
        {
            _track = Ui.World("MWB_Tracker", null, 440, 104, 0.00115f, false, 90);
            Ui.Panel(_track, new Rect(0, 0, 440, 104), new Color(0.055f, 0.05f, 0.075f, 0.9f), 22);
            Ui.Picture(_track, new Rect(14, 18, 36, 36), Ui.Icon("note"), Ui.Gold);
            _trackTitle = Ui.Label(_track, "", 23, new Rect(60, 10, 296, 34), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            _trackCount = Ui.Label(_track, "", 24, new Rect(350, 10, 74, 34), Ui.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            _trackHint = Ui.Label(_track, "", 18, new Rect(60, 45, 364, 28), new Color(0.86f, 0.84f, 0.8f), TextAnchor.MiddleLeft, FontStyle.Normal, true);
            Ui.Panel(_track, new Rect(18, 84, 404, 8), new Color(1, 1, 1, 0.18f), 4);
            _trackBar = Ui.Panel(_track, new Rect(18, 84, 404, 8), Ui.Gold, 4); Left(_trackBar.rectTransform);
            _trackGroup = _track.GetComponent<CanvasGroup>(); _trackGroup.alpha = 0;
        }
        static void Left(RectTransform r) { var p = r.anchoredPosition; p.x -= r.sizeDelta.x / 2; r.pivot = new Vector2(0, 0.5f); r.anchoredPosition = p; }

        // ------------------------------------------------------------------ passport
        void BuildBook()
        {
            const float W = 560, H = 600;
            _book = Ui.World("MWB_Passport", null, W, H, 0.001f, true, 130);
            Ui.Panel(_book, new Rect(0, 0, W, H), Ui.Ink, 26, true);
            Ui.Label(_book, "YOUR MUSIC PASSPORT", 15, new Rect(30, 22, 400, 22), Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(_book, "To-do list", 34, new Rect(30, 44, 400, 42), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Button(_book, new Rect(W - 66, 24, 42, 42), null, "close", Ui.Ink2, Toggle, 18, 20);
            for (int i = 0; i < 3; i++)
            {
                var c = Countries[i]; float x = 42 + i * 168; var accent = Ui.Accent(c);
                var glow = Ui.Picture(_book, new Rect(x - 26, 78, 192, 192), Ui.Glow, new Color(accent.r, accent.g, accent.b, 0f));
                Ui.Picture(_book, new Rect(x + 20, 112, 100, 100), Ui.Ring, new Color(1, 1, 1, 0.14f));
                var ring = Ui.Picture(_book, new Rect(x + 20, 112, 100, 100), Ui.Ring, accent); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillAmount = 0;
                var tick = Ui.Picture(_book, new Rect(x + 42, 134, 56, 56), Ui.Icon("check"), new Color(accent.r, accent.g, accent.b, 0f));
                var count = Ui.Label(_book, "", 24, new Rect(x + 20, 112, 100, 100), Ui.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Label(_book, Ui.Country(c), 17, new Rect(x - 10, 216, 160, 24), Ui.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                _stamps[c] = (ring, glow, tick, count);
            }
            for (int i = 0; i < _tasks.Count; i++)
            {
                float y = 258 + i * 55;
                Ui.Panel(_book, new Rect(24, y, W - 48, 49), new Color(1, 1, 1, 0.045f), 14);
                var box = Ui.Panel(_book, new Rect(38, y + 11, 27, 27), new Color(1, 1, 1, 0.12f), 8);
                var tick = Ui.Picture(_book, new Rect(39, y + 12, 25, 25), Ui.Icon("check"), new Color(0.06f, 0.05f, 0.07f, 0f));
                var title = Ui.Label(_book, _tasks[i].title, 20, new Rect(80, y + 3, 340, 30), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                var count = Ui.Label(_book, "", 18, new Rect(W - 130, y + 3, 92, 30), Ui.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
                Ui.Panel(_book, new Rect(80, y + 38, W - 118, 4), new Color(1, 1, 1, 0.12f), 2);
                var bar = Ui.Panel(_book, new Rect(80, y + 38, W - 118, 4), Ui.Gold, 2); Left(bar.rectTransform);
                _rows.Add((tick, box, title, count, bar));
            }
            _bookGroup = _book.GetComponent<CanvasGroup>(); _book.gameObject.SetActive(false);
        }

        void Refresh()
        {
            if (_rows.Count == 0) return;
            for (int i = 0; i < _tasks.Count; i++)
            {
                var t = _tasks[i]; var r = _rows[i]; int n = t.complete ? t.goal : Mathf.Min(t.goal, t.done());
                r.count.text = n + " / " + t.goal; r.title.color = t.complete ? Ui.Grey : Ui.Paper;
                r.box.color = t.complete ? Ui.Accent("KZ") : new Color(1, 1, 1, 0.12f); r.tick.color = new Color(0.06f, 0.05f, 0.07f, t.complete ? 1 : 0);
            }
            foreach (var c in Countries)
            {
                var s = _stamps[c]; float got = Met(c) + (_stories.Contains(c) ? 1 : 0), all = Total(c) + 1; bool full = _stamped.Contains(c); var a = Ui.Accent(c);
                s.ring.fillAmount = got / all; s.count.text = full ? "" : (int)got + "/" + (int)all; s.tick.color = new Color(a.r, a.g, a.b, full ? 1 : 0); s.glow.color = new Color(a.r, a.g, a.b, full ? 0.35f : 0f);
            }
            var nx = Next;
            _trackTitle.text = nx != null ? nx.title : "All done, maestro!";
            _trackHint.text = nx != null ? nx.hint : "Enjoy the concert on the stage";
            _trackCount.text = nx != null ? Mathf.Min(nx.goal, nx.done()) + "/" + nx.goal : "";
        }

        public void Toggle()
        {
            _open = !_open; Sfx.Play(_open ? "open" : "close", 0.4f);
            if (!_open) return;
            var cam = Camera.main.transform; var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            _bookPos = cam.position + Quaternion.Euler(0, -12, 0) * f * 0.95f + Vector3.down * 0.08f;
            _book.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (!cam || !_track) return; var h = cam.transform;
            if (MuseumGame.Instance && MuseumGame.Instance.ListPressed()) Toggle();

            // tracker: eases after the head, up and to the left
            var f = Vector3.ProjectOnPlane(h.forward, Vector3.up); if (f.sqrMagnitude > 0.02f) _dir = _dir == Vector3.zero ? f.normalized : Vector3.Slerp(_dir, f.normalized, Ui.Damp(3.5f));
            bool show = Time.time > _ready && !_open && !StoryKiosk.Watching;
            _trackGroup.alpha = Mathf.MoveTowards(_trackGroup.alpha, show ? 1 : 0, Time.deltaTime * 2.5f);
            var p = h.position + Quaternion.Euler(0, -26f, 0) * _dir * 1.15f + Vector3.up * 0.34f;
            _track.SetPositionAndRotation(p, Quaternion.LookRotation(p - h.position, Vector3.up));
            var nx = Next; float want = nx != null ? Mathf.Clamp01(nx.done() / (float)nx.goal) : 1f;
            _barK = Mathf.Lerp(_barK, want, Ui.Damp(5f)); _trackBar.rectTransform.sizeDelta = new Vector2(Mathf.Max(8, 404 * _barK), 8);

            _bookK = Mathf.MoveTowards(_bookK, _open ? 1 : 0, Time.deltaTime * 3.2f);
            if (_bookK <= 0f) { if (_book.gameObject.activeSelf) _book.gameObject.SetActive(false); return; }
            if (_open && Vector3.Distance(h.position, _bookPos) > 2.2f) Toggle();
            _book.SetPositionAndRotation(_bookPos + Vector3.down * (0.12f * (1 - Ui.OutCubic(_bookK))), Quaternion.LookRotation(_bookPos - h.position, Vector3.up));
            _book.localScale = Vector3.one * (0.001f * Mathf.Lerp(0.8f, 1f, Ui.OutBack(_bookK))); _bookGroup.alpha = Ui.Smooth(_bookK * 1.4f); _bookGroup.blocksRaycasts = _open;
            for (int i = 0; i < _tasks.Count; i++)
            {
                var t = _tasks[i]; t.bar = Mathf.Lerp(t.bar, t.complete ? 1 : Mathf.Clamp01(t.done() / (float)t.goal), Ui.Damp(4f));
                _rows[i].bar.rectTransform.sizeDelta = new Vector2(442 * t.bar, 4); _rows[i].bar.color = t.complete ? Ui.Accent("KZ") : Ui.Gold;
            }
        }
    }
}
