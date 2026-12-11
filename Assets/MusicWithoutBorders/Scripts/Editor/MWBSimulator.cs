using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>Play mode without a headset: turns XRI's XR Interaction Simulator on or off (keyboard + mouse drive the rig and controllers).</summary>
    public static class MWBSimulator
    {
        const string Xri = "com.unity.xr.interaction.toolkit";
        const string SettingsPath = "Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset";

        [MenuItem("Music Without Borders/7. Play without a headset (simulator on-off)", priority = 7)]
        public static void Toggle()
        {
            var prefab = FindPrefab();
            if (prefab == null)
            {
                var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + Xri);
                var sample = Sample.FindByPackage(Xri, info != null ? info.version : null).FirstOrDefault(s => s.displayName == "XR Interaction Simulator");
                if (string.IsNullOrEmpty(sample.displayName))
                {
                    EditorUtility.DisplayDialog("Music Without Borders", "Couldn't find the XRI 'XR Interaction Simulator' sample. Import it from Window > Package Manager > XR Interaction Toolkit > Samples, then run this again.", "OK");
                    return;
                }
                sample.Import(Sample.ImportOptions.OverridePreviousImports);
                AssetDatabase.Refresh();
                prefab = FindPrefab();
                if (prefab == null)
                {
                    Debug.Log("[MWB] Imported the XR Interaction Simulator sample. Run '7. Play without a headset' once more to switch it on.");
                    return;
                }
            }
            var settings = AssetDatabase.LoadMainAssetAtPath(SettingsPath);
            if (settings == null)
            {
                EditorUtility.DisplayDialog("Music Without Borders", "XRI simulator settings not found. Open Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit once, then run this again.", "OK");
                return;
            }
            var so = new SerializedObject(settings);
            var on = so.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab");
            bool enable = !on.boolValue;
            on.boolValue = enable;
            so.FindProperty("m_AutomaticallyInstantiateInEditorOnly").boolValue = true;
            so.FindProperty("m_UseClassic").boolValue = false;
            so.FindProperty("m_SimulatorPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log(enable
                ? "[MWB] Simulator ON: press Play. WASD move, hold right mouse to look, Q/E down/up. The on-screen panel lists the controller keys (grab, trigger, teleport). Turn it OFF before testing with Quest Link."
                : "[MWB] Simulator OFF: Play uses the headset (Quest Link) again.");
        }

        static GameObject FindPrefab() =>
            AssetDatabase.FindAssets("XR Interaction Simulator t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.StartsWith("Assets/") && System.IO.Path.GetFileNameWithoutExtension(p) == "XR Interaction Simulator")
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .FirstOrDefault();
    }
}
