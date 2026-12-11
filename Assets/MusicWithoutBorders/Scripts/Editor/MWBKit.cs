using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>Shared materials and textures for the generated decor (Generated/Mats, Textures).</summary>
    public static class MWBMats
    {
        const string TexDir = "Assets/MusicWithoutBorders/Textures";
        const string MatDir = MWBBlenderLook.Dir + "/Mats";
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static readonly Color KZ = new Color(0.1f, 0.95f, 0.75f), KR = new Color(1f, 0.18f, 0.12f), VN = new Color(0.62f, 0.25f, 1f);
        public static readonly Color Warm = new Color(1f, 0.72f, 0.42f);

        public static void Reset() => Cache.Clear();

        public static Texture2D Tex(string name)
        {
            var path = $"{TexDir}/{name}.png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { Debug.LogWarning("[MWB] Missing texture " + path); return null; }
            bool n = name.EndsWith("_N");
            bool alpha = name == "T_Beam" || name == "T_Glow";
            var want = n ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var wrap = alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (imp.textureType != want || imp.wrapMode != wrap || imp.anisoLevel != 4 || imp.alphaIsTransparency != alpha || imp.maxTextureSize != 1024)
            {
                imp.textureType = want; imp.wrapMode = wrap; imp.anisoLevel = 4; imp.alphaIsTransparency = alpha; imp.maxTextureSize = 1024;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Load(string name, string shader)
        {
            Directory.CreateDirectory(MatDir);
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader.name != shader) m.shader = Shader.Find(shader);
            return m;
        }

        /// <summary>URP Lit. metres = size of one texture repeat; emission &gt; 0 makes it glow and light its surroundings in the bake.</summary>
        public static Material Lit(string name, Color color, string tex = null, float metres = 1f, float smooth = 0.3f, float metal = 0f, float emission = 0f, Color? glow = null, bool twoSided = false, float bump = 1f)
        {
            if (Cache.TryGetValue(name, out var m) && m) return m;
            m = Load(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            m.doubleSidedGI = twoSided;
            var t = tex != null ? Tex(tex) : null;
            m.SetTexture("_BaseMap", t);
            m.SetTextureScale("_BaseMap", Vector2.one / metres);
            var nt = tex != null && File.Exists($"{TexDir}/{tex}_N.png") ? Tex(tex + "_N") : null;
            m.SetTexture("_BumpMap", nt);
            m.SetFloat("_BumpScale", bump);
            if (nt) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                var e = glow ?? color;
                m.SetColor("_EmissionColor", e.linear * emission);
                m.SetTexture("_EmissionMap", t);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else { m.DisableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
            EditorUtility.SetDirty(m);
            return Cache[name] = m;
        }

        /// <summary>Additive, unlit, two-sided (light beams, halos).</summary>
        public static Material Additive(string name, Color color, string tex, string shader = "Universal Render Pipeline/Unlit")
        {
            if (Cache.TryGetValue(name, out var m) && m) return m;
            m = Load(name, shader);
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", Tex(tex));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return Cache[name] = m;
        }

        // ---- the shared palette
        public static Material Walnut => Lit("walnut", new Color(0.50f, 0.35f, 0.27f), "T_Wood", 0.9f, 0.42f);
        public static Material WalnutDark => Lit("walnut_dark", new Color(0.31f, 0.22f, 0.18f), "T_Wood", 0.9f, 0.45f);
        public static Material Oak => Lit("oak", new Color(0.78f, 0.62f, 0.46f), "T_Wood", 0.9f, 0.35f);
        public static Material StageWood => Lit("stage_planks", new Color(0.50f, 0.36f, 0.28f), "T_Planks", 1.1f, 0.45f);
        public static Material Brass => Lit("brass", new Color(0.86f, 0.62f, 0.28f), null, 1f, 0.7f, 0.55f);
        public static Material Black => Lit("black_satin", new Color(0.07f, 0.07f, 0.08f), null, 1f, 0.45f, 0.1f);
        public static Material Steel => Lit("steel", new Color(0.50f, 0.51f, 0.53f), null, 1f, 0.6f, 0.5f);
        public static Material Indigo => Lit("plaster_indigo", new Color(0.27f, 0.31f, 0.50f), "T_Plaster", 2.5f, 0.15f);
        public static Material Ivory => Lit("plaster_ivory", new Color(0.86f, 0.80f, 0.70f), "T_Plaster", 2.5f, 0.12f);
        public static Material RedCloth => Lit("cloth_red", new Color(0.55f, 0.08f, 0.10f), "T_Fabric", 0.25f, 0.1f);
        public static Material Leaf => Lit("leaf", new Color(0.16f, 0.36f, 0.14f), null, 1f, 0.35f, 0f, 0f, null, true);
        public static Material Glow => Lit("glow_warm2", Color.white, null, 1f, 0.2f, 0f, 2.2f, new Color(1f, 0.74f, 0.42f));
        public static Material Pot => Lit("pot", new Color(0.13f, 0.16f, 0.2f), "T_Plaster", 0.6f, 0.65f);
    }

    /// <summary>Small mesh builder: collects boxes, lathes, tubes… in world space, one submesh per material, UVs in metres.</summary>
    public class MWBMesh
    {
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly Dictionary<Material, List<int>> _t = new Dictionary<Material, List<int>>();
        readonly List<Material> _order = new List<Material>();
        readonly List<(Vector3 c, Vector3 s, Quaternion r)> _cols = new List<(Vector3, Vector3, Quaternion)>();
        public Matrix4x4 M = Matrix4x4.identity;

        public MWBMesh At(Vector3 p, float yaw = 0f) { M = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one); return this; }
        public MWBMesh At(Vector3 p, Quaternion q, float scale = 1f) { M = Matrix4x4.TRS(p, q, Vector3.one * scale); return this; }

        List<int> Tri(Material m)
        {
            if (!_t.TryGetValue(m, out var l)) { _t[m] = l = new List<int>(); _order.Add(m); }
            return l;
        }

        int Vert(Vector3 p, Vector3 n, Vector2 uv)
        {
            _v.Add(M.MultiplyPoint3x4(p)); _n.Add(M.MultiplyVector(n).normalized); _uv.Add(uv);
            return _v.Count - 1;
        }

        /// <summary>Flat quad; a,b,c,d clockwise seen from the front. UVs in metres unless given.</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect? uv = null)
        {
            var n = Vector3.Cross(b - a, d - a).normalized;
            float w = (d - a).magnitude, h = (b - a).magnitude;
            var r = uv ?? new Rect(0, 0, w, h);
            int i = Vert(a, n, new Vector2(r.xMin, r.yMin)); Vert(b, n, new Vector2(r.xMin, r.yMax)); Vert(c, n, new Vector2(r.xMax, r.yMax)); Vert(d, n, new Vector2(r.xMax, r.yMin));
            Tri(m).AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        /// <summary>Box with small chamfers so edges catch the light. Grain runs along the longest side.</summary>
        public void Box(Material m, Vector3 c, Vector3 s, Quaternion? rot = null, float bevel = 0.008f)
        {
            var q = rot ?? Quaternion.identity; var h = s / 2f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.4f);
            int L = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            Vector3 P(Vector3 sg, int ax) // corner pushed out to the face on axis ax
            {
                var p = new Vector3(sg.x * (h.x - b), sg.y * (h.y - b), sg.z * (h.z - b));
                p[ax] = sg[ax] * h[ax];
                return p;
            }
            void Face(Vector3[] ps, Vector3 nrm, int ax)
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3; if (a1 == L) { var t = a1; a1 = a2; a2 = t; } // v runs along the longest side
                if (Vector3.Dot(Vector3.Cross(ps[1] - ps[0], ps[2] - ps[0]), nrm) < 0) Array.Reverse(ps);
                int i0 = _v.Count;
                foreach (var p in ps) Vert(c + q * p, q * nrm, new Vector2(p[a1], p[a2]));
                var tr = Tri(m);
                for (int k = 2; k < ps.Length; k++) tr.AddRange(new[] { i0, i0 + k - 1, i0 + k });
            }
            for (int ax = 0; ax < 3; ax++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3;
                    Vector3 S(int x, int y) { var r = Vector3.zero; r[ax] = sg; r[a1] = x; r[a2] = y; return r; }
                    var n = Vector3.zero; n[ax] = sg;
                    Face(new[] { P(S(-1, -1), ax), P(S(1, -1), ax), P(S(1, 1), ax), P(S(-1, 1), ax) }, n, ax);
                    if (b <= 0.0005f) continue;
                    // edge between +-ax face and +-a1 face
                    for (int s1 = -1; s1 <= 1; s1 += 2)
                    {
                        var e0 = S(s1, -1); var e1 = S(s1, 1);
                        var n2 = n; n2[a1] = s1; n2.Normalize();
                        Face(new[] { P(e0, ax), P(e1, ax), P(e1, a1), P(e0, a1) }, n2, ax);
                    }
                }
            if (b > 0.0005f)
                for (int k = 0; k < 8; k++)
                {
                    var sg = new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1);
                    Face(new[] { P(sg, 0), P(sg, 1), P(sg, 2) }, sg.normalized, 0);
                }
        }

        /// <summary>Box plus a collider.</summary>
        public void Solid(Material m, Vector3 c, Vector3 s, Quaternion? rot = null, float bevel = 0.008f) { Box(m, c, s, rot, bevel); Col(c, s, rot); }

        public void Col(Vector3 c, Vector3 s, Quaternion? rot = null) => _cols.Add((M.MultiplyPoint3x4(c), s, M.rotation * (rot ?? Quaternion.identity)));

        /// <summary>Surface of revolution around Y. Profile points (radius, y) from bottom to top give outward faces; reverse = inward.</summary>
        public void Lathe(Material m, Vector3 c, Vector2[] prof, int seg = 24, bool smooth = true, float a0 = 0f, float a1 = 360f, bool inward = false, float uvRepeat = -1f, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            var tr = Tri(m);
            var len = new float[prof.Length];
            for (int i = 1; i < prof.Length; i++) len[i] = len[i - 1] + Vector2.Distance(prof[i], prof[i - 1]);
            float rmax = prof.Max(p => p.x);
            float around = uvRepeat > 0 ? uvRepeat : rmax * (a1 - a0) * Mathf.Deg2Rad;
            for (int i = 0; i + 1 < prof.Length; i++)
            {
                Vector2 N(int k)
                {
                    Vector2 d = prof[k + 1] - prof[k]; return new Vector2(d.y, -d.x).normalized;
                }
                var nA = N(i); var nB = nA;
                if (smooth)
                {
                    if (i > 0 && Vector2.Dot(N(i - 1), nA) > 0.6f) nA = (nA + N(i - 1)).normalized;
                    if (i + 2 < prof.Length && Vector2.Dot(N(i + 1), N(i)) > 0.6f) nB = (N(i) + N(i + 1)).normalized;
                }
                int s0 = _v.Count;
                for (int k = 0; k <= seg; k++)
                {
                    float a = (a0 + (a1 - a0) * k / seg) * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    float u = around * k / seg;
                    var na = d * nA.x + Vector3.up * nA.y; var nb = d * nB.x + Vector3.up * nB.y;
                    Vert(c + q * (d * prof[i].x + Vector3.up * prof[i].y), q * (inward ? -na : na), new Vector2(u, len[i]));
                    Vert(c + q * (d * prof[i + 1].x + Vector3.up * prof[i + 1].y), q * (inward ? -nb : nb), new Vector2(u, len[i + 1]));
                }
                for (int k = 0; k < seg; k++)
                {
                    int j = s0 + k * 2;
                    if (inward) tr.AddRange(new[] { j, j + 3, j + 1, j, j + 2, j + 3 });
                    else tr.AddRange(new[] { j, j + 1, j + 3, j, j + 3, j + 2 });
                }
            }
        }

        public void Cyl(Material m, Vector3 baseC, float r, float h, int seg = 20, float r2 = -1f, Quaternion? rot = null)
        {
            if (r2 < 0) r2 = r;
            float b = Mathf.Min(0.006f, h * 0.2f);
            Lathe(m, baseC, new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r2, h - b), new Vector2(Mathf.Max(0, r2 - b), h), new Vector2(0, h) }, seg, true, 0, 360, false, -1f, rot);
        }

        /// <summary>Cylinder between two points.</summary>
        public void Rod(Material m, Vector3 a, Vector3 b, float r, int seg = 8) => Cyl(m, a, r, (b - a).magnitude, seg, -1f, Quaternion.FromToRotation(Vector3.up, (b - a).normalized));

        /// <summary>Flat disc facing up (or down), UV 0..1 across its bounding square.</summary>
        public void Disc(Material m, Vector3 c, float r, int seg = 48, bool down = false)
        {
            var n = down ? Vector3.down : Vector3.up;
            int s = Vert(c, n, new Vector2(0.5f, 0.5f));
            var tr = Tri(m);
            for (int k = 0; k <= seg; k++)
            {
                float a = k * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vert(c + d * r, n, new Vector2(0.5f + d.x * 0.5f, 0.5f + d.z * 0.5f));
                if (k > 0) tr.AddRange(down ? new[] { s, s + k, s + k + 1 } : new[] { s, s + k + 1, s + k });
            }
        }

        public void Torus(Material m, Vector3 c, float R, float r, int seg = 48, int mseg = 8, float a0 = 0, float a1 = 360, Quaternion? rot = null)
        {
            var pts = new List<Vector3>(); var q = rot ?? Quaternion.identity;
            for (int k = 0; k <= seg; k++) { float a = (a0 + (a1 - a0) * k / seg) * Mathf.Deg2Rad; pts.Add(c + q * new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R)); }
            Tube(m, pts, r, mseg, q * Vector3.up);
        }

        /// <summary>Round tube along points.</summary>
        public void Tube(Material m, IList<Vector3> pts, float r, int seg = 6, Vector3? upHint = null, System.Func<float, float> radius = null)
        {
            var tr = Tri(m); int s0 = _v.Count; float len = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var d = (i == 0 ? pts[1] - pts[0] : i == pts.Count - 1 ? pts[i] - pts[i - 1] : pts[i + 1] - pts[i - 1]).normalized;
                if (i > 0) len += Vector3.Distance(pts[i], pts[i - 1]);
                var up = upHint ?? Vector3.up; if (Mathf.Abs(Vector3.Dot(up, d)) > 0.95f) up = Vector3.right;
                var x = Vector3.Cross(up, d).normalized; var y = Vector3.Cross(d, x);
                float rr = radius != null ? r * radius(i / (float)(pts.Count - 1)) : r;
                for (int k = 0; k <= seg; k++)
                {
                    float a = k * Mathf.PI * 2 / seg; var n = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                    Vert(pts[i] + n * rr, n, new Vector2(k / (float)seg * r * 6.28f, len));
                }
            }
            int w = seg + 1;
            for (int i = 0; i + 1 < pts.Count; i++)
                for (int k = 0; k < seg; k++)
                {
                    int a = s0 + i * w + k;
                    tr.AddRange(new[] { a, a + 1, a + w + 1, a, a + w + 1, a + w });
                }
        }

        public void Sphere(Material m, Vector3 c, float r, int seg = 14, float squash = 1f)
        {
            int rows = Mathf.Max(5, seg / 2); var prof = new Vector2[rows + 1];
            for (int i = 0; i <= rows; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / rows; prof[i] = new Vector2(Mathf.Max(0.0001f, Mathf.Cos(a) * r), Mathf.Sin(a) * r * squash); }
            Lathe(m, c, prof, seg);
        }

        /// <summary>A leaf: a folded, slightly drooping blade from p in direction d.</summary>
        public void Blade(Material m, Vector3 p, Vector3 d, float len, float width, float droop)
        {
            const int S = 4; var side = Vector3.Cross(Vector3.up, d).normalized; if (side.sqrMagnitude < 0.1f) side = Vector3.right;
            int s0 = _v.Count;
            for (int i = 0; i <= S; i++)
            {
                float t = i / (float)S; float w = width * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.18f, 1f, t)) * 0.5f;
                var c = p + d * (len * t) + Vector3.down * (droop * len * t * t);
                var n = Vector3.Cross(d, side).normalized; if (n.y < 0) n = -n;
                Vert(c - side * w + Vector3.up * w * 0.35f, n, new Vector2(0, t)); Vert(c, n, new Vector2(0.5f, t)); Vert(c + side * w + Vector3.up * w * 0.35f, n, new Vector2(1, t));
            }
            var tr = Tri(m);
            for (int i = 0; i < S; i++)
                for (int k = 0; k < 2; k++)
                { int a = s0 + i * 3 + k; tr.AddRange(new[] { a, a + 3, a + 4, a, a + 4, a + 1 }); }
        }

        /// <summary>A musical note (head, stem, flag) standing in the plane x/y of the current matrix.</summary>
        public void Note(Material m, Vector3 p, float s, int kind)
        {
            void Head(Vector3 c) => Lathe(m, c, new[] { new Vector2(0.001f, -0.3f), new Vector2(0.6f, -0.18f), new Vector2(0.8f, 0), new Vector2(0.6f, 0.18f), new Vector2(0.001f, 0.3f) }.Select(q => q * s * 0.32f).ToArray(), 14, true, 0, 360, false, -1, Quaternion.Euler(90, 0, 0));
            Head(p); Box(m, p + new Vector3(s * 0.23f, s * 0.75f, 0), new Vector3(s * 0.07f, s * 1.5f, s * 0.07f));
            if (kind == 1)
            {
                var q = p + new Vector3(s * 0.9f, s * 0.12f, 0); Head(q); Box(m, q + new Vector3(s * 0.23f, s * 0.75f, 0), new Vector3(s * 0.07f, s * 1.5f, s * 0.07f));
                Box(m, p + new Vector3(s * 0.68f, s * 1.5f, 0), new Vector3(s * 1.0f, s * 0.2f, s * 0.08f), Quaternion.Euler(0, 0, 7.6f));
            }
            else if (kind == 2)
                Tube(m, new[] { new Vector3(0.23f, 1.5f), new Vector3(0.42f, 1.22f), new Vector3(0.58f, 1.0f), new Vector3(0.5f, 0.7f) }.Select(v => p + v * s).ToList(), s * 0.06f, 5);
        }

        /// <summary>Overrides the UVs of the last vertices added (e.g. the last Quad).</summary>
        public void SetLastUV(params Vector2[] uv) { for (int i = 0; i < uv.Length; i++) _uv[_uv.Count - uv.Length + i] = uv[i]; }

        static string _assetPath;
        /// <summary>Start a fresh mesh container asset for this rebuild.</summary>
        public static void BeginAssets()
        {
            _assetPath = MWBBlenderLook.Dir + "/DecorMeshes.asset";
            Directory.CreateDirectory(MWBBlenderLook.Dir);
            AssetDatabase.DeleteAsset(_assetPath);
            var holder = ScriptableObject.CreateInstance<MWBMeshHolder>(); holder.name = "DecorMeshes";
            AssetDatabase.CreateAsset(holder, _assetPath);
        }
        public static void Store(Mesh m) => AssetDatabase.AddObjectToAsset(m, _assetPath);

        public GameObject Build(Transform parent, string name, bool gi = true, bool shadows = true, bool store = true)
        {
            var mesh = new Mesh { name = name, indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _uv);
            mesh.subMeshCount = _order.Count;
            for (int i = 0; i < _order.Count; i++) mesh.SetTriangles(_t[_order[i]], i);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            if (gi) Unwrapping.GenerateSecondaryUVSet(mesh);
            if (store) Store(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (parent) { var ls = parent.lossyScale; go.transform.localScale = new Vector3(1 / ls.x, 1 / ls.y, 1 / ls.z); }
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = _order.ToArray();
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (gi) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            foreach (var (c, s, q) in _cols)
            {
                var cg = new GameObject("Col"); cg.transform.SetParent(go.transform, false);
                cg.transform.SetPositionAndRotation(c, q); cg.AddComponent<BoxCollider>().size = s;
            }
            return go;
        }
    }
}
