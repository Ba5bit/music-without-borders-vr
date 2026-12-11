using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>
    /// A light colour grade so the museum looks less flat: a bit more contrast and colour, soft bloom on lamps and pad rings,
    /// and a gentle vignette. Kept cheap for Quest (no SSAO, no depth of field).
    /// </summary>
    public static class MWBAtmosphere
    {
        public static void Apply()
        {
            System.IO.Directory.CreateDirectory(MWBBlenderLook.Dir);
            var path = MWBBlenderLook.Dir + "/MWB_Look.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }

            var ca = Get<ColorAdjustments>(profile);
            ca.postExposure.Override(0.15f);
            ca.contrast.Override(14f);
            ca.saturation.Override(12f);
            ca.colorFilter.Override(new Color(1f, 0.97f, 0.93f));

            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(false);

            var vig = Get<Vignette>(profile);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.45f);

            var tone = Get<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = GameObject.Find("MWB_PostFX") ?? new GameObject("MWB_PostFX");
            var vol = go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1;
            vol.sharedProfile = profile;

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                EditorUtility.SetDirty(data);
            }
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (p.TryGet<T>(out var c)) return c;
            c = p.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
    }
}
