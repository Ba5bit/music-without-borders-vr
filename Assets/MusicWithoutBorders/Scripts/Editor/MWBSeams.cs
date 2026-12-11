using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MusicWithoutBorders.EditorTools
{
    /// <summary>
    /// Makes the museum read as one closed building and keeps exhibits reachable:
    /// - a short connector closes the gap between the west corridor and the yurt door;
    /// - every rectangular room gets an inside-only dark shell, so slits between walls, beams and roofs
    ///   show a wall instead of the sky (invisible from outside, so the exterior still looks like Blender);
    /// - glass cases and the yurt's sun beam are removed so hands and rays reach the instruments;
    /// - the kobyz is turned to face the visitor.
    /// </summary>
    public static class MWBSeams
    {
        /// <summary>Run on the unpacked rooms before colliders/teleport floors are set up.</summary>
        public static void BeforeSetup(IDictionary<string, GameObject> roots)
        {
            foreach (var root in roots.Values)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true).ToArray())
                {
                    if (t == null) continue;
                    if (t.name.EndsWith("_Vitrine_Glass") || t.name.EndsWith("_Vitrine_Frame") || t.name == "KZ_SunBeam")
                        Object.DestroyImmediate(t.gameObject);
                }
            }
            if (roots.TryGetValue("Room_Kazakhstan", out var kz)) TurnKobyz(kz.transform);
            if (roots.TryGetValue("Hall_Stage_Foyer", out var hall) && roots.TryGetValue("Room_Kazakhstan", out kz)) YurtConnector(hall.transform, kz.transform);
        }

        /// <summary>Run after everything else, so the shells get no colliders or teleport areas.</summary>
        public static void AfterSetup(IDictionary<string, GameObject> roots)
        {
            var mat = ShellMaterial();
            if (roots.TryGetValue("Room_Korea", out var kr)) Shell(kr.transform, kr.transform, mat, "KR");
            if (roots.TryGetValue("Room_Vietnam", out var vn)) Shell(vn.transform, vn.transform, mat, "VN");
            if (roots.TryGetValue("Hall_Stage_Foyer", out var hall))
            {
                var foyer = Find(hall.transform, "Foyer");
                if (foyer) Shell(foyer, foyer, mat, "Foyer");
            }
        }

        static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        static void TurnKobyz(Transform room)
        {
            var kobyz = Find(room, "KZ_Kobyz");
            var model = Find(room, "KZ_Kobyz_Model");
            if (!kobyz || !model || !model.GetComponent<Renderer>()) return;
            var pivot = model.GetComponent<Renderer>().bounds.center;
            kobyz.RotateAround(pivot, Vector3.up, 180f);
        }

        static Material MatOf(Transform root, string name)
        {
            var t = Find(root, name);
            return t && t.GetComponent<Renderer>() ? t.GetComponent<Renderer>().sharedMaterial : null;
        }

        static void Box(Transform parent, string name, Vector3 centre, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            go.transform.localScale = size;
            if (m) go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>West corridor ends at x = -9.2; the yurt door (posts at z = ±1.83, lintel top 2.18) is at x = -9.59.</summary>
        static void YurtConnector(Transform hall, Transform kz)
        {
            var floor = Find(hall, "Corridor_W_Floor");
            var wallT = Find(hall, "Corridor_W_Wall1");
            var ceilT = Find(hall, "Corridor_W_Ceil");
            var post = Find(kz, "KZ_DoorPost1");
            if (!floor || !wallT || !ceilT || !post) { Debug.LogWarning("[MWB] Yurt connector skipped: corridor or door not found."); return; }
            var wall = wallT.GetComponent<Renderer>().sharedMaterial;
            var floorM = floor.GetComponent<Renderer>().sharedMaterial;
            var door = post.GetComponent<Renderer>().sharedMaterial;
            var fb = floor.GetComponent<Renderer>().bounds;     // corridor floor
            var wb = wallT.GetComponent<Renderer>().bounds;     // corridor side wall (+z)
            var cb = ceilT.GetComponent<Renderer>().bounds;     // corridor ceiling
            float xEnd = fb.min.x;                               // -9.2
            float xDoor = post.GetComponent<Renderer>().bounds.center.x; // -9.59
            float len = xEnd - xDoor + 0.12f;
            float cx = xEnd - len / 2f;
            float inner = wb.min.z;                              // 1.5
            float outer = wb.max.z;                              // 1.7
            float top = cb.max.y;                                // 3.5
            float lintelTop = Find(kz, "KZ_DoorLintel") ? Find(kz, "KZ_DoorLintel").GetComponent<Renderer>().bounds.max.y : 2.18f;
            var parent = new GameObject("Corridor_W_YurtConnector").transform;
            parent.SetParent(Find(hall, "Hall") ?? hall, true);
            Box(parent, "Corridor_W_ExtFloor", new Vector3(cx, fb.center.y, 0), new Vector3(len, fb.size.y, outer * 2f), floorM);
            Box(parent, "Corridor_W_ExtCeil", new Vector3(cx, cb.center.y, 0), new Vector3(len, cb.size.y, outer * 2f), wall);
            Box(parent, "Corridor_W_ExtWall1", new Vector3(cx, wb.center.y, (inner + outer) / 2f), new Vector3(len, wb.size.y, outer - inner), wall);
            Box(parent, "Corridor_W_ExtWall-1", new Vector3(cx, wb.center.y, -(inner + outer) / 2f), new Vector3(len, wb.size.y, outer - inner), wall);
            // door plane: header above the lintel and jambs beside the posts, so nothing outside shows around the door
            const float half = 1.98f, thick = 0.06f;
            Box(parent, "Yurt_DoorHeader", new Vector3(xDoor, (lintelTop + top) / 2f, 0), new Vector3(thick, top - lintelTop, half * 2f), wall);
            Box(parent, "Yurt_DoorJamb1", new Vector3(xDoor, lintelTop / 2f, (inner + half) / 2f), new Vector3(thick, lintelTop, half - inner), door);
            Box(parent, "Yurt_DoorJamb-1", new Vector3(xDoor, lintelTop / 2f, -(inner + half) / 2f), new Vector3(thick, lintelTop, half - inner), door);
        }

        static Material ShellMaterial()
        {
            Directory.CreateDirectory(MWBBlenderLook.Dir);
            var path = MWBBlenderLook.Dir + "/seam_shell.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", new Color(0.075f, 0.068f, 0.062f));
            m.SetFloat("_Cull", (float)CullMode.Front); // only seen from inside
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Box around the room's renderers with outward-facing quads (culled from outside) and a hole where the corridor enters.</summary>
        static void Shell(Transform measure, Transform parent, Material mat, string tag)
        {
            var rs = measure.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && !r.name.StartsWith("LIGHT")).ToArray();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            b.Expand(0.1f);
            Vector3 mn = b.min, mx = b.max;
            // door side: the face toward the hall centre
            bool alongX = Mathf.Abs(b.center.x) > Mathf.Abs(b.center.z);
            int doorAxis = alongX ? 0 : 2;
            int doorSign = (alongX ? b.center.x : b.center.z) > 0 ? -1 : 1; // face on the side nearer the origin
            const float holeHalf = 1.52f, holeTop = 3.42f;

            var verts = new List<Vector3>(); var tris = new List<int>();
            void Quad(Vector3 o, Vector3 u, Vector3 v, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(u, v), outward) < 0) { var t = u; u = v; v = t; }
                int i = verts.Count;
                verts.Add(o); verts.Add(o + u); verts.Add(o + u + v); verts.Add(o + v);
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var size = mx - mn;
            // the six faces; the door face is split around the corridor hole
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var n = Vector3.zero; n[axis] = sign;
                    var o = mn; if (sign > 0) o[axis] = mx[axis];
                    int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                    var u = Vector3.zero; u[a1] = size[a1];
                    var v = Vector3.zero; v[a2] = size[a2];
                    if (axis == doorAxis && sign == doorSign)
                    {
                        // door face spans the other horizontal axis (h) and y
                        int h = doorAxis == 0 ? 2 : 0;
                        float plane = o[axis];
                        Vector3 P(float hv, float y) { var p = Vector3.zero; p[axis] = plane; p[h] = hv; p.y = y; return p; }
                        Vector3 H(float d) { var p = Vector3.zero; p[h] = d; return p; }
                        Vector3 Y(float d) => new Vector3(0, d, 0);
                        float y0 = mn.y, y1 = mx.y, top = Mathf.Min(holeTop, y1);
                        Quad(P(mn[h], y0), H(-holeHalf - mn[h]), Y(y1 - y0), n);          // one side of the hole
                        Quad(P(holeHalf, y0), H(mx[h] - holeHalf), Y(y1 - y0), n);         // other side
                        Quad(P(-holeHalf, top), H(holeHalf * 2f), Y(y1 - top), n);         // above the hole
                        continue;
                    }
                    Quad(o, u, v, n);
                }
            var mesh = new Mesh { name = tag + "_SeamShell" };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh = MWBBlenderLook.SaveMesh(mesh, tag + "_SeamShell");
            var go = new GameObject(tag + "_SeamShell");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, parent.lossyScale.x), 1f / Mathf.Max(1e-4f, parent.lossyScale.y), 1f / Mathf.Max(1e-4f, parent.lossyScale.z));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
