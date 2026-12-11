using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>
    /// Brings back parts of the Blender look that the FBX export cannot carry:
    /// - yurt felt (dome + felt wall) is single-sided with outward normals, so it was culled (black) from inside;
    /// - the Vietnam floor uses a procedural brick node in Blender, which exports as flat grey;
    /// - pad rings export with white-hot emission instead of their room colours.
    /// </summary>
    public static class MWBBlenderLook
    {
        internal const string Dir = "Assets/MusicWithoutBorders/Generated";

        static readonly Dictionary<string, Color> PadColors = new Dictionary<string, Color>
        {
            { "KR", new Color(1f, 0.18f, 0.12f) }, { "KZ", new Color(0.1f, 0.95f, 0.75f) }, { "VN", new Color(0.62f, 0.25f, 1f) },
        };

        static string Key(Material m)
        {
            var k = m.name.Replace(" (Instance)", "");
            return k.Substring(k.LastIndexOf('-') + 1);
        }

        public static void Apply(GameObject room)
        {
            Directory.CreateDirectory(Dir);
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    var key = Key(m);
                    if (key == "felt_white" && mf && mf.sharedMesh)
                    {
                        mf.sharedMesh = SaveMesh(DoubleSided(mf.sharedMesh), r.name + "_2sided");
                        var mc = r.GetComponent<MeshCollider>();
                        if (mc) mc.sharedMesh = mf.sharedMesh;
                    }
                    else if (key == "terracotta" && mf && mf.sharedMesh)
                    {
                        mf.sharedMesh = SaveMesh(WorldUV(mf.sharedMesh, r.transform, 1.6f), r.name + "_tiles");
                        mats[i] = Derived(m, "terracotta_tiles", t =>
                        {
                            t.SetTexture("_BaseMap", TileTexture());
                            t.SetColor("_BaseColor", Color.white);
                            t.SetFloat("_Smoothness", 0.35f);
                        });
                        changed = true;
                    }
                    else if (key.StartsWith("padglow_") && PadColors.TryGetValue(key.Substring(8), out var pc))
                    {
                        mats[i] = Derived(m, key, t =>
                        {
                            t.SetColor("_BaseColor", pc);
                            t.EnableKeyword("_EMISSION");
                            t.SetColor("_EmissionColor", pc.linear * 2.5f);
                            t.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        });
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static Material Derived(Material src, string name, System.Action<Material> setup)
        {
            var path = $"{Dir}/{name}.mat";
            var t = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (t == null) { t = new Material(src); AssetDatabase.CreateAsset(t, path); }
            else { t.shader = src.shader; t.CopyPropertiesFromMaterial(src); }
            setup(t);
            EditorUtility.SetDirty(t);
            return t;
        }

        internal static Mesh SaveMesh(Mesh mesh, string name)
        {
            var path = $"{Dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>Original faces plus a reversed copy with flipped normals, so the inside is lit correctly too.</summary>
        static Mesh DoubleSided(Mesh src)
        {
            var v = src.vertices; var n = src.normals; var uv = src.uv; int c = v.Length;
            var v2 = new Vector3[c * 2]; var n2 = new Vector3[c * 2];
            Vector2[] uv2 = uv != null && uv.Length == c ? new Vector2[c * 2] : null;
            for (int i = 0; i < c; i++)
            {
                v2[i] = v2[i + c] = v[i];
                var nn = n != null && n.Length == c ? n[i] : Vector3.up;
                n2[i] = nn; n2[i + c] = -nn;
                if (uv2 != null) uv2[i] = uv2[i + c] = uv[i];
            }
            var m = new Mesh { indexFormat = c * 2 > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.vertices = v2; m.normals = n2;
            if (uv2 != null) m.uv = uv2;
            m.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                var t2 = new int[t.Length * 2];
                for (int i = 0; i < t.Length; i += 3)
                {
                    t2[i] = t[i]; t2[i + 1] = t[i + 1]; t2[i + 2] = t[i + 2];
                    int j = t.Length + i;
                    t2[j] = t[i] + c; t2[j + 1] = t[i + 2] + c; t2[j + 2] = t[i + 1] + c;
                }
                m.SetTriangles(t2, s);
            }
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>Copy of the mesh with UVs from world X/Z (metres / tile), like Blender's object-space brick texture.</summary>
        static Mesh WorldUV(Mesh src, Transform tr, float metresPerRepeat)
        {
            var m = Object.Instantiate(src);
            var v = m.vertices; var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var w = tr.TransformPoint(v[i]);
                uv[i] = new Vector2(w.x, w.z) / metresPerRepeat;
            }
            m.uv = uv;
            m.RecalculateTangents();
            return m;
        }

        /// <summary>2 x 2 terracotta tiles with mortar, colours from rooms.py (mat_tiles "terracotta").</summary>
        static Texture2D TileTexture()
        {
            var path = $"{Dir}/terracotta_tiles.png";
            if (!File.Exists(path))
            {
                const int size = 256, tile = 128, mortar = 2;
                var c1 = new Color(0.66f, 0.30f, 0.17f); var c2 = new Color(0.58f, 0.25f, 0.14f); var cm = new Color(0.35f, 0.22f, 0.15f);
                var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
                var rnd = new System.Random(7);
                var tileCol = new[] { c1, c2, c2, c1 };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int lx = x % tile, ly = y % tile;
                        bool m = lx < mortar || ly < mortar || lx >= tile - mortar || ly >= tile - mortar;
                        var c = m ? cm : tileCol[(y / tile) * 2 + x / tile];
                        float j = 1f + ((float)rnd.NextDouble() - 0.5f) * 0.05f;
                        tex.SetPixel(x, y, new Color(c.r * j, c.g * j, c.b * j));
                    }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
