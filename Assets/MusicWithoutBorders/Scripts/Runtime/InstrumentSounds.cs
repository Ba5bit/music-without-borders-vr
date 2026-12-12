using System.Collections.Generic;
using UnityEngine;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Each instrument's own notes (its country's scale, from the Sonic Pi sound scripts) and the recorded clips
    /// in Resources/Sounds/&lt;exhibit&gt;/: perf, note0, note1, ... and Resources/Sounds/Stems/&lt;role&gt;.
    /// Made by Tools/SonicPi (render_all.rb, then cut_take.py). Missing clips fall back to ProceduralAudio.
    /// Kazakhstan D F G A C, Korea C D E G A, Vietnam D E G A B. The Divine Bell keeps its synthesised sound.
    /// </summary>
    public static class InstrumentSounds
    {
        public class Set
        {
            public string[] names;
            public float[] hz;
        }

        static Set Midi(string names, params int[] midi)
        {
            var hz = new float[midi.Length];
            for (int i = 0; i < midi.Length; i++) hz[i] = 440f * Mathf.Pow(2f, (midi[i] - 69) / 12f);
            return new Set { names = names.Split(' '), hz = hz };
        }

        static readonly Dictionary<string, Set> Sets = new Dictionary<string, Set>
        {
            { "KZ_Dombra",      Midi("D F G A C D'", 50, 53, 55, 57, 60, 62) },
            { "KZ_Kobyz",       Midi("D F G A C D'", 50, 53, 55, 57, 60, 62) },   // real notes, low like the recording
            { "KZ_Sybyzgy",     Midi("D F G A C D'", 74, 77, 79, 81, 84, 86) },   // real notes, an octave up like the recording
            { "KR_Eunggo",      new Set { names = new[] { "Loud", "Soft" }, hz = new[] { 98f, 147f } } },
            { "KR_Geomungo",    Midi("C D E G A C'", 48, 50, 52, 55, 57, 60) },   // real notes
            { "KR_Haegeum",     Midi("C D E G A C'", 72, 74, 76, 79, 81, 84) },
            { "VN_DanBau",      Midi("D E G A B D'", 62, 64, 67, 69, 71, 74) },
            { "VN_DanTranh",    Midi("D E G A B D'", 62, 64, 67, 69, 71, 74) },
            { "VN_DanNguyet",   Midi("D E G A B D'", 62, 64, 67, 69, 71, 74) },
            { "VN_DanNhi",      Midi("D E G A B D'", 62, 64, 67, 69, 71, 74) },
            { "KR_Bell",        new Set { names = new[] { "Bell" }, hz = new[] { 65.41f } } },   // recorded temple bell
            { "VN_DongSonDrum", new Set { names = new[] { "Centre", "Edge" }, hz = new[] { 82.41f, 220f } } },
        };

        /// <summary>The exhibit's root object name without "(Clone)", as in the scene (KZ_Dombra, VN_DanBau...).</summary>
        public static string Key(GameObject go)
        {
            var n = go.name; int i = n.IndexOf('(');
            return (i > 0 ? n.Substring(0, i) : n).Trim();
        }

        public static Set For(string key) => key != null && Sets.TryGetValue(key, out var s) ? s : null;

        public static AudioClip Clip(string key, string clip) => Resources.Load<AudioClip>("Sounds/" + key + "/" + clip);

        public static AudioClip Stem(string role) => Resources.Load<AudioClip>("Sounds/Stems/" + role);
    }
}
