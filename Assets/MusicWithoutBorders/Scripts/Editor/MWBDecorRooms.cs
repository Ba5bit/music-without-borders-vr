using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using MusicWithoutBorders;
using Mats = MusicWithoutBorders.EditorTools.MWBMats;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>The three country rooms: ceilings, props, story screens, and fixes to the Divine Bell frame and the moon lute's stand.</summary>
    public static partial class MWBDecor
    {
        // ------------------------------------------------------------------ the Divine Bell's frame
        /// <summary>The striking log used to run straight through the right-hand post. Widen the frame so the whole log swings freely between bell and post.</summary>
        static void BellFrame(Transform kr)
        {
            var bell = Find(kr, "KR_Bell");
            if (!bell) return;
            const float postX = 2.62f;
            float cx = B(Find(bell, "KR_Bell_Bell") ?? bell).center.x;
            foreach (var t in bell.GetComponentsInChildren<Transform>(true))
            {
                var r = t.GetComponent<Renderer>(); if (!r) continue;
                if (t.name.StartsWith("KR_Bell_Post") || t.name.StartsWith("KR_Bell_Foot"))
                {
                    float x = r.bounds.center.x;
                    t.position += Vector3.right * (cx + (x > cx ? postX : -postX) - x);
                }
                else if (t.name == "KR_Bell_Beam" || t.name == "KR_Bell_Beam2")
                {
                    float want = (postX + (t.name == "KR_Bell_Beam" ? 0.35f : 0.22f)) * 2f;
                    int axis = 0; float best = -1; // stretch along whichever local axis runs along world X
                    for (int i = 0; i < 3; i++) { var a = Vector3.zero; a[i] = 1; float d = Mathf.Abs(t.TransformDirection(a).x); if (d > best) { best = d; axis = i; } }
                    var ls = t.localScale; ls[axis] *= want / r.bounds.size.x; t.localScale = ls;
                    t.position += Vector3.right * (cx - r.bounds.center.x);
                }
            }
            var body = Find(bell, "KR_Bell_Bell"); // so you can point at the bell itself to ring it
            if (body && !body.GetComponent<Collider>()) body.gameObject.AddComponent<MeshCollider>();
            // knee braces so the wide frame still looks like it can carry the bell
            var post = Find(bell, "KR_Bell_Post0") ?? Find(bell, "KR_Bell_Post1");
            if (!post) return;
            var m = new MWBMesh(); var pr = post.GetComponent<Renderer>();
            foreach (int s in new[] { -1, 1 })
                m.Box(pr.sharedMaterial, V(cx + s * (postX - 0.36f), 2.2f, pr.bounds.center.z), V(0.13f, 0.95f, 0.13f), Quaternion.Euler(0, 0, s * 45f));
            m.Build(bell, "KR_Bell_Braces");
        }

        // ------------------------------------------------------------------ Kazakhstan
        static void Kazakhstan(Transform room)
        {
            var c = V(-13.7f, 0, 0);
            var carpet = Find(room, "KZ_Carpet0"); if (carpet) carpet.GetComponent<Renderer>().enabled = false;
            var m = new MWBMesh();
            m.At(c + V(0, 0.026f, 0), 90f); m.Disc(Mats.Lit("rug_kz", Color.white, "T_Rug_KZ", 1f, 0.05f), Vector3.zero, 3.5f, 96); m.M = Matrix4x4.identity;
            m.Build(room, "KZ_Rug", true, false);

            // woven bands (baskur) that tie the roof poles together
            m = new MWBMesh();
            var band = Mats.Lit("baskur", Color.white, "T_Runner", 1f, 0.08f, 0, 0, null, true);
            float RoofR(float y) => 4.5f + (0.85f - 4.5f) * (y - 1.9f) / 2.7f - 0.07f;
            foreach (var (y, h, rep) in new[] { (2.02f, 0.30f, 26f), (3.1f, 0.24f, 18f) })
            {
                const int n = 96;
                for (int k = 0; k < n; k++)
                {
                    float a0 = k * 360f / n, a1 = a0 + 360f / n, v0 = k * rep / n, v1 = (k + 1) * rep / n; // the runner's pattern turned sideways
                    m.Quad(band, c + Polar(RoofR(y), a1, y), c + Polar(RoofR(y + h), a1, y + h), c + Polar(RoofR(y + h), a0, y + h), c + Polar(RoofR(y), a0, y));
                    m.SetLastUV(new Vector2(0, v1), new Vector2(1, v1), new Vector2(1, v0), new Vector2(0, v0));
                }
            }
            m.Build(room, "KZ_Baskur", true, false);
            m = new MWBMesh(); m.Disc(Mats.Lit("sky_disc", Color.white, "T_Sky", 1f, 0, 0, 1.25f, Color.white), c + V(0, 4.96f, 0), 1.35f, 40, true);
            m.Build(room, "KZ_SkyDisc", true, false);

            // low tables with tea bowls and felt cushions, quilts on the chests, hanging lamps
            m = new MWBMesh();
            var red = Mats.Lit("korpe_red", new Color(0.55f, 0.09f, 0.10f), "T_Fabric", 0.25f, 0.08f); var teal = Mats.Lit("korpe_teal", new Color(0.08f, 0.36f, 0.34f), "T_Fabric", 0.25f, 0.08f); var och = Mats.Lit("korpe_ochre", new Color(0.72f, 0.47f, 0.14f), "T_Fabric", 0.25f, 0.08f);
            var china = Mats.Lit("china", new Color(0.92f, 0.92f, 0.9f), null, 1, 0.7f);
            foreach (int s in new[] { -1, 1 })
            {
                m.At(c + V(-0.35f, 0, s * 3.3f), s * 8f);
                m.Cyl(Remap("sandyk"), V(0, 0.27f, 0), 0.42f, 0.04f, 36); m.Torus(Mats.Brass, V(0, 0.29f, 0), 0.42f, 0.01f, 40, 6);
                for (int k = 0; k < 4; k++) m.Cyl(Mats.WalnutDark, Polar(0.26f, k * 90 + 45), 0.03f, 0.27f, 10, 0.04f);
                m.Col(V(0, 0.15f, 0), V(0.7f, 0.3f, 0.7f));
                for (int k = 0; k < 4; k++) m.Lathe(china, Polar(0.26f, k * 90 + 20, 0.31f), new[] { P(0.02f, 0), P(0.03f, 0.005f), P(0.055f, 0.045f), P(0.06f, 0.055f), P(0.05f, 0.045f), P(0.001f, 0.015f) }, 16);
                m.Lathe(Mats.Brass, V(0, 0.31f, 0), new[] { P(0.06f, 0), P(0.09f, 0.04f), P(0.095f, 0.1f), P(0.06f, 0.17f), P(0.035f, 0.2f), P(0.04f, 0.22f), P(0.001f, 0.25f) }, 20);
                m.Tube(Mats.Brass, new[] { V(0.08f, 0.37f, 0), V(0.15f, 0.42f, 0), V(0.17f, 0.5f, 0) }, 0.014f, 8);
                int ci = 0; foreach (var (x, z) in new[] { (-0.72f, 0f), (0.72f, 0f), (0f, s * 0.62f) }) m.Box(new[] { red, teal, och }[ci++], V(x, 0.09f, z), V(0.5f, 0.12f, 0.5f), Quaternion.Euler(0, 6, 0), 0.045f);
                m.At(c + V(1.0f, 0.73f, s * 3.8f), s * -15f);
                for (int k = 0; k < 4; k++) m.Box(new[] { teal, och, red, teal }[k], V(0, 0.06f + k * 0.11f, 0), V(0.95f - k * 0.05f, 0.11f, 0.44f), null, 0.045f);
                m.M = Matrix4x4.identity;
            }
            foreach (float a in new[] { 60f, 120f, 240f, 300f })
            {
                var p = c + Polar(2.75f, a, 2.5f); m.Rod(Mats.Black, p + V(0, 0.17f, 0), p + V(0, 0.75f, 0), 0.004f, 5);
                m.Lathe(Mats.Brass, p, new[] { P(0.001f, -0.15f), P(0.05f, -0.13f), P(0.06f, -0.1f) }, 16); m.Sphere(Mats.Glow, p, 0.085f, 14, 1.15f); m.Lathe(Mats.Brass, p, new[] { P(0.075f, 0.07f), P(0.03f, 0.14f), P(0.001f, 0.18f) }, 16);
                for (int k = 0; k < 8; k++) { float kk = k * 45; m.Tube(Mats.Brass, Enumerable.Range(0, 7).Select(i => { float t = -1.1f + i * 2.2f / 6; return p + Polar(0.092f * Mathf.Cos(t), kk, 0.105f * Mathf.Sin(t)); }).ToList(), 0.004f, 4); }
            }
            m.Build(room, "KZ_Props");
            Story(room, "KZ", V(-17.15f, 0, 0), V(1, 0, 0), Remap("sandyk"));
        }

        // ------------------------------------------------------------------ Korea
        static void Korea(Transform room)
        {
            var wood = Remap("hanok_wood");
            var m = new MWBMesh();
            var tile = Mats.Lit("dancheong", Color.white, "T_Dancheong", 1f, 0.25f);
            var red = Mats.Lit("dan_red", new Color(0.55f, 0.13f, 0.09f), "T_Wood", 0.8f, 0.35f); var green = Mats.Lit("dan_green", new Color(0.10f, 0.36f, 0.30f), "T_Wood", 0.8f, 0.35f);
            // coffered ceiling painted with dancheong lotus medallions
            const int N = 6; const float cell = 9f / N, x0 = -4.5f, z0 = 9.2f;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    float xa = x0 + i * cell, za = z0 + j * cell;
                    m.Quad(tile, V(xa, 4.4f, za), V(xa + cell, 4.4f, za), V(xa + cell, 4.4f, za + cell), V(xa, 4.4f, za + cell), new Rect(0, 0, 1, 1));
                }
            for (int i = 0; i <= N; i++)
            {
                m.Box(red, V(x0 + i * cell, 4.3f, 13.7f), V(0.16f, 0.22f, 9f)); m.Box(green, V(x0 + i * cell, 4.2f, 13.7f), V(0.10f, 0.05f, 9f));
                m.Box(red, V(0, 4.3f, z0 + i * cell), V(9f, 0.22f, 0.16f)); m.Box(green, V(0, 4.2f, z0 + i * cell), V(9f, 0.05f, 0.10f));
            }
            for (int i = 1; i < N; i++) for (int j = 1; j < N; j++) m.Cyl(Mats.Brass, V(x0 + i * cell, 4.15f, z0 + j * cell), 0.07f, 0.04f, 16, 0.09f);
            m.Build(room, "KR_CeilCoffers");

            m = new MWBMesh();
            // six-panel folding screen behind the bell
            for (int k = 0; k < 6; k++)
            {
                m.At(V(-2.0f + (k + 0.5f) * 0.667f, 0, 17.72f), k % 2 == 0 ? 13f : -13f);
                m.Quad(Poster("P_KRScreen"), V(-0.3f, 0.35f, -0.03f), V(-0.3f, 2.0f, -0.03f), V(0.3f, 2.0f, -0.03f), V(0.3f, 0.35f, -0.03f), new Rect(k / 6f, 0, 1 / 6f, 1));
                m.Box(red, V(0, 1.07f, 0), V(0.66f, 2.06f, 0.04f), null, 0.006f); foreach (float y in new[] { 0.2f, 2.05f }) m.Box(Mats.Brass, V(0, y, -0.015f), V(0.62f, 0.012f, 0.02f));
            }
            m.M = Matrix4x4.identity;
            m.Col(V(0, 1f, 17.72f), V(4.1f, 2f, 0.3f));
            // cheongsachorong: silk lanterns, red over blue
            var lr = Mats.Lit("silk_red", new Color(0.8f, 0.10f, 0.08f), null, 1, 0.2f, 0, 0.9f, new Color(1f, 0.24f, 0.12f)); var lb = Mats.Lit("silk_blue", new Color(0.08f, 0.18f, 0.55f), null, 1, 0.2f, 0, 0.7f, new Color(0.18f, 0.34f, 1f));
            foreach (var (x, z) in new[] { (-3.0f, 11.0f), (3.0f, 11.0f), (-3.4f, 16.6f), (3.4f, 16.6f), (0f, 10.4f) })
            {
                var p = V(x, 3.05f, z); m.Rod(Mats.Black, p + V(0, 0.34f, 0), V(x, 4.2f, z), 0.005f, 5);
                m.Cyl(lr, p, 0.16f, 0.34f, 18); m.Cyl(lb, p + V(0, -0.26f, 0), 0.16f, 0.26f, 18);
                foreach (float y in new[] { -0.26f, 0f, 0.34f }) m.Torus(Mats.Brass, p + V(0, y, 0), 0.16f, 0.012f, 24, 5);
                m.Rod(Mats.RedCloth, p + V(0, -0.6f, 0), p + V(0, -0.27f, 0), 0.012f, 6); m.Cyl(Mats.RedCloth, p + V(0, -0.74f, 0), 0.02f, 0.14f, 8, 0.008f);
            }
            // celadon vases on stands, floor cushions, plants
            var celadon = Mats.Lit("celadon", new Color(0.45f, 0.62f, 0.54f), null, 1, 0.82f);
            foreach (var (x, z, t) in new[] { (-3.75f, 17.3f, 0), (3.75f, 17.3f, 1), (3.8f, 10.0f, 2) })
            {
                var p = V(x, 0, z); m.Solid(wood, p + V(0, 0.36f, 0), V(0.42f, 0.04f, 0.42f)); foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) m.Box(wood, p + V(sx * 0.17f, 0.17f, sz * 0.17f), V(0.04f, 0.34f, 0.04f));
                m.Lathe(celadon, p + V(0, 0.38f, 0), t == 1 ? new[] { P(0.09f, 0), P(0.18f, 0.1f), P(0.2f, 0.2f), P(0.15f, 0.31f), P(0.08f, 0.35f), P(0.09f, 0.38f) }
                    : new[] { P(0.08f, 0), P(0.09f, 0.1f), P(0.14f, 0.28f), P(0.16f, 0.36f), P(0.12f, 0.45f), P(0.04f, 0.5f), P(0.055f, 0.55f) }, 28);
            }
            var cush = Mats.Lit("bangseok", new Color(0.50f, 0.12f, 0.20f), "T_Fabric", 0.25f, 0.1f); var cush2 = Mats.Lit("bangseok2", new Color(0.12f, 0.24f, 0.42f), "T_Fabric", 0.25f, 0.1f);
            int q = 0; foreach (var (x, z) in new[] { (-1.75f, 13.9f), (-1.75f, 14.7f), (1.75f, 13.9f) }) { m.Box(q++ % 2 == 0 ? cush : cush2, V(x, 0.07f, z), V(0.56f, 0.1f, 0.56f), Quaternion.Euler(0, 8, 0), 0.045f); m.Torus(Mats.Brass, V(x, 0.12f, z), 0.1f, 0.006f, 24, 5); }
            Planter(m, V(3.9f, 0, 15.6f), 1.1f, true, 21); Planter(m, V(-3.9f, 0, 15.9f), 1.0f, true, 22);
            m.Build(room, "KR_Props");
            Story(room, "KR", V(-3.95f, 0, 11.2f), V(1, 0, 0.1f), wood);
        }

        // ------------------------------------------------------------------ Vietnam
        static void Vietnam(Transform room)
        {
            var wood = Remap("viet_column");
            var m = new MWBMesh();
            var panel = Mats.Lit("lacquer_panel", Color.white, "T_Lacquer", 1f, 0.5f);
            // gold-on-lacquer panels between the beams, gold-edged purlins across
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 6; j++)
                {
                    float xa = 9.2f + i * 1.8f, za = -4.5f + j * 1.5f;
                    m.Quad(panel, V(xa, 4.36f, za), V(xa + 1.8f, 4.36f, za), V(xa + 1.8f, 4.36f, za + 1.5f), V(xa, 4.36f, za + 1.5f), new Rect(0, 0, 1, 1));
                }
            for (int j = 0; j <= 6; j++) { float z = -4.5f + j * 1.5f; m.Box(wood, V(13.7f, 4.24f, z), V(9f, 0.22f, 0.14f)); m.Box(Mats.Brass, V(13.7f, 4.12f, z), V(9f, 0.02f, 0.05f), null, 0); }
            foreach (var (x, z) in new[] { (10.9f, 3.3f), (10.9f, -3.3f), (14.9f, 3.3f), (14.9f, -3.3f), (16.7f, 1.6f), (16.7f, -1.6f) })
            { m.Box(wood, V(x, 4.08f, z), V(0.9f, 0.14f, 0.2f)); m.Box(wood, V(x, 3.96f, z), V(0.6f, 0.12f, 0.2f)); m.Torus(Mats.Brass, V(x, 3.86f, z), 0.18f, 0.022f, 28, 6); }
            m.Build(room, "VN_CeilPanels");

            // silk lanterns of Hoi An in several colours
            m = new MWBMesh();
            var silks = new[] { (new Color(0.85f, 0.12f, 0.08f), new Color(1f, 0.25f, 0.12f)), (new Color(0.95f, 0.62f, 0.12f), new Color(1f, 0.6f, 0.15f)), (new Color(0.45f, 0.18f, 0.75f), new Color(0.6f, 0.28f, 1f)), (new Color(0.85f, 0.25f, 0.45f), new Color(1f, 0.32f, 0.5f)), (new Color(0.1f, 0.5f, 0.4f), new Color(0.2f, 0.9f, 0.65f)) };
            int li = 0;
            foreach (var (x, z, y, s) in new[] { (12.2f, 2.2f, 3.15f, 1f), (12.2f, -2.2f, 3.15f, 1f), (15.5f, 1.2f, 3.2f, 1f), (15.5f, -1.2f, 3.2f, 1f), (11.4f, 0.9f, 3.45f, 0.8f), (11.4f, -0.9f, 3.45f, 0.8f), (14.0f, 0.0f, 3.5f, 0.85f), (13.3f, 3.4f, 3.3f, 0.8f), (13.3f, -3.2f, 3.3f, 0.8f), (17.2f, 3.2f, 3.2f, 0.9f), (17.2f, -3.2f, 3.2f, 0.9f) })
            {
                var (cb, ce) = silks[li % 5]; var mat = Mats.Lit("silk_vn" + (li % 5), cb, "T_Fabric", 0.2f, 0.15f, 0, 1.0f, ce); li++;
                var p = V(x, y, z); m.Rod(Mats.Black, p + V(0, 0.26f * s, 0), V(x, 4.3f, z), 0.004f, 5);
                var shape = new List<Vector2>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; shape.Add(P((0.07f + 0.17f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f))) * s, (-0.24f + 0.48f * t) * s)); }
                m.Lathe(mat, p, shape.ToArray(), 16);
                for (int k = 0; k < 8; k++) { float kk = k * 45; m.Tube(Mats.Brass, shape.Select(v => p + Polar(v.x + 0.002f, kk, v.y)).ToList(), 0.004f, 4); }
                foreach (int e in new[] { -1, 1 }) m.Cyl(Mats.WalnutDark, p + V(0, e * 0.24f * s - 0.02f, 0), 0.075f * s, 0.04f, 14);
                m.Rod(Mats.RedCloth, p + V(0, -0.36f * s, 0), p + V(0, -0.26f * s, 0), 0.005f, 5); m.Cyl(Mats.RedCloth, p + V(0, -0.58f * s, 0), 0.028f * s, 0.22f * s, 10, 0.012f);
            }
            m.Build(room, "VN_SilkLamps", true, false);

            m = new MWBMesh();
            // bamboo in pots, blue-and-white vases, conical hats on the wall, lotus in the pond
            Planter(m, V(9.9f, 0, 3.8f), 1.6f, true, 31); Planter(m, V(9.9f, 0, -3.9f), 1.5f, true, 32); Planter(m, V(17.6f, 0, 3.9f), 1.5f, true, 33); Planter(m, V(17.6f, 0, -3.9f), 1.4f, false, 34);
            var blue = Mats.Lit("china_blue", new Color(0.16f, 0.26f, 0.55f), null, 1, 0.8f); var china = Mats.Lit("china", new Color(0.92f, 0.92f, 0.9f), null, 1, 0.7f);
            foreach (int s in new[] { -1, 1 })
            {
                var p = V(17.6f, 0, s * 2.4f); m.Solid(wood, p + V(0, 0.2f, 0), V(0.4f, 0.4f, 0.4f), null, 0.015f);
                m.Lathe(china, p + V(0, 0.4f, 0), new[] { P(0.09f, 0), P(0.12f, 0.1f), P(0.17f, 0.3f), P(0.15f, 0.42f), P(0.06f, 0.52f), P(0.08f, 0.6f) }, 28);
                foreach (var (y, r) in new[] { (0.46f, 0.105f), (0.66f, 0.16f), (0.83f, 0.15f), (0.92f, 0.062f) }) m.Torus(blue, p + V(0, y, 0), r, 0.014f, 32, 6);
            }
            var straw = Mats.Lit("straw", new Color(0.82f, 0.68f, 0.42f), "T_Fabric", 0.15f, 0.15f, 0, 0, null, true);
            foreach (var (x, y) in new[] { (15.9f, 2.3f), (16.4f, 1.9f), (16.75f, 2.45f) }) m.Lathe(straw, V(x, y, 4.42f), new[] { P(0.23f, 0), P(0.001f, 0.16f) }, 28, true, 0, 360, false, -1, Quaternion.Euler(-90, 0, 0));
            var pink = Mats.Lit("lotus_pink", new Color(0.92f, 0.55f, 0.62f), null, 1, 0.3f, 0, 0, null, true); var stalk = Mats.Lit("stalk", new Color(0.30f, 0.42f, 0.16f), null, 1, 0.35f);
            var rnd = new System.Random(6); float R() => (float)rnd.NextDouble();
            for (int k = 0; k < 9; k++)
            {
                var p = V(11.7f + k * 0.54f, 0.15f, -3.9f + (R() - 0.5f) * 0.45f);
                float hh = 0.4f + R() * 0.3f; m.Rod(stalk, p, p + V(0, hh, 0), 0.007f, 5); p.y += hh;
                if (k % 2 == 0) for (int r2 = 0; r2 < 2; r2++) for (int a = 0; a < 7; a++) m.Blade(pink, p, Polar(1, a * 51.4f + r2 * 25, r2 == 0 ? 0.8f : 2f).normalized, 0.13f - r2 * 0.025f, 0.07f, -0.25f);
                else m.Lathe(Mats.Leaf, p, new[] { P(0.001f, 0), P(0.1f, 0.03f), P(0.18f, 0.05f) }, 18);
            }
            m.Build(room, "VN_Props");

            // ---- moon lute: a proper stand, so it no longer balances on its rim
            var model = Find(room, "VN_DanNguyet_Model");
            if (model)
            {
                var b = B(model); var v = MWBSeams.VisitorDir(b.center, "VN_DanNguyet"); var side = Vector3.Cross(Vector3.up, v);
                var st = new MWBMesh(); var foot = V(b.center.x, b.min.y, b.center.z);
                foreach (int s in new[] { -1, 1 }) { st.Rod(Mats.WalnutDark, foot + side * (s * 0.2f) - v * 0.16f, foot + side * (s * 0.05f) - v * 0.07f + V(0, 0.95f, 0), 0.014f); st.Rod(Mats.WalnutDark, foot + side * (s * 0.16f) - v * 0.15f + V(0, 0.07f, 0), foot + side * (s * 0.14f) + v * 0.1f + V(0, 0.09f, 0), 0.013f); }
                st.Rod(Mats.Brass, foot + side * 0.07f - v * 0.07f + V(0, 0.95f, 0), foot - side * 0.07f - v * 0.07f + V(0, 0.95f, 0), 0.012f); st.Rod(Mats.WalnutDark, foot + side * 0.16f - v * 0.12f + V(0, 0.4f, 0), foot - side * 0.16f - v * 0.12f + V(0, 0.4f, 0), 0.01f);
                st.Build(room, "VN_DanNguyet_Stand");
            }
            Story(room, "VN", V(12.9f, 0, 4.05f), V(0, 0, -1), wood);
        }

        // ------------------------------------------------------------------ story screens
        /// <summary>A free-standing screen with a slideshow about the country's music (StoryKiosk builds its UI at runtime).</summary>
        static void Story(Transform room, string id, Vector3 pos, Vector3 facing, Material wood)
        {
            facing.y = 0; facing.Normalize();
            var m = new MWBMesh(); m.At(pos, Quaternion.LookRotation(-facing)); // local -z faces the visitor
            const float W = 1.76f, H = 1.1f, Y = 1.5f;
            m.Box(Mats.Black, V(0, Y, 0), V(W, H, 0.05f), null, 0.01f);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (W / 2 + 0.05f);
                m.Box(wood, V(x, Y - 0.1f, 0), V(0.11f, H + 0.42f, 0.11f), null, 0.015f); m.Box(wood, V(x, 0.4f, 0), V(0.11f, 0.8f, 0.11f), null, 0.015f);
                m.Box(wood, V(x, 0.05f, 0), V(0.18f, 0.1f, 0.6f), null, 0.015f); m.Sphere(Mats.Brass, V(x, Y + H / 2 + 0.16f, 0), 0.05f, 14);
                m.Box(wood, V(0, Y + s * (H / 2 + 0.05f), 0), V(W + 0.25f, 0.1f, 0.12f), null, 0.015f);
            }
            m.Box(wood, V(0, 0.2f, 0), V(W, 0.06f, 0.06f));
            m.Box(Mats.Lit("story_" + id, PadColor(id), null, 1, 0.3f, 0, 1.4f), V(0, Y - H / 2 - 0.005f, -0.04f), V(W, 0.012f, 0.02f), null, 0);
            m.Col(V(0, 1.1f, 0.04f), V(W + 0.3f, 2.2f, 0.1f));
            m.Build(room, "Story_" + id);
            var go = new GameObject("StoryKiosk_" + id);
            go.transform.SetParent(room, true);
            go.transform.SetPositionAndRotation(pos + V(0, Y, 0) + facing * 0.034f, Quaternion.LookRotation(-facing));
            var ls = room.lossyScale; go.transform.localScale = V(1 / ls.x, 1 / ls.y, 1 / ls.z);
            var k = go.AddComponent<StoryKiosk>(); k.country = id; k.size = new Vector2(1.7f, 1.04f);
            var ps = go.AddComponent<PromptSpot>(); ps.range = 3f; ps.drop = 0.72f; ps.accent = PadColor(id); ps.lines = new[] { "TRIGGER|point at the screen and press" };
        }
    }
}
