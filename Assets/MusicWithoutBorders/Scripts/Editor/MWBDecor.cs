using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using MusicWithoutBorders;
using Mats = MusicWithoutBorders.EditorTools.MWBMats;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>
    /// Furnishes the museum after the rooms are set up: textures on the block-out walls and floors, ceilings, stage,
    /// foyer and corridor props (rooms: MWBDecorRooms.cs). Everything is generated here, so "4b. Rebuild Museum Scene"
    /// always brings it back.
    /// </summary>
    public static partial class MWBDecor
    {
        static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        static Bounds B(Transform t) { var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 P(float r, float y) => new Vector2(r, y);
        static Vector3 Polar(float r, float deg, float y = 0) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * r, y, Mathf.Sin(deg * Mathf.Deg2Rad) * r);
        static Quaternion YawTo(Vector3 dir) { dir.y = 0; return Quaternion.LookRotation(dir); }
        internal static Color PadColor(string id) => id == "KR" ? Mats.KR : id == "KZ" ? Mats.KZ : Mats.VN;

        /// <summary>Before colliders and interactions are set up: hand-made scene edits that a rebuild must keep, parts replaced by decor, the bell frame.</summary>
        public static void Before(IDictionary<string, GameObject> roots)
        {
            Mats.Reset();
            MWBMesh.BeginAssets();
            foreach (var root in roots.Values)
                foreach (var t in root.GetComponentsInChildren<Transform>(true).ToArray())
                {
                    if (!t) continue;
                    bool byHand = t.name.StartsWith("KZ_KorkytAta") || t.name.StartsWith("Hall_Bench") || (t.name.StartsWith("Hall_Arch_") && t.name.Contains("Strip"));
                    bool replaced = t.name == "Hall_Ceiling" || t.name == "Stage_Edge" || t.name.StartsWith("Foyer_Dot") || t.name.StartsWith("KR_Rafter") || t.name.StartsWith("VN_Lantern") || Regex.IsMatch(t.name, @"^KZ_Carpet[1-9]");
                    if (byHand || replaced) Object.DestroyImmediate(t.gameObject);
                    else if (t.name == "VN_Water") t.position += Vector3.down * 0.012f;
                    else if (Regex.IsMatch(t.name, @"^VN_Pad\d+$")) t.position += Vector3.down * 0.016f;
                }
            if (roots.TryGetValue("Room_Korea", out var kr)) BellFrame(kr.transform);
        }

        /// <summary>After exhibits, lights and shells exist; before the room prefabs are saved.</summary>
        public static void After(IDictionary<string, GameObject> roots)
        {
            foreach (var r in roots.Values) Retexture(r.transform);
            if (roots.TryGetValue("Hall_Stage_Foyer", out var h)) { Dust(h.transform, "Hall", V(0, 2.2f, 0), V(11f, 3.6f, 11f), 70, new Color(1f, 0.86f, 0.62f, 0.55f)); Hall(h.transform); Stage(h.transform); Corridors(h.transform); Foyer(h.transform); }
            if (roots.TryGetValue("Room_Kazakhstan", out var kz)) { Dust(kz.transform, "KZ", V(-13.6f, 2f, 0), V(4f, 3.6f, 4f), 50, new Color(1f, 0.9f, 0.7f, 0.6f)); Kazakhstan(kz.transform); }
            if (roots.TryGetValue("Room_Korea", out var kr)) Korea(kr.transform);
            if (roots.TryGetValue("Room_Vietnam", out var vn)) Vietnam(vn.transform);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ textures on the block-out architecture
        static Material Remap(string key)
        {
            switch (key)
            {
                case "hall_floor": return Mats.Lit("a_floor", new Color(1.5f, 1.45f, 1.45f), "T_Terrazzo", 2.2f, 0.62f);
                case "hall_wall": return Mats.Indigo;
                case "foyer_wall": return Mats.Lit("a_foyer", new Color(0.34f, 0.22f, 0.33f), "T_Plaster", 2.5f, 0.15f);
                case "terracotta_tiles": return Mats.Lit("a_vfloor", new Color(0.40f, 0.30f, 0.23f), "T_Planks", 1.6f, 0.5f);
                case "backdrop_red": return Mats.Lit("a_backdrop", new Color(0.42f, 0.10f, 0.09f), "T_Lacquer", 1.0f, 0.4f);
                case "stage_wood": return Mats.StageWood;
                case "hanok_wood": return Mats.Lit("a_hanok", new Color(0.50f, 0.31f, 0.20f), "T_Wood", 1f, 0.35f);
                case "maru": return Mats.Lit("a_maru", new Color(0.92f, 0.70f, 0.50f), "T_Planks", 1.5f, 0.45f);
                case "plaster": return Mats.Lit("a_plaster", new Color(0.93f, 0.89f, 0.80f), "T_Plaster", 2f, 0.1f);
                case "viet_lacquer": return Mats.Lit("a_lacquer", new Color(0.66f, 0.50f, 0.29f), "T_Plaster", 2.2f, 0.45f, 0f, 0f, null, false, 0.4f);
                case "viet_column": return Mats.Lit("a_vcol", new Color(0.30f, 0.19f, 0.13f), "T_Wood", 1f, 0.5f);
                case "viet_stone": case "hanok_stone": return Mats.Lit("a_stone", new Color(0.52f, 0.50f, 0.46f), "T_Plaster", 0.8f, 0.2f, 0f, 0f, null, false, 2f);
                case "yurt_floor": return Mats.Lit("a_yfloor", new Color(0.45f, 0.30f, 0.20f), "T_Planks", 1.4f, 0.25f);
                case "kerege": return Mats.Lit("a_kerege", new Color(0.72f, 0.45f, 0.25f), "T_Wood", 0.6f, 0.35f);
                case "uyk_red": return Mats.Lit("a_uyk", new Color(0.62f, 0.15f, 0.09f), "T_Wood", 0.8f, 0.4f);
                case "door_orange": return Mats.Lit("a_door", new Color(0.62f, 0.28f, 0.12f), "T_Wood", 0.8f, 0.4f);
                case "felt_white": return Mats.Lit("a_felt", new Color(0.90f, 0.83f, 0.70f), "T_Fabric", 0.35f, 0.05f);
                case "syrmak_red": case "tuskiiz": return Mats.Lit("a_red", new Color(0.50f, 0.06f, 0.07f), "T_Fabric", 0.3f, 0.08f);
                case "sandyk": return Mats.Lit("a_sandyk", new Color(0.50f, 0.20f, 0.10f), "T_Wood", 0.7f, 0.5f);
                case "plinth": return Mats.Lit("a_plinth", new Color(0.42f, 0.30f, 0.23f), "T_Wood", 0.8f, 0.4f);
                case "plinth_top": return Mats.Lit("a_ptop", new Color(0.50f, 0.38f, 0.30f), "T_Wood", 0.8f, 0.5f);
                case "wood_mid": return Mats.Lit("a_wmid", new Color(0.45f, 0.25f, 0.15f), "T_Wood", 0.8f, 0.4f);
                case "wood_dark": return Mats.Lit("a_wdark", new Color(0.25f, 0.15f, 0.10f), "T_Wood", 0.8f, 0.4f);
                case "wood_light": return Mats.Lit("a_wlight", new Color(0.90f, 0.68f, 0.45f), "T_Wood", 0.5f, 0.4f);
                case "bronze_bell": return Mats.Lit("a_bronze", new Color(0.34f, 0.27f, 0.17f), "T_Plaster", 0.7f, 0.5f, 0.5f, 0f, null, false, 0.6f);
                case "hall_inlay": case "gold": case "orn_gold": case "sandyk_metal": return Mats.Brass;
                case "hanji": return Mats.Lit("a_hanji", new Color(1f, 0.93f, 0.80f), "T_Plaster", 1.2f, 0.05f, 0f, 0.62f, new Color(1f, 0.86f, 0.66f));
                case "lilypad": return Mats.Lit("a_lily", new Color(0.16f, 0.40f, 0.16f), null, 1, 0.5f);
                default: return null;
            }
        }

        static void Retexture(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<HeroInstrument>(true) || r.GetComponentInParent<InspectReturn>(true)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var mats = r.sharedMaterials; bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    var k = mats[i].name.Replace(" (Instance)", ""); k = k.Substring(k.LastIndexOf('-') + 1);
                    var m = Remap(k); if (m) { mats[i] = m; any = true; }
                }
                if (!any) continue;
                r.sharedMaterials = mats;
                if (mats.Any(m => m && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")))
                {
                    var mesh = BoxUV(mf.sharedMesh, r.transform, r.bounds); mesh.name = r.name + "_uv";
                    MWBMesh.Store(mesh);
                    mf.sharedMesh = mesh;
                }
            }
        }

        /// <summary>Copy of the mesh with UVs in world metres, projected per face, wood grain along the object's longest side. Lightmap UVs are kept.</summary>
        static Mesh BoxUV(Mesh src, Transform t, Bounds wb)
        {
            var v = src.vertices; var n = src.normals; var uv2 = src.uv2; bool has2 = uv2 != null && uv2.Length == v.Length;
            int L = wb.size.x >= wb.size.y && wb.size.x >= wb.size.z ? 0 : wb.size.y >= wb.size.z ? 1 : 2;
            var map = new Dictionary<(int, int), int>();
            var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nu2 = new List<Vector2>();
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            var subs = new List<int[]>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var ix = src.GetTriangles(s); var o = new int[ix.Length];
                for (int i = 0; i < ix.Length; i += 3)
                {
                    Vector3 a = t.TransformPoint(v[ix[i]]), b = t.TransformPoint(v[ix[i + 1]]), c = t.TransformPoint(v[ix[i + 2]]);
                    var fn = Vector3.Cross(b - a, c - a); var an = new Vector3(Mathf.Abs(fn.x), Mathf.Abs(fn.y), Mathf.Abs(fn.z));
                    int ax = an.x > an.y && an.x > an.z ? 0 : an.y > an.z ? 1 : 2;
                    int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3; if (a1 == L || (a2 != L && a1 == 1)) { var q = a1; a1 = a2; a2 = q; }
                    for (int k = 0; k < 3; k++)
                    {
                        int vi = ix[i + k];
                        if (!map.TryGetValue((vi, ax), out int ni))
                        {
                            ni = nv.Count; map[(vi, ax)] = ni;
                            var w = t.TransformPoint(v[vi]);
                            nv.Add(v[vi]); nn.Add(n != null && n.Length == v.Length ? n[vi] : Vector3.up); nu.Add(new Vector2(w[a1], w[a2])); if (has2) nu2.Add(uv2[vi]);
                        }
                        o[i + k] = ni;
                    }
                }
                subs.Add(o);
            }
            mesh.SetVertices(nv); mesh.SetNormals(nn); mesh.SetUVs(0, nu); if (has2) mesh.SetUVs(1, nu2);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            if (!has2) Unwrapping.GenerateSecondaryUVSet(mesh);
            return mesh;
        }

        // ------------------------------------------------------------------ shared props
        static void Planter(MWBMesh m, Vector3 p, float h, bool bamboo, int seed)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var old = m.M; m.At(p, R() * 360f);
            m.Lathe(Mats.Pot, Vector3.zero, new[] { P(0, 0), P(0.17f, 0), P(0.21f, 0.06f), P(0.26f, 0.34f), P(0.28f, 0.42f), P(0.25f, 0.42f), P(0.23f, 0.36f), P(0, 0.36f) }, 20);
            m.Torus(Mats.Brass, V(0, 0.415f, 0), 0.265f, 0.012f, 28, 6);
            m.Col(V(0, 0.45f, 0), V(0.45f, 0.9f, 0.45f));
            var stalk = Mats.Lit("stalk", new Color(0.30f, 0.42f, 0.16f), null, 1, 0.35f);
            if (bamboo)
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60 + R() * 30, rr = 0.06f + R() * 0.1f, hh = h * (0.7f + R() * 0.35f);
                    var b = Polar(rr, a, 0.35f); var top = b + V((R() - 0.5f) * 0.3f, hh, (R() - 0.5f) * 0.3f);
                    m.Tube(stalk, new[] { b, Vector3.Lerp(b, top, 0.5f) + V(0.02f, 0, 0), top }, 0.013f, 5);
                    for (int k = 0; k < 13; k++)
                    {
                        var q = Vector3.Lerp(b, top, 0.3f + 0.7f * (k / 12f));
                        m.Blade(Mats.Leaf, q, Polar(1, R() * 360, -0.15f + R() * 0.5f).normalized, 0.24f + R() * 0.16f, 0.045f, 0.35f);
                    }
                }
            else
                for (int i = 0; i < 16; i++)
                    m.Blade(Mats.Leaf, V(0, 0.36f, 0), Polar(1, i * 137.5f, 0.9f + R() * 1.3f).normalized, h * (0.7f + R() * 0.45f), 0.16f + R() * 0.05f, 0.35f + R() * 0.3f);
            m.M = old;
        }

        static void SpotCan(MWBMesh m, Vector3 p, Vector3 target, Material lens)
        {
            var old = m.M; var q = Quaternion.FromToRotation(Vector3.down, (target - p).normalized);
            m.Rod(Mats.Black, p, p + Vector3.up * 0.16f, 0.012f);
            m.At(p, q);
            m.Lathe(Mats.Black, Vector3.zero, new[] { P(0.085f, -0.16f), P(0.10f, -0.16f), P(0.075f, -0.02f), P(0.06f, 0.09f), P(0.001f, 0.1f) }, 18);
            m.Disc(lens, V(0, -0.145f, 0), 0.085f, 18, true);
            m.M = old;
        }

        static void Frame(MWBMesh m, Vector3 c, Vector3 normal, Vector2 size, Material front, Material frame, float w = 0.06f, float depth = 0.04f)
        {
            var old = m.M; m.At(c, Quaternion.LookRotation(-normal)); // local -z looks at the viewer
            float x = size.x / 2, y = size.y / 2, z = -depth * 0.4f;
            m.Quad(front, V(-x, -y, z), V(-x, y, z), V(x, y, z), V(x, -y, z), new Rect(0, 0, 1, 1));
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(frame, V(0, s * (y + w / 2), -depth / 2), V(size.x + 2 * w, w, depth));
                m.Box(frame, V(s * (x + w / 2), 0, -depth / 2), V(w, size.y, depth));
            }
            m.M = old;
        }

        /// <summary>A few specks of dust drifting through the light.</summary>
        static void Dust(Transform parent, string name, Vector3 centre, Vector3 size, int count, Color c)
        {
            var go = new GameObject("Dust_" + name); go.transform.SetParent(parent, true); go.transform.position = centre;
            var ls = parent.lossyScale; go.transform.localScale = V(1 / ls.x, 1 / ls.y, 1 / ls.z);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(9f, 16f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f); m.maxParticles = count; m.startColor = c; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = count / 12f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.06f; nz.frequency = 0.35f; nz.scrollSpeed = 0.08f; nz.quality = ParticleSystemNoiseQuality.Low;
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.Additive("dust", Color.white, "T_Glow", "Universal Render Pipeline/Particles/Unlit"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static Material Poster(string tex) => Mats.Lit("m_" + tex, Color.white, tex, 1f, 0.25f);

        static void Decal(Transform parent, string name, string tex, Vector3 c, Vector2 size, float yaw, float tileLen = 3f)
        {
            var m = new MWBMesh(); m.At(c, yaw);
            float x = size.x / 2, z = size.y / 2;
            m.Quad(Mats.Lit("rug_" + tex, Color.white, tex, 1f, 0.06f), V(-x, 0, -z), V(-x, 0, z), V(x, 0, z), V(x, 0, -z), new Rect(0, 0, 1, size.y / tileLen));
            foreach (int s in new[] { -1, 1 }) m.Box(Mats.Brass, V(0, -0.002f, s * z), V(size.x, 0.008f, 0.02f), null, 0);
            m.Build(parent, name, true, false);
        }

        /// <summary>Walnut slat panelling between two points on a wall (a to b along the wall, n pointing into the room).</summary>
        static void Slats(MWBMesh m, Vector3 a, Vector3 b, Vector3 n, float h)
        {
            var dir = (b - a).normalized; float len = (b - a).magnitude; var rot = Quaternion.LookRotation(dir); int cnt = Mathf.RoundToInt(len / 0.095f);
            for (int k = 0; k < cnt; k++) m.Box(k % 2 == 0 ? Mats.Walnut : Mats.WalnutDark, a + dir * ((k + 0.5f) * len / cnt) + n * 0.025f + Vector3.up * (h * 0.54f), V(0.045f, h * 0.86f, 0.066f), rot, 0.006f);
            var mid = (a + b) / 2;
            m.Box(Mats.WalnutDark, mid + n * 0.006f + Vector3.up * (h * 0.54f), V(0.01f, h * 0.88f, len), rot, 0);
            m.Box(Mats.Walnut, mid + n * 0.04f + Vector3.up * 0.06f, V(0.08f, 0.12f, len), rot);
            m.Box(Mats.Walnut, mid + n * 0.045f + Vector3.up * (h + 0.035f), V(0.09f, 0.07f, len), rot);
        }

        // ------------------------------------------------------------------ central hall
        static void Hall(Transform root)
        {
            var hall = Find(root, "Hall") ?? root;

            // ---- ceiling: a night-sky oculus inside a ribbed wooden dome (a shanyrak, a moon gate and a drum head in one)
            var m = new MWBMesh();
            var prof = new[] { P(7.35f, 4.98f), P(6.75f, 5.0f), P(6.7f, 5.12f), P(5.4f, 5.62f), P(4.1f, 6.0f), P(2.8f, 6.26f), P(1.75f, 6.38f) };
            m.Lathe(Mats.Lit("dome", new Color(0.20f, 0.26f, 0.50f), "T_Plaster", 2f, 0.2f), Vector3.zero, prof, 72, true, 0, 360, true);
            m.Lathe(Mats.Walnut, Vector3.zero, new[] { P(1.75f, 6.38f), P(1.75f, 6.62f) }, 48, false, 0, 360, true);
            m.Disc(Mats.Lit("stars", Color.white, "T_Stars", 1f, 0.1f, 0, 1.6f, Color.white), V(0, 6.6f, 0), 1.76f, 48, true);
            for (int k = 0; k < 24; k++)
            {
                float a = k * 15f + 7.5f;
                for (int i = 2; i + 1 < prof.Length; i++)
                {
                    var p = Polar(prof[i].x - 0.02f, a, prof[i].y - 0.03f); var q = Polar(prof[i + 1].x - 0.02f, a, prof[i + 1].y - 0.03f);
                    m.Box(Mats.Walnut, (p + q) / 2, V(Mathf.Lerp(0.15f, 0.08f, i / 5f), 0.16f, (q - p).magnitude + 0.04f), Quaternion.LookRotation(q - p), 0.01f);
                }
            }
            foreach (var (R, y, t) in new[] { (5.4f, 5.56f, 0.075f), (4.1f, 5.93f, 0.065f), (2.8f, 6.19f, 0.055f) })
            {
                m.Torus(Mats.Walnut, V(0, y, 0), R, t, 96, 8);
                m.Torus(Mats.Brass, V(0, y - t * 0.9f, 0), R, 0.014f, 96, 6);
                for (int k = 0; k < 24; k++) m.Sphere(Mats.Brass, Polar(R, k * 15f + 7.5f, y - t * 1.1f), 0.045f, 10);
            }
            m.Torus(Mats.Brass, V(0, 6.36f, 0), 1.75f, 0.07f, 64, 10);
            m.Torus(Mats.Glow, V(0, 6.44f, 0), 1.69f, 0.03f, 64, 6);
            // cornice with a light trough that washes the dome
            m.Lathe(Mats.Walnut, Vector3.zero, new[] { P(6.98f, 4.55f), P(6.80f, 4.62f), P(6.74f, 4.85f), P(6.62f, 4.9f), P(6.62f, 4.98f) }, 96, false, 0, 360, true);
            m.Torus(Mats.Brass, V(0, 4.58f, 0), 6.9f, 0.025f, 96, 6);
            m.Torus(Mats.Glow, V(0, 5.03f, 0), 6.70f, 0.03f, 96, 6);
            m.Build(hall, "Hall_CeilDome");

            // ---- hanging globes at different heights, like notes on a stave
            m = new MWBMesh();
            var globe = Mats.Lit("globe", new Color(1f, 0.9f, 0.75f), null, 1, 0.3f, 0, 1.7f, new Color(1f, 0.78f, 0.5f));
            for (int k = 0; k < 18; k++)
            {
                float a = k * 20f + 10f, r = 4.55f + 0.55f * Mathf.Sin(k * 2.4f), y = 3.9f + 0.42f * Mathf.Sin(k * 1.3f);
                var p = Polar(r, a, y);
                m.Rod(Mats.Black, p + Vector3.up * 0.1f, V(p.x, 5.9f - (r - 4f) * 0.35f, p.z), 0.005f, 5);
                m.Cyl(Mats.Brass, p + Vector3.up * 0.075f, 0.03f, 0.05f, 12);
                m.Sphere(globe, p, 0.085f, 16);
            }
            m.Build(hall, "Hall_Globes", true, false);

            // ---- walls: walnut slats below, pilasters, posters, sconces
            m = new MWBMesh();
            for (int q = 0; q < 4; q++)
            {
                float a0 = q * 90f + 15.2f, a1 = q * 90f + 74.8f;
                for (int k = 0; k <= 64; k++)
                {
                    float a = Mathf.Lerp(a0, a1, k / 64f);
                    m.Box(k % 2 == 0 ? Mats.Walnut : Mats.WalnutDark, Polar(6.955f, a, 0.62f), V(0.075f, 1.0f, 0.05f), YawTo(Polar(1, a)), 0.006f);
                }
                m.Lathe(Mats.WalnutDark, Vector3.zero, new[] { P(6.985f, 0.12f), P(6.985f, 1.12f) }, 24, false, a0, a1, true);
                foreach (var (y, h, d) in new[] { (0.07f, 0.14f, 0.09f), (1.15f, 0.08f, 0.1f) })
                    for (int k = 0; k < 12; k++)
                    {
                        float a = Mathf.Lerp(a0, a1, (k + 0.5f) / 12f);
                        m.Box(Mats.Walnut, Polar(6.99f - d / 2, a, y), V(6.95f * 2 * Mathf.Sin((a1 - a0) / 24f * Mathf.Deg2Rad) + 0.01f, h, d), YawTo(Polar(1, a)), 0.008f);
                    }
                foreach (float off in new[] { 27f, 63f })
                {
                    float a = q * 90f + off; var rot = YawTo(Polar(1, a));
                    m.Solid(Mats.Walnut, Polar(6.9f, a, 2.45f), V(0.34f, 4.3f, 0.16f), rot, 0.015f);
                    m.Box(Mats.WalnutDark, Polar(6.86f, a, 0.2f), V(0.46f, 0.4f, 0.26f), rot, 0.015f);
                    m.Box(Mats.Brass, Polar(6.86f, a, 0.42f), V(0.4f, 0.03f, 0.21f), rot);
                    m.Box(Mats.Brass, Polar(6.86f, a, 4.18f), V(0.4f, 0.03f, 0.21f), rot);
                    m.Box(Mats.WalnutDark, Polar(6.86f, a, 4.4f), V(0.46f, 0.36f, 0.26f), rot, 0.015f);
                    var s = Polar(6.74f, a, 2.35f); // sconce
                    m.Cyl(Mats.Brass, s + Vector3.down * 0.2f, 0.03f, 0.09f, 14, 0.06f); m.Cyl(Mats.Glow, s + Vector3.down * 0.11f, 0.042f, 0.36f, 14);
                    m.Cyl(Mats.Brass, s + Vector3.up * 0.25f, 0.06f, 0.04f, 14, 0.03f);
                }
                foreach (float off in new[] { 21f, 69f }) Planter(m, Polar(6.45f, q * 90f + off), 1.35f, (q + (off > 40 ? 1 : 0)) % 2 == 0, q * 7 + (int)off);
                // poster under a picture lamp
                var dir = Polar(1, q * 90f + 45f);
                Frame(m, dir * 6.9f + V(0, 2.45f, 0), -dir, new Vector2(1.5f, 2.0f), Poster("P_Hall" + q), Mats.Brass, 0.05f, 0.06f);
                m.At(dir * 6.62f + V(0, 3.68f, 0), YawTo(dir));
                m.Box(Mats.Brass, Vector3.zero, V(0.9f, 0.05f, 0.07f)); m.Box(Mats.Glow, V(0, -0.03f, 0), V(0.84f, 0.015f, 0.04f), null, 0); m.Rod(Mats.Brass, V(0, 0.02f, 0), V(0, 0.05f, 0.3f), 0.012f);
                m.M = Matrix4x4.identity;
            }
            m.Build(hall, "Hall_Walls");

            // ---- round velvet poufs for the audience
            m = new MWBMesh();
            var pouf = new[] { Mats.Lit("pouf_a", new Color(0.12f, 0.30f, 0.30f), "T_Fabric", 0.3f, 0.1f), Mats.Lit("pouf_b", new Color(0.36f, 0.10f, 0.14f), "T_Fabric", 0.3f, 0.1f), Mats.Lit("pouf_c", new Color(0.26f, 0.15f, 0.38f), "T_Fabric", 0.3f, 0.1f) };
            int pi = 0;
            foreach (float a in new[] { 218f, 232f, 246f, 294f, 308f, 322f })
            {
                var p = Polar(4.75f, a);
                m.Lathe(pouf[pi++ % 3], p, new[] { P(0.24f, 0.04f), P(0.29f, 0.1f), P(0.30f, 0.28f), P(0.27f, 0.37f), P(0.18f, 0.40f), P(0.001f, 0.385f) }, 24);
                m.Cyl(Mats.WalnutDark, p, 0.22f, 0.05f, 20); m.Sphere(Mats.Brass, p + V(0, 0.39f, 0), 0.02f, 8);
                m.Col(p + V(0, 0.2f, 0), V(0.5f, 0.4f, 0.5f));
            }
            m.Build(hall, "Hall_Poufs");
            Decal(hall, "Hall_Runner_N", "T_Runner", V(0, 0.008f, 5.0f), new Vector2(1.5f, 4.2f), 0f);
            Decal(hall, "Hall_Runner_E", "T_Runner", V(5.0f, 0.008f, 0), new Vector2(1.5f, 4.2f), 90f);
            Decal(hall, "Hall_Runner_W", "T_Runner", V(-5.0f, 0.008f, 0), new Vector2(1.5f, 4.2f), 90f);

            // ---- country names over the three doors
            Sign(hall, "Sign_KZ", "KAZAKHSTAN", "Қазақстан", V(-6.86f, 4.1f, 0), V(1, 0, 0), Mats.KZ);
            Sign(hall, "Sign_KR", "KOREA", "한국", V(0, 4.1f, 6.86f), V(0, 0, -1), Mats.KR);
            Sign(hall, "Sign_VN", "VIETNAM", "Việt Nam", V(6.86f, 4.1f, 0), V(-1, 0, 0), Mats.VN);
        }

        static void Sign(Transform parent, string name, string a, string b, Vector3 pos, Vector3 facing, Color c)
        {
            var m = new MWBMesh(); m.At(pos, Quaternion.LookRotation(-facing));
            m.Box(Mats.WalnutDark, V(0, 0, 0.02f), V(2.6f, 0.62f, 0.05f), null, 0.015f);
            m.Box(Mats.Lit("sign_" + name, c, null, 1, 0.3f, 0, 1.3f), V(0, -0.33f, -0.01f), V(2.6f, 0.025f, 0.03f), null, 0);
            m.Build(parent, name);
            var rot = Quaternion.LookRotation(-facing);
            MWBSetup.WorldText(parent, name + "_Text", a, pos + facing * 0.03f + Vector3.up * 0.07f, rot, new Vector2(2.4f, 0.34f), 60, FontStyle.Bold, Color.white);
            MWBSetup.WorldText(parent, name + "_Native", b, pos + facing * 0.03f + Vector3.down * 0.19f, rot, new Vector2(2.4f, 0.2f), 34, FontStyle.Normal, Color.Lerp(c, Color.white, 0.45f));
        }

        // ------------------------------------------------------------------ stage
        static void Stage(Transform root)
        {
            var hall = Find(root, "Hall") ?? root;
            var m = new MWBMesh();
            m.Disc(Mats.Lit("rug_stage", Color.white, "T_Rug_Stage", 1f, 0.08f), V(0, 0.326f, 0), 2.32f, 72);
            m.Lathe(Mats.WalnutDark, Vector3.zero, new[] { P(2.62f, 0.12f), P(2.62f, 0.32f), P(2.36f, 0.328f) }, 96, false);
            m.Torus(Mats.Brass, V(0, 0.315f, 0), 2.62f, 0.018f, 96, 6); m.Torus(Mats.Brass, V(0, 0.12f, 0), 2.81f, 0.012f, 96, 6);
            m.Torus(Mats.Glow, V(0, 0.135f, 0), 2.63f, 0.012f, 96, 6);
            for (int k = 0; k < 40; k++) // footlights
            {
                float a = k * 9f + 4.5f; var p = Polar(2.645f, a, 0.225f);
                m.Sphere(Mats.Brass, p, 0.03f, 8); m.Sphere(Mats.Glow, p + Polar(0.02f, a), 0.022f, 8);
            }
            m.Build(hall, "Stage_Dressing");

            // ---- lighting truss: a ring hung from the dome with a can over every pad
            m = new MWBMesh(); const float TY = 4.35f;
            foreach (var (R, y) in new[] { (2.15f, TY), (2.15f, TY + 0.22f), (1.95f, TY + 0.11f) }) m.Torus(Mats.Black, V(0, y, 0), R, 0.02f, 72, 6);
            for (int k = 0; k < 48; k++)
            {
                float a = k * 7.5f, b = a + 7.5f; bool up = k % 2 == 0;
                m.Rod(Mats.Black, Polar(2.15f, a, up ? TY : TY + 0.22f), Polar(2.15f, b, up ? TY + 0.22f : TY), 0.009f, 5);
                m.Rod(Mats.Black, Polar(1.95f, a, TY + 0.11f), Polar(2.15f, b, up ? TY + 0.22f : TY), 0.008f, 5);
            }
            for (int k = 0; k < 4; k++) m.Rod(Mats.Steel, Polar(2.12f, k * 90 + 45, TY + 0.22f), Polar(2.6f, k * 90 + 45, 6.25f), 0.008f, 5);
            for (int k = 0; k < 12; k++) if (k % 3 != 1) SpotCan(m, Polar(2.1f, k * 30, TY - 0.14f), V(0, 0.4f, 0.2f), Mats.Glow);
            m.Rod(Mats.Black, V(-2.0f, TY, 0.55f), V(2.0f, TY, 0.55f), 0.022f); m.Rod(Mats.Black, V(-2.08f, TY + 0.2f, 0.55f), V(2.08f, TY + 0.2f, 0.55f), 0.015f);
            foreach (var pad in new[] { "KR", "KZ", "VN" })
            {
                var t = Find(root, "Pad_" + pad); if (!t) continue;
                var c = B(t).center;
                SpotCan(m, V(c.x, TY - 0.14f, 0.55f), V(c.x, 0.45f, c.z), Mats.Lit("lens_" + pad, PadColor(pad), null, 1, 0.2f, 0, 2.2f));
            }
            m.Build(hall, "Stage_Truss");

            // ---- amps, monitors, microphones
            m = new MWBMesh();
            foreach (int s in new[] { -1, 1 })
            {
                var old = m.M; m.At(V(s * 1.28f, 0.325f, 1.75f), s * 30f);
                m.Solid(Mats.Black, V(0, 0.5f, 0), V(0.5f, 1.0f, 0.36f), null, 0.02f);
                foreach (var (y, r) in new[] { (0.3f, 0.19f), (0.68f, 0.15f), (0.9f, 0.05f) })
                {
                    m.Torus(Mats.Steel, V(0, y, -0.185f), r, 0.012f, 28, 6, 0, 360, Quaternion.Euler(90, 0, 0));
                    m.Lathe(Mats.Lit("cone", new Color(0.09f, 0.09f, 0.1f), "T_Fabric", 0.1f, 0.2f), V(0, y, -0.183f), new[] { P(r * 0.96f, 0.004f), P(r * 0.3f, -0.005f), P(0.001f, 0.02f) }, 24, true, 0, 360, false, -1, Quaternion.Euler(-90, 0, 0));
                }
                m.Box(Mats.Brass, V(0, 0.08f, -0.183f), V(0.2f, 0.04f, 0.01f));
                m.At(V(s * 0.95f, 0.325f, -1.75f), s * -20f); // wedge monitors at the front
                m.Solid(Mats.Black, V(0, 0.15f, 0), V(0.46f, 0.26f, 0.3f), Quaternion.Euler(-28, 0, 0), 0.02f);
                m.Box(Mats.Steel, V(0, 0.185f, 0.145f), V(0.38f, 0.17f, 0.01f), Quaternion.Euler(-28, 0, 0), 0.004f);
                m.M = old;
            }
            foreach (float x in new[] { -0.68f, 0.68f })
            {
                var b = V(x, 0.33f, -0.15f);
                for (int k = 0; k < 3; k++) m.Rod(Mats.Black, b + V(0, 0.1f, 0), b + Polar(0.24f, k * 120 + 30), 0.01f, 6);
                m.Rod(Mats.Steel, b, b + V(0, 1.1f, 0), 0.011f); var tip = b + V(Mathf.Sign(x) * 0.22f, 1.28f, 0.28f); var neck = b + V(0, 1.08f, 0);
                m.Rod(Mats.Steel, neck, tip, 0.008f); m.Sphere(Mats.Steel, tip, 0.032f, 12); m.Rod(Mats.Black, tip - (tip - neck).normalized * 0.16f, tip, 0.018f, 10);
                m.Col(b + V(0, 0.6f, 0), V(0.06f, 1.1f, 0.06f));
            }
            m.Build(hall, "Stage_Gear");

            // ---- rope stanchions frame the steps
            m = new MWBMesh();
            foreach (int s in new[] { -1, 1 })
            {
                var pts = new[] { Polar(3.3f, s > 0 ? 296 : 244), Polar(3.3f, s > 0 ? 322 : 218), Polar(3.3f, s > 0 ? 348 : 192) };
                foreach (var p in pts)
                {
                    m.Cyl(Mats.Brass, p, 0.15f, 0.03f, 24, 0.13f); m.Cyl(Mats.Brass, p + V(0, 0.03f, 0), 0.022f, 0.88f, 12); m.Sphere(Mats.Brass, p + V(0, 0.94f, 0), 0.04f, 14);
                    m.Col(p + V(0, 0.5f, 0), V(0.1f, 1f, 0.1f));
                }
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    var rope = new List<Vector3>();
                    for (int k = 0; k <= 14; k++) { float t = k / 14f; rope.Add(Vector3.Lerp(pts[i], pts[i + 1], t) + V(0, 0.86f - 0.26f * Mathf.Sin(Mathf.PI * t), 0)); }
                    m.Tube(Mats.RedCloth, rope, 0.022f, 8);
                }
            }
            m.Build(hall, "Stage_Ropes");

            // ---- the conductor's desk: play, pause and restart the band
            m = new MWBMesh(); var desk = V(1.45f, 0, -3.15f); var face = Quaternion.LookRotation(V(-0.28f, 0, 1f)); // visitors stand on its -z side
            m.At(desk, face);
            m.Cyl(Mats.WalnutDark, Vector3.zero, 0.26f, 0.04f, 32, 0.24f); m.Cyl(Mats.Brass, V(0, 0.04f, 0), 0.035f, 0.95f, 16); m.Solid(Mats.Walnut, V(0, 0.5f, 0), V(0.12f, 0.9f, 0.06f), null, 0.015f);
            var tilt = Quaternion.Euler(35f, 0, 0);
            m.Box(Mats.Walnut, V(0, 1.1f, 0.02f), V(0.82f, 0.54f, 0.04f), tilt, 0.015f); m.Box(Mats.Brass, V(0, 0.885f, -0.15f), V(0.82f, 0.02f, 0.05f), tilt);
            m.Build(hall, "Stage_Desk");
            var con = new GameObject("StageConsole"); con.transform.SetParent(hall, true);
            con.transform.SetPositionAndRotation(desk + face * (V(0, 1.1f, 0.02f) + tilt * V(0, 0, -0.026f)), face * tilt);
            var hs = hall.lossyScale; con.transform.localScale = V(1 / hs.x, 1 / hs.y, 1 / hs.z);
            var cps = con.AddComponent<PromptSpot>(); cps.range = 2f; cps.drop = 0.34f; cps.lines = new[] { "TRIGGER|press a button to lead the band" };
            con.AddComponent<StageConsole>().band = root.GetComponentInChildren<StageBand>(true);

            // ---- the colour of the pad light = the colour of the pad ring
            foreach (var pad in new[] { "KR", "KZ", "VN" })
            {
                var col = PadColor(pad);
                var t = Find(root, "Pad_" + pad); if (!t) continue; var c = B(t).center;
                var sock = root.GetComponentsInChildren<PadSocket>(true).FirstOrDefault(p => p.padId == pad);
                var old = Find(root, "Pad_" + pad + "_Beam"); if (old) Object.DestroyImmediate(old.gameObject);
                var top = V(c.x, TY - 0.28f, 0.55f); var bottom = V(c.x, 0.45f, c.z); var axis = top - bottom;
                var mat = Mats.Additive("beam_" + pad, new Color(col.r, col.g, col.b, 0.42f), "T_Beam");
                var bm = new MWBMesh(); var q = Quaternion.FromToRotation(Vector3.up, axis.normalized);
                foreach (var (r, seg) in new[] { (0.53f, 36), (0.36f, 28) })
                    bm.Lathe(mat, bottom, new[] { P(r, 0), P(0.085f, axis.magnitude) }, seg, true, 0, 360, false, 1f, q);
                var go = bm.Build(hall, "Pad_" + pad + "_Beam", false, false);
                var bmesh = go.GetComponent<MeshFilter>().sharedMesh; var uv = bmesh.uv; float max = uv.Max(u => u.y);
                for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(uv[i].x, uv[i].y / max);
                bmesh.uv = uv; EditorUtility.SetDirty(bmesh);
                go.GetComponent<Renderer>().receiveShadows = false;
                go.SetActive(false);
                var lightT = Find(root, "LIGHT_Pad_" + pad + "_Spot");
                var l = lightT ? lightT.GetComponent<Light>() : null;
                if (l)
                {
                    l.transform.position = top; l.transform.LookAt(bottom);
                    l.color = Color.Lerp(col, Color.white, 0.12f); l.intensity = 34f; l.range = 7f; l.spotAngle = 24f; l.innerSpotAngle = 15f;
                    l.lightmapBakeType = LightmapBakeType.Realtime; l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
                    l.enabled = false;
                }
                if (sock)
                {
                    sock.beam = go; sock.spot = l;
                    var ps = new GameObject("Prompt_" + pad).AddComponent<PromptSpot>(); ps.transform.SetParent(hall, true); ps.transform.position = V(c.x, 0.95f, c.z - 0.3f);
                    ps.pad = sock; ps.accent = col; ps.range = 2.4f; ps.lines = new[] { (pad == "KR" ? "Place the eunggo here" : pad == "KZ" ? "Place the dombra here" : "Place the đàn bầu here") };
                }
            }
        }

        // ------------------------------------------------------------------ corridors
        static void Corridors(Transform root)
        {
            foreach (var (key, dir, col) in new[] { ("S", V(0, 0, -1), Mats.Warm), ("N", V(0, 0, 1), Mats.KR), ("E", V(1, 0, 0), Mats.VN), ("W", V(-1, 0, 0), Mats.KZ) })
            {
                var parent = Find(root, "Corridor_" + key) ?? root;
                var m = new MWBMesh(); m.At(Vector3.zero, Quaternion.LookRotation(dir)); // local z runs outwards from the hall
                var strip = Mats.Lit("strip_" + key, col, null, 1, 0.3f, 0, 1.5f);
                foreach (int s in new[] { -1, 1 })
                {
                    Slats(m, V(s * 1.5f, 0, 7.2f), V(s * 1.5f, 0, 9.14f), V(-s, 0, 0), 1.1f);
                    m.Box(strip, V(s * 1.43f, 1.18f, 8.17f), V(0.02f, 0.015f, 1.94f), null, 0);
                    m.Box(Mats.Walnut, V(s * 1.44f, 3.34f, 8.17f), V(0.12f, 0.12f, 1.95f));
                }
                for (int k = 0; k < 6; k++)
                {
                    float z = 7.3f + k * 0.34f;
                    m.Box(Mats.Walnut, V(0, 3.33f, z), V(3.0f, 0.12f, 0.07f));
                    if (k < 5 && k % 2 == 0) m.Box(Mats.Glow, V(0, 3.385f, z + 0.17f), V(2.0f, 0.015f, 0.05f), null, 0);
                }
                m.Build(parent, "Corridor_" + key + "_Dressing");
                if (key != "S") Decal(parent, "Corridor_" + key + "_Runner", "T_Runner", dir * 8.2f + V(0, 0.008f, 0), new Vector2(1.5f, 1.95f), key == "N" ? 0 : 90);
            }
        }

        // ------------------------------------------------------------------ foyer + the walk to the hall
        static void Foyer(Transform root)
        {
            var foyer = Find(root, "Foyer") ?? root;
            Decal(foyer, "Foyer_Runner", "T_Runner", V(0, 0.008f, -8.25f), new Vector2(1.7f, 10.9f), 0, 3.4f);

            // ---- ceiling: walnut coffers with soft light rings
            var m = new MWBMesh(); const float CY = 3.6f;
            foreach (float x in new[] { -2.8f, -1.0f, 1.0f, 2.8f }) m.Box(Mats.Walnut, V(x, CY - 0.11f, -11.7f), V(0.18f, 0.22f, 4.9f));
            foreach (float z in new[] { -14.0f, -12.45f, -10.95f, -9.4f }) m.Box(Mats.Walnut, V(0, CY - 0.11f, z), V(5.8f, 0.22f, 0.18f));
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    float x = (i - 1) * 1.9f, z = -13.22f + j * 1.53f;
                    m.Box(Mats.Indigo, V(x, CY - 0.01f, z), V(1.6f, 0.02f, 1.3f), null, 0);
                    if ((i + j) % 2 == 0) m.Torus(Mats.Glow, V(x, CY - 0.06f, z), 0.36f, 0.022f, 40, 6); else m.Sphere(Mats.Brass, V(x, CY - 0.04f, z), 0.07f, 14, 0.6f);
                    m.Torus(Mats.Brass, V(x, CY - 0.03f, z), 0.48f, 0.01f, 40, 5);
                }
            m.Build(foyer, "Foyer_CeilCoffers");

            // ---- wall panelling
            m = new MWBMesh();
            foreach (int s in new[] { -1, 1 })
            {
                Slats(m, V(s * 2.9f, 0, -14.05f), V(s * 2.9f, 0, -9.3f), V(-s, 0, 0), 0.92f);
                Slats(m, V(s * 1.62f, 0, -9.28f), V(s * 2.86f, 0, -9.28f), V(0, 0, -1), 0.92f);
            }
            Slats(m, V(-2.86f, 0, -14.1f), V(2.86f, 0, -14.1f), V(0, 0, 1), 0.92f);
            m.Build(foyer, "Foyer_Panelling");

            // ---- five golden stave lines flow along the right wall from the foyer, through the corridor, into the hall
            m = new MWBMesh();
            var gold = Mats.Lit("stave", new Color(1f, 0.82f, 0.5f), null, 1, 0.4f, 0, 1.25f, new Color(1f, 0.70f, 0.34f));
            float Stave(float t) => 2.05f + 0.18f * Mathf.Sin(t * 5.2f);
            for (int i = 0; i < 5; i++)
            {
                var pts = new List<Vector3>();
                for (int k = 0; k <= 60; k++) { float t = k / 60f; pts.Add(V(2.86f, Stave(t) + (i - 2) * (0.14f + 0.06f * Mathf.Sin(t * 3.1f)), Mathf.Lerp(-14.0f, -9.5f, t))); }
                for (int k = 1; k <= 12; k++) { float ang = k / 12f * Mathf.PI / 2; pts.Add(V(2.86f - 0.16f * (1 - Mathf.Cos(ang)), pts[60].y, -9.5f + 0.14f * Mathf.Sin(ang))); }
                for (int k = 1; k <= 16; k++) { float t = k / 16f; pts.Add(V(Mathf.Lerp(2.7f, 1.62f, t), Mathf.Lerp(pts[60].y, 2.05f + (i - 2) * 0.12f, t), -9.36f)); }
                pts.Add(V(1.5f, 2.05f + (i - 2) * 0.12f, -9.26f));
                for (int k = 1; k <= 30; k++) { float t = k / 30f; pts.Add(V(1.46f, 2.05f + (i - 2) * (0.12f + 0.02f * Mathf.Sin(t * 6)) + 0.1f * Mathf.Sin(t * 6.28f), Mathf.Lerp(-9.16f, -7.2f, t))); }
                m.Tube(gold, pts, 0.011f, 6);
            }
            var notes = new (float z, int line, int kind, bool col)[] { (-13.6f, 1, 0, false), (-13.0f, 3, 1, true), (-12.2f, 0, 2, false), (-11.6f, 2, 0, true), (-10.9f, 3, 1, false), (-10.1f, 1, 2, true) };
            int ni = 0; var cols = new[] { Mats.KZ, Mats.KR, Mats.VN };
            foreach (var n in notes)
            {
                float t = Mathf.InverseLerp(-14.0f, -9.5f, n.z);
                m.At(V(2.83f, Stave(t) + (n.line - 2) * 0.16f, n.z), Quaternion.Euler(0, 90, 0)); // stands against the wall, readable from the room
                Material mat = gold;
                if (n.col) { mat = Mats.Lit("note_" + (ni % 3), cols[ni % 3], null, 1, 0.3f, 0, 1.6f); ni++; }
                m.Note(mat, Vector3.zero, 0.2f, n.kind); m.M = Matrix4x4.identity;
            }
            m.Build(foyer, "Foyer_Stave", true, false);

            // ---- props: gramophone on a cabinet, an upright piano, plants, a bench, pictures
            m = new MWBMesh();
            Gramophone(m, V(2.42f, 0, -13.4f), 60f);
            Piano(m, V(2.5f, 0, -11.35f), 90f);
            Planter(m, V(-2.5f, 0, -13.65f), 1.4f, true, 3); Planter(m, V(-2.5f, 0, -9.75f), 1.2f, false, 5); Planter(m, V(2.5f, 0, -9.75f), 1.2f, true, 9);
            m.Solid(Mats.Walnut, V(-2.5f, 0.44f, -11.7f), V(0.42f, 0.06f, 1.7f)); foreach (float z in new[] { -12.4f, -11.0f }) m.Box(Mats.Black, V(-2.5f, 0.21f, z), V(0.36f, 0.42f, 0.05f));
            m.Box(Mats.RedCloth, V(-2.5f, 0.5f, -11.7f), V(0.4f, 0.07f, 1.64f), null, 0.02f);
            Frame(m, V(0, 2.2f, -14.09f), V(0, 0, 1), new Vector2(2.6f, 1.75f), Poster("P_Map"), Mats.Brass, 0.05f, 0.05f);
            m.Build(foyer, "Foyer_Props");
        }

        static void Gramophone(MWBMesh m, Vector3 p, float yaw)
        {
            var old = m.M; m.At(p, yaw);
            m.Solid(Mats.Walnut, V(0, 0.4f, 0), V(0.75f, 0.8f, 0.5f), null, 0.015f); m.Box(Mats.Black, V(0, 0.4f, -0.252f), V(0.008f, 0.7f, 0.006f), null, 0); foreach (int s in new[] { -1, 1 }) m.Sphere(Mats.Brass, V(s * 0.05f, 0.42f, -0.265f), 0.017f, 8);
            m.Box(Mats.WalnutDark, V(0, 0.89f, 0), V(0.42f, 0.16f, 0.4f), null, 0.02f);
            m.Cyl(Mats.Black, V(0, 0.972f, 0), 0.16f, 0.012f, 36); m.Cyl(Mats.RedCloth, V(0, 0.985f, 0), 0.05f, 0.003f, 20); m.Cyl(Mats.Brass, V(0, 0.985f, 0), 0.006f, 0.02f, 8);
            var path = new List<Vector3> { V(0.12f, 1.0f, 0.12f), V(0.16f, 1.1f, 0.18f), V(0.1f, 1.22f, 0.2f), V(0, 1.3f, 0.12f), V(-0.03f, 1.36f, 0.02f), V(-0.04f, 1.43f, -0.1f), V(-0.04f, 1.5f, -0.2f) };
            m.Tube(Mats.Brass, path, 0.02f, 10, null, t => 0.7f + 1.4f * t);
            m.At(m.M.MultiplyPoint3x4(V(-0.04f, 1.49f, -0.18f)), m.M.rotation * Quaternion.Euler(-62, 0, 0));
            var horn = new List<Vector2>(); for (int i = 0; i <= 12; i++) { float t = i / 12f; horn.Add(P(0.045f + 0.23f * Mathf.Pow(t, 2.4f), t * 0.42f)); }
            m.Lathe(Mats.Brass, Vector3.zero, horn.ToArray(), 32); m.Lathe(Mats.Lit("horn_in", new Color(0.45f, 0.12f, 0.10f), null, 1, 0.6f, 0.5f), Vector3.zero, horn.ToArray(), 32, true, 0, 360, true);
            m.Torus(Mats.Brass, V(0, 0.42f, 0), 0.275f, 0.008f, 40, 6);
            m.M = old;
        }

        static void Piano(MWBMesh m, Vector3 p, float yaw)
        {
            var old = m.M; m.At(p, yaw); // the keyboard faces local -z
            m.Solid(Mats.WalnutDark, V(0, 0.62f, 0.16f), V(1.48f, 1.24f, 0.36f), null, 0.02f);
            m.Box(Mats.Walnut, V(0, 1.25f, 0.14f), V(1.54f, 0.04f, 0.42f), null, 0.01f);
            m.Box(Mats.WalnutDark, V(0, 0.68f, -0.14f), V(1.48f, 0.08f, 0.3f), null, 0.015f);
            foreach (int s in new[] { -1, 1 }) { m.Box(Mats.WalnutDark, V(s * 0.7f, 0.76f, -0.14f), V(0.08f, 0.12f, 0.3f)); m.Box(Mats.WalnutDark, V(s * 0.68f, 0.33f, -0.22f), V(0.08f, 0.66f, 0.08f)); }
            var ivory = Mats.Lit("ivory_keys", new Color(0.93f, 0.9f, 0.83f), null, 1, 0.5f);
            for (int k = 0; k < 35; k++) m.Box(ivory, V(-0.64f + k * 0.0377f, 0.733f, -0.19f), V(0.0355f, 0.03f, 0.17f), null, 0.002f);
            for (int k = 0; k < 34; k++) { int o = k % 7; if (o == 2 || o == 6) continue; m.Box(Mats.Black, V(-0.621f + k * 0.0377f, 0.752f, -0.155f), V(0.019f, 0.028f, 0.1f), null, 0.002f); }
            m.Box(Mats.Walnut, V(0, 0.98f, -0.04f), V(0.7f, 0.26f, 0.015f), Quaternion.Euler(-14, 0, 0));
            foreach (float x in new[] { -0.14f, 0.14f }) m.Box(ivory, V(x, 0.99f, -0.054f), V(0.22f, 0.28f, 0.004f), Quaternion.Euler(-14, 0, 0), 0);
            m.Box(Mats.Brass, V(0, 0.06f, -0.06f), V(0.16f, 0.02f, 0.1f));
            m.Cyl(Mats.RedCloth, V(0, 0.44f, -0.75f), 0.18f, 0.08f, 24, 0.16f); m.Cyl(Mats.Walnut, V(0, 0.05f, -0.75f), 0.04f, 0.4f, 12); for (int k = 0; k < 4; k++) m.Rod(Mats.Walnut, V(0, 0.12f, -0.75f), V(0, 0.01f, -0.75f) + Polar(0.2f, k * 90 + 45), 0.018f);
            m.Col(V(0, 0.25f, -0.75f), V(0.36f, 0.5f, 0.36f));
            m.M = old;
        }
    }
}
