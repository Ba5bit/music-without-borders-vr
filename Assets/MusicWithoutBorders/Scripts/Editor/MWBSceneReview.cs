using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MusicWithoutBorders.EditorTools
{
    public static class MWBSceneReview
    {
        [MenuItem("Music Without Borders/Review/Capture room views %#F8")]
        public static void Capture()
        {
            const string dir = "Temp/MWB_SceneReview";
            Directory.CreateDirectory(dir);
            var go = new GameObject("Review Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 70;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.025f, 0.03f);
            cam.allowHDR = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var rt = new RenderTexture(1280, 800, 24);
            cam.targetTexture = rt;
            var previous = RenderTexture.active;
            try
            {
                Shot(cam, rt, dir, "Kazakhstan", new Vector3(-10.7f, 1.6f, 0.3f), new Vector3(-15.1f, 1.05f, 0), 64);
                Shot(cam, rt, dir, "Korea", new Vector3(0.2f, 1.65f, 10.3f), new Vector3(0, 1.1f, 15.2f), 64);
                Shot(cam, rt, dir, "Vietnam", new Vector3(10.3f, 1.65f, -0.2f), new Vector3(15.2f, 1f, 0), 64);
                Shot(cam, rt, dir, "Stage", new Vector3(0, 2.05f, -3.3f), new Vector3(0, 0.85f, 0.55f), 50.2f);
                // Room junctions: from inside each room looking back at its door, and from outside.
                Shot(cam, rt, dir, "Seam_KZ_in", new Vector3(-12.2f, 1.6f, 0.9f), new Vector3(-9.4f, 1.9f, 0), 80);
                Shot(cam, rt, dir, "Seam_KZ_corr", new Vector3(-7.3f, 1.6f, 0.6f), new Vector3(-10.5f, 1.8f, -0.3f), 80);
                Shot(cam, rt, dir, "Seam_KR_in", new Vector3(0.9f, 1.6f, 11.8f), new Vector3(0, 1.9f, 9.0f), 80);
                Shot(cam, rt, dir, "Seam_VN_in", new Vector3(11.8f, 1.6f, -0.9f), new Vector3(9.0f, 1.9f, 0), 80);
                Shot(cam, rt, dir, "Seam_Foyer_in", new Vector3(0.9f, 1.6f, -11.0f), new Vector3(0, 1.9f, -9.0f), 80);
                cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
                Shot(cam, rt, dir, "Seam_KZ_out", new Vector3(-7.0f, 6.5f, -6.5f), new Vector3(-9.6f, 1.8f, 0), 55);
                Shot(cam, rt, dir, "Seam_KR_out", new Vector3(5.5f, 6.5f, 6.0f), new Vector3(0, 2f, 9.2f), 55);
                cam.backgroundColor = new Color(0.025f, 0.025f, 0.03f);
                // Same camera as Blender's CAM_Overview (Blender x,y,z -> Unity x,z,y), roofs hidden like the Blender render.
                var hidden = new System.Collections.Generic.List<Renderer>();
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                    foreach (var r in root.GetComponentsInChildren<Renderer>())
                        if (r.enabled && (r.name.Contains("Ceil") || r.name == "KZ_Dome" || r.name.Contains("Roof") || r.name.Contains("Rafter")))
                        { r.enabled = false; hidden.Add(r); }
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
                try { Shot(cam, rt, dir, "Overview", new Vector3(15, 27, -21), new Vector3(0, -1.5f, 1.0f), 42.4f); }
                finally { foreach (var r in hidden) r.enabled = true; }
                var report = new StringBuilder();
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                        report.AppendLine(r.name + " | enabled=" + r.enabled + " | " + r.bounds + " | " + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "MISSING")));
                File.WriteAllText(dir + "/geometry.txt", report.ToString());
                Debug.Log("[MWB] Room review images saved to " + dir);
            }
            finally
            {
                RenderTexture.active = previous;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(go);
            }
        }

        static void Shot(Camera cam, RenderTexture rt, string dir, string name, Vector3 position, Vector3 target, float fov)
        {
            cam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            cam.fieldOfView = fov;
            cam.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(dir + "/" + name + ".png", image.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(image); }
        }
    }
}
