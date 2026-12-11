using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MusicWithoutBorders;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>
    /// The museum's light: everything that never changes is baked (soft shadows, light bouncing off walls, glowing lamps),
    /// instruments are lit by light probes, and one realtime spotlight per exhibit fades up when a visitor comes close.
    /// </summary>
    public static class MWBLighting
    {
        static readonly Color Warm = new Color(1f, 0.80f, 0.58f), Soft = new Color(1f, 0.89f, 0.74f), Moon = new Color(0.50f, 0.62f, 1f);
        static Transform _holder;
        const float Brightness = 2.3f; // all baked lights

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Polar(float r, float deg, float y = 0) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * r, y, Mathf.Sin(deg * Mathf.Deg2Rad) * r);

        public static void Setup(IDictionary<string, GameObject> roots)
        {
            PipelineSettings();
            var keep = new[] { "Pad_" };
            foreach (var room in roots.Values)
            {
                // the block-out lights are replaced by the rig below (the stage pad spots stay)
                foreach (var l in room.GetComponentsInChildren<Light>(true))
                    if (!keep.Any(k => l.name.Contains(k))) { l.enabled = false; l.lightmapBakeType = LightmapBakeType.Baked; }
                StaticFlags(room.transform);
            }

            _holder = new GameObject("MWB_Lights").transform;
            Hall(); Foyer(); Kazakhstan(); Korea(); Vietnam();
            ExhibitSpots(roots);
            Probes();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.19f, 0.21f);
            RenderSettings.ambientEquatorColor = new Color(0.17f, 0.15f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.085f, 0.07f);
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 1f;
        }

        // ------------------------------------------------------------------ lights
        static void Hall()
        {
            for (int k = 0; k < 12; k++) Spot("Hall_Cove" + k, Polar(6.3f, k * 30 + 15, 4.75f), Polar(4.4f, k * 30 + 15, 6.0f), Warm, 4.5f, 110f, 6f);
            Area("Hall_Moon", V(0, 6.3f, 0), Vector3.down, 2.2f, 2.2f, Moon, 14f);
            for (int k = 0; k < 8; k++) // pools of light between the stage and the walls
                Spot("Hall_Down" + k, Polar(5.0f, k * 45f, 5.5f), Polar(5.0f, k * 45f, 0), Warm, 26f, 62f, 8f);
            for (int q = 0; q < 4; q++)
            {
                var d = Polar(1, q * 90 + 45);
                Spot("Hall_Poster" + q, d * 5.1f + V(0, 4.9f, 0), d * 6.95f + V(0, 2.3f, 0), Soft, 5f, 48f, 6f);
                foreach (float off in new[] { 27f, 63f }) { var a = q * 90f + off; Point("Hall_Sconce" + q + off, Polar(6.45f, a, 2.5f), Warm, 1.5f, 4.5f); }
            }
            for (int k = 0; k < 4; k++) Spot("Stage_Key" + k, Polar(2.1f, k * 90 + 45, 4.15f), Polar(0.5f, k * 90 + 45, 0.35f), Soft, 13f, 56f, 7f);
            Area("Corridor_N", V(0, 3.25f, 8.2f), Vector3.down, 1.6f, 1.2f, Soft, 2.6f);
            Area("Corridor_S", V(0, 3.25f, -8.2f), Vector3.down, 1.6f, 1.2f, Soft, 2.6f);
            Area("Corridor_E", V(8.2f, 3.25f, 0), Vector3.down, 1.2f, 1.6f, Soft, 2.6f);
            Area("Corridor_W", V(-8.3f, 3.25f, 0), Vector3.down, 1.2f, 1.6f, Soft, 2.6f);
        }

        static void Foyer()
        {
            Area("Foyer_Ceil", V(0, 3.3f, -11.7f), Vector3.down, 3.4f, 2.6f, Soft, 1.6f);
            Spot("Foyer_Title", V(-1.1f, 3.4f, -11.7f), V(-2.9f, 1.9f, -11.7f), Soft, 7f, 95f, 6f);
            Spot("Foyer_Map", V(0, 3.4f, -12.4f), V(0, 2.1f, -14.1f), Soft, 11f, 80f, 6f);
            Spot("Foyer_Piano", V(0.9f, 3.4f, -11.35f), V(2.5f, 0.7f, -11.35f), Warm, 14f, 55f, 6f);
            Spot("Foyer_Gramophone", V(1.4f, 3.4f, -12.6f), V(2.4f, 1.0f, -13.4f), Warm, 14f, 45f, 6f);
            Spot("Foyer_Door", V(0, 3.4f, -10.1f), V(0, 0, -9.6f), Warm, 12f, 60f, 6f);
        }

        static void Kazakhstan()
        {
            var c = V(-13.7f, 0, 0);
            // sunlight through the shanyrak throws its lattice onto the rug
            Spot("KZ_Sun", V(-15.0f, 9.5f, -0.75f), V(-12.3f, 0, 0.9f), new Color(1f, 0.90f, 0.70f), 1600f, 14f, 16f, 0.04f);
            Area("KZ_Sky", c + V(0, 4.5f, 0), Vector3.down, 1.5f, 1.5f, new Color(0.9f, 0.94f, 1f), 5.5f);
            foreach (float a in new[] { 60f, 120f, 240f, 300f }) Point("KZ_Lamp" + a, c + Polar(2.75f, a, 2.35f), Warm, 4.2f, 7f);
            foreach (float a in new[] { 30f, 150f, 210f, 330f }) Point("KZ_Wall" + a, c + Polar(3.7f, a, 1.9f), Warm, 2.6f, 5f);
        }

        static void Korea()
        {
            foreach (var (x, z) in new[] { (-2.2f, 11.4f), (2.2f, 11.4f), (-2.2f, 15.8f), (2.2f, 15.8f) })
                Area("KR_Ceil" + x + z, V(x, 4.05f, z), Vector3.down, 1.6f, 1.6f, Soft, 3.2f);
            Area("KR_CeilWash", V(0, 2.9f, 13.7f), Vector3.up, 3f, 3f, Soft, 0.9f);
            Spot("KR_Bell_L", V(-1.6f, 4.0f, 14.4f), V(0, 1.3f, 16.4f), Warm, 34f, 42f, 8f);
            Spot("KR_Bell_R", V(1.9f, 4.0f, 14.2f), V(0.4f, 1.1f, 16.4f), Soft, 22f, 46f, 8f);
            foreach (int s in new[] { -1, 1 }) Spot("KR_Screen" + s, V(s * 1.4f, 4.0f, 16.9f), V(s * 1.2f, 1.2f, 17.7f), Warm, 8f, 70f, 6f);
        }

        static void Vietnam()
        {
            foreach (var (x, z) in new[] { (11.3f, -1.8f), (11.3f, 1.8f), (15.8f, -2.4f), (15.8f, 2.4f) })
                Area("VN_Ceil" + x + z, V(x, 3.95f, z), Vector3.down, 1.5f, 1.5f, Warm, 4.6f);
            Area("VN_CeilWash", V(13.7f, 2.9f, 0), Vector3.up, 4f, 3f, Warm, 2f);
            foreach (var (x, z, col) in new[] { (12.2f, 2.2f, new Color(1f, 0.45f, 0.25f)), (12.2f, -2.2f, new Color(1f, 0.65f, 0.3f)), (15.5f, 1.2f, new Color(0.75f, 0.45f, 1f)), (15.5f, -1.2f, new Color(1f, 0.45f, 0.6f)) })
                Point("VN_Lantern" + x + z, V(x, 2.75f, z), col, 3f, 5f);
            Spot("VN_DrumWall", V(15.4f, 4.0f, 0), V(17.9f, 2.0f, 0), Soft, 16f, 60f, 7f);
            Spot("VN_Pond", V(13.9f, 4.0f, -2.6f), V(13.9f, 0.2f, -3.9f), new Color(0.65f, 1f, 0.85f), 16f, 75f, 7f);
            Spot("VN_PondWall", V(13.9f, 3.9f, -3.0f), V(13.9f, 1.8f, -4.5f), Warm, 8f, 95f, 5f);
        }

        /// <summary>For every exhibit: a soft baked pool of light, and a realtime spotlight that ExhibitSpot fades up when someone is near.</summary>
        static void ExhibitSpots(IDictionary<string, GameObject> roots)
        {
            foreach (var room in roots.Values)
                foreach (var info in room.GetComponentsInChildren<ExhibitInfo>(true))
                {
                    var rs = info.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    if (info.name == "KR_Bell") { var body = info.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == "KR_Bell_Bell"); if (body) b = body.bounds; }
                    var dir = MWBSeams.VisitorDir(b.center, info.name);
                    bool big = b.size.y > 1.5f;
                    var top = b.center + dir * (big ? 2.0f : 1.15f); top.y = 3.75f;
                    float d = (top - b.center).magnitude, angle = Mathf.Clamp(2f * Mathf.Atan2(b.extents.magnitude + 0.2f, d) * Mathf.Rad2Deg, 24f, 60f);
                    Spot("Pool_" + info.name, top, b.center, Soft, 3.2f * d * d * 0.5f, angle + 10f, d + 3f);
                    var go = new GameObject("ExhibitSpot_" + info.name);
                    go.transform.SetParent(_holder, true); go.transform.position = top; go.transform.LookAt(b.center);
                    var l = go.AddComponent<Light>(); l.type = LightType.Spot; l.color = Soft; l.range = d + 2.5f; l.spotAngle = angle; l.innerSpotAngle = angle * 0.55f;
                    l.intensity = (info.name == "KZ_Dombra" ? 0.8f : 1.5f) * d * d; l.shadows = LightShadows.Soft; l.shadowStrength = 0.9f; l.lightmapBakeType = LightmapBakeType.Realtime; l.enabled = false;
                    var es = go.AddComponent<ExhibitSpot>(); es.target = b.center; es.full = l.intensity;
                }
        }

        static Light Make(string name, Vector3 p, LightType type, Color c, float intensity, float range)
        {
            var go = new GameObject("Baked_" + name); go.transform.SetParent(_holder, true); go.transform.position = p;
            var l = go.AddComponent<Light>(); l.type = type; l.color = c; l.intensity = intensity * Brightness; l.range = range;
            l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.bounceIntensity = 1.15f;
            return l;
        }
        static void Point(string name, Vector3 p, Color c, float i, float range) { var l = Make(name, p, LightType.Point, c, i, range); l.shadowRadius = 0.08f; }
        static void Spot(string name, Vector3 p, Vector3 target, Color c, float i, float angle, float range, float radius = 0.12f)
        {
            var l = Make(name, p, LightType.Spot, c, i, range); l.transform.LookAt(target); l.spotAngle = angle; l.innerSpotAngle = angle * 0.5f; l.shadowRadius = radius;
        }
        static void Area(string name, Vector3 p, Vector3 dir, float w, float h, Color c, float i)
        {
            var l = Make(name, p, LightType.Rectangle, c, i, 12f); l.transform.rotation = Quaternion.LookRotation(dir, Vector3.forward); l.areaSize = new Vector2(w, h);
        }

        // ------------------------------------------------------------------ probes
        static void Probes()
        {
            var pts = new List<Vector3>(); var ys = new[] { 0.35f, 1.15f, 2.1f, 3.2f };
            void Grid(float x0, float x1, float z0, float z1, float step, System.Func<float, float, bool> inside = null)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step));
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
                    { float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz); if (inside == null || inside(x, z)) foreach (var y in ys) pts.Add(V(x, y, z)); }
            }
            Grid(-6.5f, 6.5f, -6.5f, 6.5f, 1.3f, (x, z) => x * x + z * z < 6.6f * 6.6f);
            Grid(-17.7f, -9.7f, -4f, 4f, 0.9f, (x, z) => (x + 13.7f) * (x + 13.7f) + z * z < 4.1f * 4.1f);
            Grid(-4.1f, 4.1f, 9.6f, 17.4f, 1.1f);
            Grid(9.6f, 17.8f, -4.1f, 4.1f, 1.1f);
            Grid(-2.6f, 2.6f, -13.8f, -9.5f, 1.2f);
            foreach (int s in new[] { -1, 1 }) { Grid(s < 0 ? -9.1f : 7.1f, s < 0 ? -7.1f : 9.1f, -1.1f, 1.1f, 1.0f); Grid(-1.1f, 1.1f, s < 0 ? -9.1f : 7.1f, s < 0 ? -7.1f : 9.1f, 1.0f); }
            var go = new GameObject("MWB_LightProbes"); go.transform.SetParent(_holder, true);
            go.AddComponent<LightProbeGroup>().probePositions = pts.ToArray();

            Refl("Hall", V(0, 2.2f, -3.4f), V(0, 3.2f, 0), V(14f, 6.4f, 14f), 1);
            Refl("Foyer", V(0, 1.7f, -11.2f), V(0, 1.8f, -11.65f), V(5.8f, 3.6f, 4.9f), 2);
            Refl("Corridor_S", V(0, 1.7f, -8.2f), V(0, 1.7f, -8.2f), V(3f, 3.4f, 2.2f), 2);
            Refl("KZ", V(-12.2f, 1.7f, 0), V(-13.7f, 2.4f, 0), V(9f, 4.8f, 9f), 2);
            Refl("KR", V(0, 1.7f, 12f), V(0, 2.2f, 13.7f), V(9f, 4.4f, 9f), 2);
            Refl("VN", V(11.6f, 1.7f, 0), V(13.7f, 2.2f, 0), V(9f, 4.4f, 9f), 2);
        }

        static void Refl(string name, Vector3 eye, Vector3 centre, Vector3 size, int importance)
        {
            var go = new GameObject("Reflection_" + name); go.transform.SetParent(_holder, true); go.transform.position = eye;
            var p = go.AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Baked; p.boxProjection = true; p.size = size; p.center = centre - eye;
            p.resolution = 128; p.importance = importance; p.nearClipPlane = 0.1f; p.farClipPlane = 25f; p.hdr = true; p.blendDistance = 0.3f;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
        }

        // ------------------------------------------------------------------ what gets a lightmap
        static void StaticFlags(Transform room)
        {
            // big exhibits that never move are baked too; their moving parts (log, ropes) stay dynamic
            foreach (var name in new[] { "KR_Bell", "VN_DongSonDrum" })
            {
                var t = room.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name); if (!t) continue;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (r.name.Contains("Log") || r.name.Contains("Rope") || !mf || !mf.sharedMesh || mf.sharedMesh.uv2.Length == 0) continue;
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
                }
            }
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                // the dark outer shells and sky disc must not block the light that comes through them
                if (r.name.Contains("SeamShell") || r.name == "KZ_SkyDisc" || r.sharedMaterials.Any(m => m && m.name.Contains("_Transparent"))) { r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); }
                if (r.name.Contains("SeamShell")) r.scaleInLightmap = 0.05f;
                else if (r.name.EndsWith("_Globes") || r.name.Contains("SilkLamps") || r.name.Contains("Truss") || r.name.Contains("Ropes") || r.name.Contains("Stave")) r.scaleInLightmap = 0.4f;
                else if (r.name == "Stage_Dressing" || r.name.Contains("_Rug") || r.name.Contains("Stage_Base")) r.scaleInLightmap = 2f;
                else if (r.name.Contains("Floor")) r.scaleInLightmap = 1.5f;
            }
        }

        static void PipelineSettings()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset; if (!urp) return;
            var so = new SerializedObject(urp);
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 6;
            so.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 1024;
            so.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue = 512;
            so.FindProperty("m_ReflectionProbeBoxProjection").boolValue = true;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowQuality").intValue = 1; // low: cheap enough for Quest
            so.FindProperty("m_ShadowDistance").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
        }

        // ------------------------------------------------------------------ bake
        /// <summary>Bakes the open scene (a minute or so on a desktop graphics card) and saves it.</summary>
        public static bool Bake()
        {
            System.IO.Directory.CreateDirectory(MWBBlenderLook.Dir);
            var path = MWBBlenderLook.Dir + "/MWB_Bake.lighting";
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (s == null) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.bakedGI = true; s.realtimeGI = false; s.autoGenerate = false;
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            s.mixedBakeMode = MixedLightingMode.IndirectOnly;
            s.lightmapResolution = 20f; s.lightmapPadding = 2; s.lightmapMaxSize = 1024; s.lightmapCompression = LightmapCompression.NormalQuality;
            s.directionalityMode = LightmapsMode.CombinedDirectional;
            s.directSampleCount = 64; s.indirectSampleCount = 384; s.environmentSampleCount = 64; s.maxBounces = 4;
            s.ao = true; s.aoMaxDistance = 0.5f; s.aoExponentIndirect = 1.2f; s.aoExponentDirect = 0f;
            s.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(s);
            Lightmapping.lightingSettings = s;
            bool ok = Lightmapping.Bake();
            Debug.Log("[MWB] Light bake " + (ok ? "done: " + LightmapSettings.lightmaps.Length + " lightmaps" : "FAILED"));
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            return ok;
        }
    }
}
