using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#if MWB_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

namespace MusicWithoutBorders
{
    /// <summary>
    /// The game layer, on the XR Origin: opening fade, first-steps tips, floating messages, and (as sibling components it adds)
    /// the to-do list, the button prompts and playing instruments by pointing at them.
    /// </summary>
    public class MuseumGame : MonoBehaviour
    {
        public static MuseumGame Instance { get; private set; }

        /// <summary>True when the museum is driven by keyboard and mouse (XR Interaction Simulator) instead of a headset.</summary>
        public static bool Desktop { get; private set; }

        public static event Action<ExhibitInfo> CardOpened;
        public static event Action<string> StoryFinished;
        public static event Action<string, bool> PadChanged;
        public static void RaiseCard(ExhibitInfo e) => CardOpened?.Invoke(e);
        public static void RaiseStory(string country) => StoryFinished?.Invoke(country);
        public static void RaisePad(string pad, bool on) => PadChanged?.Invoke(pad, on);

        /// <summary>What to press, in the words of the device in use.</summary>
        public static string Key(string button)
        {
            switch (button)
            {
                case "TRIGGER": return Desktop ? "LEFT CLICK" : "TRIGGER";
                case "GRIP": return Desktop ? "G" : "GRIP";
                case "LIST": return Desktop ? "B" : "LEFT Y";
                case "MOVE": return Desktop ? "W A S D" : "RIGHT STICK";
                default: return button;
            }
        }

        public static bool IsLeft(Transform t)
        {
            for (; t; t = t.parent) if (t.name.IndexOf("left", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        Transform _head;
        float _nextLook;
        Vector3 _start;

        // toast
        RectTransform _toast; CanvasGroup _toastGroup; Text _toastText; Image _toastDot; float _toastUntil, _toastK; bool _sticky;
        readonly Queue<(string text, Color c, float s)> _queue = new Queue<(string, Color, float)>();
        Vector3 _hudDir;

        void Awake()
        {
            Instance = this; Desktop = false;
            gameObject.AddComponent<MuseumQuest>();
            gameObject.AddComponent<InstrumentPlayer>();
            gameObject.AddComponent<Prompts>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        IEnumerator Start()
        {
            while (!Camera.main) yield return null;
            _head = Camera.main.transform;
            BuildToast();
            StartCoroutine(Opening());
            yield return new WaitForSeconds(0.6f);
            _start = _head.position;
            yield return new WaitForSeconds(4.2f);
            bool Moved() => Vector3.Distance(Flat(_head.position), Flat(_start)) > 1.2f;
            if (!Moved())
            {
                Toast(Desktop ? "<b>W A S D</b>  walk    ·    hold the <b>right mouse button</b> to look around" : "Push the <b>right stick</b> forward, aim and let go to move", Ui.Gold, 60f);
                float until = Time.time + 60f;
                while (!Moved() && Time.time < until) yield return null;
                _toastUntil = 0;
                yield return new WaitForSeconds(0.8f);
            }
            Toast("Press <b>" + Key("LIST") + "</b> to see your to-do list", Ui.Gold, 6f);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Update()
        {
            if (Time.unscaledTime >= _nextLook && !Desktop)
            {
                _nextLook = Time.unscaledTime + 0.5f;
                var sim = FindFirstObjectByType<XRInteractionSimulator>();
                if (sim) { Desktop = true; SimulatorPanel(sim, false); ClickIsTrigger(sim); }
            }
#if MWB_INPUTSYSTEM
            if (Desktop && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                var sim = FindFirstObjectByType<XRInteractionSimulator>();
                if (sim) SimulatorPanel(sim, !_simPanel);
            }
            if (_sim) // keys and clicks go to the left hand while Shift is held, or while only the left hand is being moved
            {
                bool on = _shift.ReadIsPerformed() || (_sim.manipulatingLeftController && !_sim.manipulatingRightController);
                if (on != _leftOn) { _leftOn = on; _leftKeys.QueueManualState(on, on ? 1f : 0f); }
            }
#endif
        }

        /// <summary>The simulator turns a left click into a grip (pick up) unless it lands on a menu. Here it is always the trigger, so a
        /// click plays a note; G picks up.</summary>
        void ClickIsTrigger(XRInteractionSimulator sim)
        {
#if MWB_INPUTSYSTEM
            XRInputButtonReader Reader(string name, params string[] paths)
            {
                var r = new XRInputButtonReader(name, name + " Value", false, XRInputButtonReader.InputSourceMode.InputAction);
                foreach (var path in paths) { r.inputActionPerformed.AddBinding(path); r.inputActionValue.AddBinding(path); }
                return r;
            }
            sim.mouseClickInput = new XRInputButtonReader("Mouse Click", null, false, XRInputButtonReader.InputSourceMode.Unused);
            sim.triggerInput = Reader("Trigger", "<Keyboard>/t", "<Mouse>/leftButton");
            _shift = sim.leftDeviceActionsInput; _leftKeys = new XRInputButtonReader("Left Hand", null, false, XRInputButtonReader.InputSourceMode.ManualValue);
            sim.leftDeviceActionsInput = _leftKeys; _sim = sim;
#endif
        }

        XRInteractionSimulator _sim; XRInputButtonReader _shift, _leftKeys; bool _leftOn;

        bool _simPanel = true;
        /// <summary>The simulator's own help overlay covers the view; F1 brings it back.</summary>
        void SimulatorPanel(XRInteractionSimulator sim, bool show)
        {
            _simPanel = show;
            foreach (var c in sim.GetComponentsInChildren<Canvas>(true)) c.enabled = show;
        }

        // ------------------------------------------------------------------ opening
        IEnumerator Opening()
        {
            var rt = Ui.World("MWB_Opening", _head, 2400, 2000, 0.001f, false, 900);
            rt.localPosition = new Vector3(0, 0, 0.4f); rt.localRotation = Quaternion.identity;
            var black = Ui.Panel(rt, new Rect(0, 0, 2400, 2000), Color.black, 0);
            var title = Ui.Label(rt, "MUSIC WITHOUT BORDERS", 26, new Rect(800, 950, 800, 40), Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var sub = Ui.Label(rt, "Kazakhstan   ·   Korea   ·   Vietnam", 15, new Rect(800, 995, 800, 30), Ui.Paper, TextAnchor.MiddleCenter);
            Sfx.Play("open", 0.4f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f) { float k = Ui.Smooth(t); title.color = A(Ui.Gold, k); sub.color = A(Ui.Paper, k); yield return null; }
            yield return new WaitForSeconds(1.2f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
            {
                float k = Ui.Smooth(t); black.color = A(Color.black, 1 - k); title.color = A(Ui.Gold, 1 - k * 1.6f); sub.color = A(Ui.Paper, 1 - k * 1.6f); yield return null;
            }
            Destroy(rt.gameObject);
        }
        static Color A(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        // ------------------------------------------------------------------ messages
        /// <summary>A short message low in the view; several queue up.</summary>
        public static void Toast(string text, Color c, float seconds = 3.5f) { if (Instance) Instance._queue.Enqueue((text, c, seconds)); }

        void BuildToast()
        {
            _toast = Ui.World("MWB_Toast", null, 620, 58, 0.001f, false, 300);
            Ui.Panel(_toast, new Rect(0, 0, 620, 58), Ui.Ink, 28);
            _toastDot = Ui.Picture(_toast, new Rect(22, 23, 12, 12), Ui.Circle, Ui.Gold);
            _toastText = Ui.Label(_toast, "", 22, new Rect(46, 0, 558, 58), Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Normal, true);
            _toastGroup = _toast.GetComponent<CanvasGroup>(); _toastGroup.alpha = 0;
        }

        void LateUpdate()
        {
            if (!_toast || !_head) return;
            bool showing = Time.time < _toastUntil;
            if (!showing && _toastK <= 0.01f && _queue.Count > 0)
            {
                var m = _queue.Dequeue(); _toastText.text = m.text; _toastDot.color = m.c; _toastUntil = Time.time + m.s; showing = true;
                _hudDir = Vector3.ProjectOnPlane(_head.forward, Vector3.up).normalized;
            }
            _toastK = Mathf.MoveTowards(_toastK, showing ? 1 : 0, Time.deltaTime * 3.5f);
            _toastGroup.alpha = Ui.Smooth(_toastK);
            _toast.gameObject.SetActive(_toastK > 0f);
            if (_toastK <= 0f) return;
            var f = Vector3.ProjectOnPlane(_head.forward, Vector3.up); if (f.sqrMagnitude < 0.01f) f = _hudDir;
            _hudDir = Vector3.Slerp(_hudDir, f.normalized, Ui.Damp(4f));
            var pos = _head.position + _hudDir * 1.0f + Vector3.down * (0.44f + 0.04f * (1 - Ui.OutCubic(_toastK)));
            _toast.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - _head.position, Vector3.up));
        }

        // ------------------------------------------------------------------ input
        bool _yWas;
        /// <summary>True on the frame the to-do list button (left Y, or B on the keyboard) goes down.</summary>
        public bool ListPressed()
        {
#if MWB_INPUTSYSTEM
            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame && Desktop) return true;
#endif
            bool y = false;
            var dev = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (dev.isValid) dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out y);
            bool down = y && !_yWas; _yWas = y;
            return down;
        }

        // ------------------------------------------------------------------ little celebrations
        /// <summary>A coloured letter or symbol that pops up and drifts away.</summary>
        public static void Pop(Vector3 at, string text, Color c, float size = 1f) { if (Instance) Instance.StartCoroutine(Instance.PopCo(at, text, c, size)); }

        IEnumerator PopCo(Vector3 at, string text, Color c, float size)
        {
            var rt = Ui.World("Pop", null, 200, 200, 0.0011f * size, false, 250);
            var glow = Ui.Picture(rt, new Rect(0, 0, 200, 200), Ui.Glow, A(c, 0.8f));
            var ring = Ui.Picture(rt, new Rect(50, 50, 100, 100), Ui.Ring, c);
            var note = Ui.Picture(rt, new Rect(112, 40, 46, 46), Ui.Icon("note"), Color.white);
            var t = Ui.Label(rt, text, 62, new Rect(0, 0, 200, 200), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            var g = rt.GetComponent<CanvasGroup>();
            var side = UnityEngine.Random.insideUnitSphere * 0.12f; side.y = 0; float spin = UnityEngine.Random.Range(-25f, 25f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.1f)
            {
                var pos = at + Vector3.up * (0.34f * Ui.OutCubic(k)) + side * k;
                rt.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - _head.position, Vector3.up));
                rt.localScale = Vector3.one * (0.0011f * size * Mathf.Lerp(0.5f, 1f, Ui.OutBack(k * 4f)));
                ring.rectTransform.localScale = Vector3.one * (1f + 1.2f * Ui.OutCubic(k)); ring.color = A(c, 1 - k * 1.6f); glow.color = A(c, 0.8f * (1 - k));
                note.rectTransform.localRotation = Quaternion.Euler(0, 0, spin * k); note.rectTransform.anchoredPosition = new Vector2(135 + 30 * k, -63 + 50 * k);
                g.alpha = 1f - Ui.Smooth((k - 0.55f) / 0.45f);
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        /// <summary>Confetti: paper squares and notes thrown up around a point.</summary>
        public static void Confetti(Vector3 at, int count = 70, params Color[] cols) { if (Instance) Instance.StartCoroutine(Instance.ConfettiCo(at, count, cols)); }

        IEnumerator ConfettiCo(Vector3 at, int count, Color[] cols)
        {
            if (cols == null || cols.Length == 0) cols = new[] { Ui.Accent("KZ"), Ui.Accent("KR"), Ui.Accent("VN"), Ui.Gold };
            var root = Ui.World("Confetti", null, 10, 10, 0.001f, false, 260); root.position = at;
            var bits = new RectTransform[count]; var vel = new Vector3[count]; var axis = new Vector3[count]; var img = new Image[count];
            for (int i = 0; i < count; i++)
            {
                img[i] = Ui.Picture(root, new Rect(0, 0, 1, 1), i % 4 == 0 ? Ui.Icon("note") : null, cols[i % cols.Length]);
                bits[i] = img[i].rectTransform; bits[i].sizeDelta = i % 4 == 0 ? new Vector2(70, 70) : new Vector2(UnityEngine.Random.Range(18, 36), UnityEngine.Random.Range(10, 22));
                bits[i].position = at; var r = UnityEngine.Random.insideUnitSphere; vel[i] = new Vector3(r.x * 1.8f, UnityEngine.Random.Range(1.8f, 4.2f), r.z * 1.8f); axis[i] = UnityEngine.Random.insideUnitSphere * 420f;
            }
            for (float t = 0; t < 3.6f; t += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    vel[i] += Vector3.down * (2.6f * Time.deltaTime); vel[i] *= 1f - 0.9f * Time.deltaTime;
                    bits[i].position += vel[i] * Time.deltaTime; bits[i].Rotate(axis[i] * Time.deltaTime);
                    img[i].color = A(img[i].color, 3.6f - t);
                }
                yield return null;
            }
            Destroy(root.gameObject);
        }
    }
}
