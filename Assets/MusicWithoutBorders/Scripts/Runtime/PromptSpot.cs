using System.Collections.Generic;
using UnityEngine;

namespace MusicWithoutBorders
{
    /// <summary>A place that is not an exhibit but still wants a button prompt: a stage pad, the stage console, a story screen.</summary>
    public class PromptSpot : MonoBehaviour
    {
        public static readonly List<PromptSpot> All = new List<PromptSpot>();
        public float range = 2.2f;
        public Color accent = new Color(1f, 0.79f, 0.42f);
        [Tooltip("\"TRIGGER|press\" : button (TRIGGER, GRIP, LOOK, LIST or empty), then what it does")]
        public string[] lines = new string[0];
        [Tooltip("Stage pad this belongs to; the prompt goes away once its instrument is there")]
        public PadSocket pad;
        [Tooltip("Metres below this object at which the prompt floats")] public float drop;
        List<(string, string)> _items;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public List<(string, string)> Items()
        {
            if (pad && pad.hasSelection) return null;
            if (_items == null)
            {
                _items = new List<(string, string)>();
                foreach (var l in lines) { int i = l.IndexOf('|'); _items.Add(i < 0 ? ("", l) : (l.Substring(0, i), l.Substring(i + 1))); }
            }
            return _items;
        }
    }
}
