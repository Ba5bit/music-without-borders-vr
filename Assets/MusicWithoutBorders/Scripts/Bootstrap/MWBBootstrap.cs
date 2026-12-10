// Step 1 of the setup. This assembly has no package dependencies, so it compiles in a fresh project
// and installs the XR packages that the rest of the scripts need (they only compile once these exist).
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace MusicWithoutBorders
{
    [InitializeOnLoad]
    public static class MWBBootstrap
    {
        // No versions on purpose: Package Manager picks the release that matches your Unity 6 editor.
        public static readonly string[] RequiredPackages =
        {
            "com.unity.render-pipelines.universal",
            "com.unity.inputsystem",
            "com.unity.xr.management",
            "com.unity.xr.openxr",
            "com.unity.xr.interaction.toolkit",
        };

        static AddAndRemoveRequest _request;

        static MWBBootstrap()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool("mwb_bootstrap_asked", false)) return;
                SessionState.SetBool("mwb_bootstrap_asked", true);
                var missing = MissingPackages();
                if (missing.Length == 0) return;
                if (EditorUtility.DisplayDialog("Music Without Borders setup",
                        "This project needs these packages:\n\n" + string.Join("\n", missing) +
                        "\n\nInstall them now? (Unity may ask to restart for the new Input System: answer Yes.)",
                        "Install", "Later"))
                    InstallPackages();
            };
        }

        public static string[] MissingPackages()
        {
            var manifest = File.ReadAllText(Path.Combine("Packages", "manifest.json"));
            return RequiredPackages.Where(p => !manifest.Contains("\"" + p + "\"")).ToArray();
        }

        [MenuItem("Music Without Borders/1. Install XR packages", priority = 1)]
        public static void InstallPackages()
        {
            var missing = MissingPackages();
            if (missing.Length == 0)
            {
                Debug.Log("[MWB] All XR packages are already installed. Next: menu Music Without Borders > 2.");
                return;
            }
            Debug.Log("[MWB] Installing: " + string.Join(", ", missing));
            _request = Client.AddAndRemove(missing, null);
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (_request == null || !_request.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (_request.Status == StatusCode.Success)
                Debug.Log("[MWB] Packages installed. After Unity recompiles, run Music Without Borders > 2. Import XR Starter Assets.");
            else
                Debug.LogError("[MWB] Package install failed: " + _request.Error?.message);
            _request = null;
        }
    }
}
