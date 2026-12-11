using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MusicWithoutBorders.EditorTools
{
    public static class MWBDiagnostics
    {
        [MenuItem("Music Without Borders/6. Validate Museum")]
        public static void ValidateMuseum()
        {
            var report = new StringBuilder();
            report.AppendLine("Scene: " + SceneManager.GetActiveScene().path);
            report.AppendLine("Pipeline: " + GraphicsSettings.currentRenderPipeline);
            int missing = 0;
            int missingMaterials = 0, missingMeshes = 0, incompatibleShaders = 0;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var r in renderers)
                {
                    if (!r.GetComponent<MeshFilter>() || !r.GetComponent<MeshFilter>().sharedMesh) missingMeshes++;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m) { missingMaterials++; continue; }
                        if (!m.shader || !m.shader.name.StartsWith("Universal Render Pipeline/")) incompatibleShaders++;
                    }
                }
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    report.AppendLine(root.name + " bounds: " + bounds);
                }
            }
            report.AppendLine("Missing scripts: " + missing);
            report.AppendLine("Missing mesh materials: " + missingMaterials);
            report.AppendLine("Missing meshes: " + missingMeshes);
            report.AppendLine("Non-URP mesh shaders: " + incompatibleShaders);
            report.AppendLine("Hero instruments: " + Object.FindObjectsByType<HeroInstrument>(FindObjectsSortMode.None).Length);
            report.AppendLine("Stage sockets: " + Object.FindObjectsByType<PadSocket>(FindObjectsSortMode.None).Length);
            report.AppendLine("Hand touchers: " + Object.FindObjectsByType<HandToucher>(FindObjectsSortMode.None).Length);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/MusicWithoutBorders/Models" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                report.AppendLine("MODEL " + path);
                foreach (var mat in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                    report.AppendLine("  " + mat.name + " | " + (mat.shader ? mat.shader.name : "MISSING SHADER") +
                        " | texture: " + (mat.mainTexture ? AssetDatabase.GetAssetPath(mat.mainTexture) : "none") +
                        " | color: " + mat.color);
            }
            Directory.CreateDirectory("Temp/MWB_Diagnostics");
            File.WriteAllText("Temp/MWB_Diagnostics/audit.txt", report.ToString());
            Debug.Log("[MWB] Validation complete. Missing scripts: " + missing + ", missing materials: " + missingMaterials +
                ", missing meshes: " + missingMeshes + ", incompatible shaders: " + incompatibleShaders + ". Report: Temp/MWB_Diagnostics/audit.txt");
        }
    }
}
