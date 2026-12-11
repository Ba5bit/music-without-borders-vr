using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MusicWithoutBorders
{
    /// <summary>The conductor's desk by the stage: play, pause or restart the band, switch single instruments off and on, or send them home.</summary>
    public class StageConsole : MonoBehaviour
    {
        public StageBand band;

        static readonly (string id, string name, string part)[] Parts = { ("KZ", "Dombra", "harmony"), ("KR", "Eunggo", "rhythm"), ("VN", "Đàn bầu", "melody") };
        UiButton _play; readonly Dictionary<string, (Image dot, Text title, Text state, UiButton mute, UiButton home)> _rows = new Dictionary<string, (Image, Text, Text, UiButton, UiButton)>();
        readonly List<RectTransform> _bars = new List<RectTransform>();

        void Start()
        {
            const float W = 720, H = 440;
            var rt = Ui.World("Canvas", transform, W, H, 0.001f, true, 20);
            rt.localPosition = Vector3.zero; rt.localRotation = Quaternion.identity;
            Ui.Panel(rt, new Rect(0, 0, W, H), Ui.Ink, 26, true);
            Ui.Label(rt, "THE BAND", 34, new Rect(32, 20, 300, 44), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < 24; i++) // little level meter
            {
                var b = Ui.Panel(rt, new Rect(400 + i * 12, 52, 7, 8), Color.Lerp(Ui.Accent("KZ"), Ui.Accent("VN"), i / 23f), 3); b.rectTransform.pivot = new Vector2(0.5f, 0f); _bars.Add(b.rectTransform);
            }
            for (int i = 0; i < Parts.Length; i++)
            {
                var (id, name, part) = Parts[i]; float y = 84 + i * 76; var a = Ui.Accent(id);
                Ui.Panel(rt, new Rect(24, y, W - 48, 66), new Color(1, 1, 1, 0.05f), 18);
                var dot = Ui.Picture(rt, new Rect(42, y + 20, 26, 26), Ui.Circle, a);
                var t = Ui.Label(rt, name, 25, new Rect(84, y + 6, 250, 32), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                var st = Ui.Label(rt, "", 16, new Rect(84, y + 36, 300, 22), Ui.Grey);
                var mute = Ui.Button(rt, new Rect(W - 330, y + 11, 130, 44), "Mute", null, Ui.Ink2, () => Mute(id));
                var home = Ui.Button(rt, new Rect(W - 190, y + 11, 150, 44), "Send home", null, Ui.Ink2, () => HeroInstrument.SendHome(id));
                _rows[id] = (dot, t, st, mute, home);
            }
            _play = Ui.Button(rt, new Rect(24, 330, 330, 84), "Pause", "pause", Ui.Gold, () => { if (band) band.SetPaused(!band.Paused); }, 30, 22);
            Ui.Button(rt, new Rect(366, 330, 330, 84), "From the top", "replay", Ui.Ink2, () => { if (band) band.Restart(); }, 26, 22);
        }

        void Mute(string id)
        {
            var p = band ? band.parts.Find(x => x.padId == id) : null;
            if (p != null && p.on) band.SetMuted(id, !p.muted);
        }

        void Update()
        {
            if (!band || _play == null) return;
            bool any = band.AnyOn, paused = band.Paused;
            _play.icon.sprite = Ui.Icon(paused || !any ? "play" : "pause"); _play.label.text = paused ? "Play" : any ? "Pause" : "Waiting…";
            foreach (var p in band.parts)
            {
                if (!_rows.TryGetValue(p.padId, out var r)) continue;
                r.state.text = !p.on ? "not on the stage yet" : p.muted ? "muted" : paused ? "paused" : "playing the " + p.role;
                var a = Ui.Accent(p.padId); float k = p.on && !p.muted && !paused ? 0.75f + 0.25f * Mathf.Sin(Time.time * 6f) : p.on ? 0.45f : 0.18f;
                r.dot.color = new Color(a.r, a.g, a.b, k); r.title.color = p.on ? Ui.Paper : Ui.Grey;
                r.mute.gameObject.SetActive(p.on); r.home.gameObject.SetActive(p.on); r.mute.label.text = p.muted ? "Unmute" : "Mute";
            }
            for (int i = 0; i < _bars.Count; i++)
            {
                float v = any && !paused ? Mathf.PerlinNoise(i * 0.4f, Time.time * 3.5f) * 44f : 4f;
                _bars[i].sizeDelta = new Vector2(7, Mathf.Lerp(_bars[i].sizeDelta.y, 5f + v, Ui.Damp(12f)));
            }
        }
    }
}
