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
                // Every exhibit from where a visitor would stand.
                foreach (var ex in new[] { "KZ_Dombra", "KZ_Kobyz", "KZ_Sybyzgy", "KZ_KorkytAta", "KR_Eunggo", "KR_Geomungo", "KR_Haegeum", "KR_Bell",
                                           "VN_DanBau", "VN_DanTranh", "VN_DanNguyet", "VN_DanNhi", "VN_DongSonDrum" })
                {
                    var t = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == ex);
                    if (!t) continue;
                    var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var v = MWBSeams.VisitorDir(new Vector3(b.center.x, 0, b.center.z), ex);
                    float dist = Mathf.Max(1.6f, b.extents.magnitude * 2.2f);
                    Shot(cam, rt, dir, "Ex_" + ex, b.center + v * dist + Vector3.up * (1.5f - b.center.y), b.center, 60);
                }
                // Room junctions: from inside each room looking back at its door, and from outside.
                Shot(cam, rt, dir, "Seam_KZ_in", new Vector3(-12.2f, 1.6f, 0.9f), new Vector3(-9.4f, 1.9f, 0), 80);
                Shot(cam, rt, dir, "Seam_KZ_corr", new Vector3(-7.3f, 1.6f, 0.6f), new Vector3(-10.5f, 1.8f, -0.3f), 80);
                Shot(cam, rt, dir, "Seam_KR_in", new Vector3(0.9f, 1.6f, 11.8f), new Vector3(0, 1.9f, 9.0f), 80);
                Shot(cam, rt, dir, "Seam_VN_in", new Vector3(11.8f, 1.6f, -0.9f), new Vector3(9.0f, 1.9f, 0), 80);
                Shot(cam, rt, dir, "Seam_Foyer_in", new Vector3(0.9f, 1.6f, -11.0f), new Vector3(0, 1.9f, -9.0f), 80);
                cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
                Shot(cam, rt, dir, "Hall_arches_NE", new Vector3(-2.5f, 1.6f, -2.5f), new Vector3(4.9f, 3.6f, 4.9f), 80);
                Shot(cam, rt, dir, "Hall_arch_W", new Vector3(2.0f, 1.6f, 0.5f), new Vector3(-7f, 3.4f, 0), 70);
                Shot(cam, rt, dir, "Yurt_door_floor", new Vector3(-8.0f, 1.7f, 1.0f), new Vector3(-10.2f, 0f, -0.2f), 70);
                Shot(cam, rt, dir, "Panel_close", new Vector3(-12.6f, 1.5f, -1.2f), new Vector3(-13.4f, 1.2f, -2.0f), 60);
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

        [MenuItem("Music Without Borders/Review/Capture instrument close-ups")]
        public static void Closeups()
        {
            const string dir = "Temp/MWB_SceneReview/close";
            Directory.CreateDirectory(dir);
            var go = new GameObject("Review Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.enabled = false; cam.nearClipPlane = 0.01f; cam.farClipPlane = 30;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.4f, 0.45f, 0.5f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var rt = new RenderTexture(640, 640, 24); cam.targetTexture = rt;
            var info = new StringBuilder();
            var all = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (var name in new[] { "KZ_Dombra_Model", "KZ_Kobyz_Model", "KR_Haegeum_Model", "KR_Geomungo_Model", "VN_DanNhi_Model", "VN_DanNguyet_Model", "VN_DanBau_Model", "VN_DanTranh_Model" })
            {
                var t = all.FirstOrDefault(x => x.name == name);
                if (!t) continue;
                var mfs = t.GetComponentsInChildren<MeshFilter>(true);
                // bounds in the model's own space
                Bounds lb = new Bounds(); bool first = true;
                foreach (var mf in mfs)
                {
                    if (!mf.sharedMesh) continue;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        var p = t.InverseTransformPoint(mf.transform.TransformPoint(v));
                        if (first) { lb = new Bounds(p, Vector3.zero); first = false; } else lb.Encapsulate(p);
                    }
                }
                var c = t.TransformPoint(lb.center);
                float r = t.TransformVector(lb.extents).magnitude * 1.4f;
                info.AppendLine(name + " localBounds=" + lb + " lossyScale=" + t.lossyScale + " rot=" + t.rotation.eulerAngles + " worldCentre=" + c + " right=" + t.right + " up=" + t.up + " fwd=" + t.forward);
                foreach (var (tag, axis) in new[] { ("pz", Vector3.forward), ("nz", Vector3.back), ("px", Vector3.right), ("py", Vector3.up) })
                {
                    var d = t.TransformDirection(axis).normalized;
                    var up = Mathf.Abs(Vector3.Dot(d, Vector3.up)) > 0.9f ? t.forward : Vector3.up;
                    cam.transform.SetPositionAndRotation(c + d * r * 1.6f, Quaternion.LookRotation(-d, up));
                    cam.fieldOfView = 50;
                    cam.Render();
                    RenderTexture.active = rt;
                    var img = new Texture2D(640, 640, TextureFormat.RGB24, false);
                    img.ReadPixels(new Rect(0, 0, 640, 640), 0, 0); img.Apply();
                    File.WriteAllBytes(dir + "/" + name + "_" + tag + ".png", img.EncodeToPNG());
                    Object.DestroyImmediate(img);
                }
            }
            File.WriteAllText(dir + "/info.txt", info.ToString());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
            Debug.Log("[MWB] Close-ups saved to " + dir);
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
