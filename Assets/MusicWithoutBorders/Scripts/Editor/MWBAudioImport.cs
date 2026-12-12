using UnityEditor;
using UnityEngine;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>
    /// Import settings for the clips cut from the Sonic Pi take (Resources/Sounds): mono Vorbis everywhere;
    /// short notes are decompressed on load so they start instantly, the 30-50 s performances stream,
    /// and the stage stems stay compressed in memory so the three loops start on the same DSP tick.
    /// </summary>
    public class MWBAudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Sounds/")) return;
            var imp = (AudioImporter)assetImporter;
            imp.forceToMono = true;
            imp.loadInBackground = false;
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            if (path.Contains("/Stems/")) { s.loadType = AudioClipLoadType.CompressedInMemory; s.quality = 0.7f; }
            else if (path.EndsWith("/perf.wav")) { s.loadType = AudioClipLoadType.Streaming; s.quality = 0.6f; }
            else { s.loadType = AudioClipLoadType.DecompressOnLoad; s.quality = 0.7f; }
            s.preloadAudioData = !path.EndsWith("/perf.wav");
            imp.defaultSampleSettings = s;
        }
    }
}
