using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using MusicWithoutBorders;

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
                    if (t.name.EndsWith("_Vitrine_Glass") || t.name.EndsWith("_Vitrine_Frame") || t.name == "KZ_SunBeam"
                        // the gold medallions along the top of the kerege and over the yurt door (Almas: remove the ornaments on top)
                        || t.name.StartsWith("KZ_Orn_Band") || t.name.StartsWith("KZ_Orn_DoorTop")
                        // info stands: replaced by the gaze info card (look at an exhibit, the card appears in front of you)
                        || Panels.Any(p => p.panel == t.name))
                        Object.DestroyImmediate(t.gameObject);
                }
            }
            if (roots.TryGetValue("Room_Korea", out var kr))
            {
                // the eunggo now travels whole; its mallet stays in the room as its own exhibit
                var mallet = Find(kr.transform, "KR_Eunggo_Mallet");
                var eunggo = Find(kr.transform, "KR_Eunggo");
                if (mallet && eunggo && mallet.IsChildOf(eunggo)) mallet.SetParent(eunggo.parent, true);
            }
            FaceVisitors(roots);
            GameObject kz;
            if (roots.TryGetValue("Hall_Stage_Foyer", out var hallRoot0))
            {
                // corridor floors overlap the hall and room floors at both ends: sink them 4 mm so the other floor wins instead of flickering
                foreach (var t in hallRoot0.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Corridor_") && t.name.EndsWith("_Floor")) t.position += Vector3.down * 0.004f;
                ArchInfill(hallRoot0.transform);
                FoyerHeader(hallRoot0.transform);
            }
            if (roots.TryGetValue("Hall_Stage_Foyer", out var hall) && roots.TryGetValue("Room_Kazakhstan", out kz)) YurtConnector(hall.transform, kz.transform);
        }

        /// <summary>Run after everything else, so the shells get no colliders or teleport areas.</summary>
        public static void AfterSetup(IDictionary<string, GameObject> roots)
        {
            AddStrings(roots);
            PlacePanels(roots);
            // the grey placeholder lines on each stand sit under the real text and fight with it: hide them, keep the button blocks
            foreach (var room in roots.Values)
                foreach (var r in room.GetComponentsInChildren<Renderer>(true))
                    if (r.name.Contains("_Panel_Line")) r.enabled = false;
            if (roots.TryGetValue("Hall_Stage_Foyer", out var hallRoot) && roots.TryGetValue("Room_Korea", out var korea)) EunggoAttach(hallRoot.transform, korea.transform);
            var mat = ShellMaterial();
            if (roots.TryGetValue("Room_Korea", out var kr)) Shell(kr.transform, kr.transform, mat, "KR");
            if (roots.TryGetValue("Room_Vietnam", out var vn)) Shell(vn.transform, vn.transform, mat, "VN");
            MWBAtmosphere.Apply();
            if (roots.TryGetValue("Room_Kazakhstan", out var kzRoom))
            {
                // yurt: a dark box just outside the kerege and dome, so the slit under the dome shows no sky
                var yc = RoomCentre("KZ");
                Shell(kzRoom.transform, kzRoom.transform, mat, "KZ", r => { var d = r.bounds.center - yc; d.y = 0; return d.magnitude < 5.5f && r.bounds.size.x < 9f; });
            }
            if (roots.TryGetValue("Hall_Stage_Foyer", out var hall))
            {
                var foyer = Find(hall.transform, "Foyer");
                if (foyer) Shell(foyer, foyer, mat, "Foyer");
            }
        }

        // ---------- strings: the block-out strings were hidden as proxies, but the downloaded models have none
        static void ShowStrings(IEnumerable<GameObject> rooms)
        {
            Material steel = null;
            foreach (var room in rooms)
                foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!(r.name.Contains("_String") || r.name.Contains("_Hair"))) continue;
                    if (steel == null)
                    {
                        var path = MWBBlenderLook.Dir + "/string.mat";
                        steel = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (steel == null) { steel = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(steel, path); }
                        steel.SetColor("_BaseColor", new Color(0.86f, 0.82f, 0.72f));
                        steel.SetFloat("_Metallic", 0.6f);
                        steel.SetFloat("_Smoothness", 0.7f);
                        steel.SetFloat("_Cull", 0f);
                        EditorUtility.SetDirty(steel);
                    }
                    r.enabled = true;
                    r.sharedMaterials = Enumerable.Repeat(steel, r.sharedMaterials.Length).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
        }

        // ---------- info stands: beside the exhibit, facing the visitor, post under the plate
        static readonly (string exhibit, string panel, string[] extra)[] Panels =
        {
            ("KZ_Dombra", "KZ_Dombra_Panel", new[] { "KZ_Dombra_Plinth" }),
            ("KZ_Kobyz", "KZ_Kobyz_Panel", new[] { "KZ_Kobyz_Vitrine" }),
            ("KZ_Sybyzgy", "KZ_Sybyzgy_Panel", new[] { "KZ_Sybyzgy_Plinth" }),
            ("KZ_KorkytAta", "KZ_Korkyt_Panel", new string[0]),
            ("KR_Eunggo", "KR_Eunggo_Panel", new string[0]),
            ("KR_Geomungo", "KR_Geomungo_Panel", new[] { "KR_Geomungo_Plinth" }),
            ("KR_Haegeum", "KR_Haegeum_Panel", new[] { "KR_Haegeum_Vitrine" }),
            ("KR_Bell", "KR_Bell_Panel", new string[0]),
            ("VN_DanBau", "VN_DanBau_Panel", new[] { "VN_DanBau_Plinth" }),
            ("VN_DanTranh", "VN_DanTranh_Panel", new[] { "VN_TranhStand" }),
            ("VN_DanNguyet", "VN_DanNguyet_Panel", new[] { "VN_DanNguyet_Plinth" }),
            ("VN_DanNhi", "VN_DanNhi_Panel", new[] { "VN_DanNhi_Plinth" }),
            ("VN_DongSonDrum", "VN_Drum_Panel", new[] { "VN_Drum_Plinth" }),
        };

        internal static Vector3 RoomCentre(string exhibit) =>
            exhibit.StartsWith("KZ") ? new Vector3(-13.7f, 0, 0) : exhibit.StartsWith("KR") ? new Vector3(0, 0, 13.7f) : new Vector3(13.7f, 0, 0);

        /// <summary>Horizontal direction from the exhibit toward where visitors stand.</summary>
        internal static Vector3 VisitorDir(Vector3 exhibitCentre, string exhibit)
        {
            var c = RoomCentre(exhibit);
            var v = c - exhibitCentre; v.y = 0;
            if (v.magnitude < 0.8f) { v = -c; v.y = 0; } // centre piece: face the door
            return v.normalized;
        }

        static Bounds? BoundsOf(IEnumerable<Renderer> rs)
        {
            Bounds? b = null;
            foreach (var r in rs) { if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } }
            return b;
        }

        static void PlacePanels(IDictionary<string, GameObject> roots)
        {
            Physics.SyncTransforms();
            foreach (var room in roots.Values)
                foreach (var (exName, panelName, extra) in Panels)
                {
                    var ex = Find(room.transform, exName);
                    var group = Find(room.transform, panelName);
                    if (!ex || !group) continue;
                    var plate = Find(group, panelName + "_Plate");
                    var post = Find(group, panelName + "_Post");
                    var ui = group.GetComponentsInChildren<InfoPanel>(true).FirstOrDefault();
                    if (!plate || !post) continue;
                    var parts = ex.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).Concat(
                        room.GetComponentsInChildren<Renderer>(true).Where(r => extra.Any(e => r.name.StartsWith(e))));
                    var eb = BoundsOf(parts);
                    if (eb == null) continue;
                    var e = eb.Value.center; e.y = 0;
                    var v = VisitorDir(e, exName);
                    var side = Vector3.Cross(Vector3.up, v);
                    var ext = eb.Value.extents;
                    float hs = Mathf.Abs(ext.x * side.x) + Mathf.Abs(ext.z * side.z);
                    float hv = Mathf.Abs(ext.x * v.x) + Mathf.Abs(ext.z * v.z);
                    var own = new HashSet<Collider>(group.GetComponentsInChildren<Collider>(true));
                    bool Free(Vector3 p) => !Physics.OverlapBox(p + Vector3.up * 0.65f, new Vector3(0.32f, 0.55f, 0.32f), Quaternion.LookRotation(v))
                        .Any(c => !own.Contains(c) && !c.isTrigger);
                    var candidates = new[]
                    {
                        e + v * (hv * 0.35f) + side * (hs + 0.5f),
                        e + v * (hv * 0.35f) - side * (hs + 0.5f),
                        e + v * (hv + 0.45f) + side * (hs * 0.6f + 0.35f),
                        e + v * (hv + 0.45f) - side * (hs * 0.6f + 0.35f),
                    };
                    var target = candidates.FirstOrDefault(Free);
                    if (target == Vector3.zero) target = candidates[0];

                    // turn the whole stand so the readable side faces the visitor
                    Vector3 facing = ui ? -ui.transform.forward : plate.forward;
                    facing.y = 0;
                    var pr = post.GetComponent<Renderer>().bounds;
                    var basePt = new Vector3(pr.center.x, 0, pr.center.z);
                    if (facing.sqrMagnitude > 1e-4f)
                        group.RotateAround(basePt, Vector3.up, Vector3.SignedAngle(facing.normalized, v, Vector3.up));
                    pr = post.GetComponent<Renderer>().bounds;
                    group.position += new Vector3(target.x - pr.center.x, 0, target.z - pr.center.z);

                    // post: straight up from the floor into the middle of the plate
                    var pb = plate.GetComponent<Renderer>().bounds;
                    pr = post.GetComponent<Renderer>().bounds;
                    float wantTop = pb.center.y - 0.01f;
                    if (pr.size.y > 0.01f)
                    {
                        var ls = post.localScale; ls.y *= wantTop / pr.size.y; post.localScale = ls;
                        pr = post.GetComponent<Renderer>().bounds;
                    }
                    var behind = pb.center - v * 0.03f;
                    post.position += new Vector3(behind.x - pr.center.x, -pr.min.y, behind.z - pr.center.z);
                    var mc = post.GetComponent<MeshCollider>(); if (mc) { mc.enabled = false; mc.enabled = true; }
                    Physics.SyncTransforms();
                }
        }

        /// <summary>The whole eunggo (frame + drum) stands upright on the Korea pad, facing the hall entrance.</summary>
        static void EunggoAttach(Transform hall, Transform korea)
        {
            var attach = Find(hall, "Attach_KR");
            var pad = Find(hall, "Pad_KR");
            var h = Find(korea, "KR_Eunggo");
            if (!attach || !pad || !h) return;
            var hb = BoundsOf(h.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled));
            var padTop = pad.GetComponent<Renderer>() ? pad.GetComponent<Renderer>().bounds.max.y : pad.position.y;
            float lift = hb.HasValue ? h.position.y - hb.Value.min.y : 0.35f;
            var p = attach.parent.position;
            attach.SetPositionAndRotation(new Vector3(p.x, padTop + lift + 0.01f, p.z), h.rotation);
        }

        // ---------- hall archways: the arch tops end at 3.7 m but the hall ceiling is at 5 m, so fill the wall above each one
        static void ArchInfill(Transform hall)
        {
            var post = Find(hall, "Hall_Arch_E_Post1") ?? Find(hall, "Hall_Arch_E_Post-1");
            var wall = post && post.GetComponent<Renderer>() ? post.GetComponent<Renderer>().sharedMaterial : null;
            var ceil = Find(hall, "Hall_Ceiling");
            float top = ceil && ceil.GetComponent<Renderer>() ? ceil.GetComponent<Renderer>().bounds.min.y + 0.02f : 5.0f;
            var holder = new GameObject("Hall_ArchInfills").transform;   // world-aligned holder: the Hall node is rotated (FBX z-up)
            holder.SetParent(Find(hall, "Hall") ?? hall, true);
            holder.rotation = Quaternion.identity;
            foreach (var key in new[] { "E", "N", "W", "S" })
            {
                var archTop = Find(hall, "Hall_Arch_" + key + "_Top");
                var arch = Find(hall, "Hall_Arch_" + key);
                if (!archTop || !arch || !archTop.GetComponent<Renderer>()) continue;
                var ab = archTop.GetComponent<Renderer>().bounds;
                float bottom = ab.max.y - 0.02f;
                var n = arch.position; n.y = 0; n.Normalize();
                var centre = n * 7.15f + Vector3.up * (bottom + top) / 2f;
                bool alongX = Mathf.Abs(n.x) > Mathf.Abs(n.z);
                var size = alongX ? new Vector3(0.5f, top - bottom, 3.9f) : new Vector3(3.9f, top - bottom, 0.5f);
                Box(holder, "Hall_Arch_" + key + "_Infill", centre, size, wall);
            }
        }

        /// <summary>The foyer's front opening runs up to the foyer ceiling (3.7 m) but the corridor ceiling ends at 3.5 m: wall in the slit.</summary>
        static void FoyerHeader(Transform hall)
        {
            var left = Find(hall, "Foyer_Front-1");
            var right = Find(hall, "Foyer_Front1");
            var ceil = Find(hall, "Corridor_S_Ceil");
            var fceil = Find(hall, "Foyer_Ceil");
            if (!left || !right || !ceil || !fceil) return;
            var lb = left.GetComponent<Renderer>().bounds; var rb = right.GetComponent<Renderer>().bounds;
            var cb = ceil.GetComponent<Renderer>().bounds; var fb = fceil.GetComponent<Renderer>().bounds;
            float x0 = lb.max.x - 0.02f, x1 = rb.min.x + 0.02f, y0 = cb.min.y, y1 = fb.max.y;
            var holder = new GameObject("Foyer_DoorHeader").transform;
            holder.SetParent(Find(hall, "Foyer") ?? hall, true);
            holder.rotation = Quaternion.identity;
            Box(holder, "Foyer_DoorHeader_Wall", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, lb.center.z), new Vector3(x1 - x0, y1 - y0, lb.size.z), left.GetComponent<Renderer>().sharedMaterial);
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
            // world-aligned box of the given world size, even if the FBX parent is rotated (z-up) or scaled
            go.transform.SetPositionAndRotation(centre, Quaternion.identity);
            var ls = parent.lossyScale;
            go.transform.localScale = new Vector3(size.x / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), size.y / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), size.z / Mathf.Max(1e-4f, Mathf.Abs(ls.z)));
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
            Box(parent, "Corridor_W_ExtFloor", new Vector3(cx, fb.center.y - 0.004f, 0), new Vector3(len, fb.size.y, outer * 2f), floorM);
            Box(parent, "Corridor_W_ExtCeil", new Vector3(cx, cb.center.y, 0), new Vector3(len, cb.size.y, outer * 2f), wall);
            Box(parent, "Corridor_W_ExtWall1", new Vector3(cx, wb.center.y, (inner + outer) / 2f), new Vector3(len, wb.size.y, outer - inner), wall);
            Box(parent, "Corridor_W_ExtWall-1", new Vector3(cx, wb.center.y, -(inner + outer) / 2f), new Vector3(len, wb.size.y, outer - inner), wall);
            // door plane: header above the lintel and jambs beside the posts, so nothing outside shows around the door
            const float half = 1.98f, thick = 0.06f;
            Box(parent, "Yurt_DoorHeader", new Vector3(xDoor, (lintelTop + top) / 2f, 0), new Vector3(thick, top - lintelTop, half * 2f), wall);
            Box(parent, "Yurt_DoorJamb1", new Vector3(xDoor, lintelTop / 2f, (inner + half) / 2f), new Vector3(thick, lintelTop, half - inner), door);
            Box(parent, "Yurt_DoorJamb-1", new Vector3(xDoor, lintelTop / 2f, -(inner + half) / 2f), new Vector3(thick, lintelTop, half - inner), door);
            // low portal at the corridor end: the dome's rim dips below the lintel, so the opening seen from the corridor ends at 1.95 m
            const float portalTop = 1.95f, beam = 0.22f;
            float px = xEnd - 0.06f;
            Box(parent, "Yurt_PortalBeam", new Vector3(px, portalTop + beam / 2f, 0), new Vector3(0.12f, beam, inner * 2f), door);
            Box(parent, "Yurt_PortalWall", new Vector3(px, (portalTop + beam + top) / 2f, 0), new Vector3(0.1f, top - portalTop - beam, outer * 2f), wall);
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
        static void Shell(Transform measure, Transform parent, Material mat, string tag, System.Func<Renderer, bool> keep = null)
        {
            var rs = measure.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && !r.name.StartsWith("LIGHT") && (keep == null || keep(r))).ToArray();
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

        // ---------- facing: turn each instrument so its playing face (or a zither's long side) points at the visitor
        // front axes were read off close-up renders of each downloaded model
        static readonly (string root, string model, Vector3 front, bool flat, string[] extra)[] Facing =
        {
            ("KZ_Dombra", "KZ_Dombra_Model", new Vector3(0, -1, 0), false, new string[0]),
            ("KZ_Kobyz", "KZ_Kobyz_Model", new Vector3(0, 1, 0), false, new string[0]),
            ("KR_Haegeum", "KR_Haegeum_Model", new Vector3(1, 0, 0), false, new string[0]),
            ("VN_DanNguyet", "VN_DanNguyet_Model", new Vector3(0, 1, 0), false, new string[0]),
            ("VN_DanNhi", "VN_DanNhi_Model", new Vector3(1, 0, 0), false, new string[0]),
            ("KR_Geomungo", "KR_Geomungo_Model", new Vector3(1, 0, 0), true, new[] { "KR_Geomungo_Plinth" }),
            ("VN_DanTranh", "VN_DanTranh_Model", new Vector3(1, 0, 0), true, new[] { "VN_TranhStand" }),
            ("VN_DanBau", "VN_DanBau_Model", new Vector3(1, 0, 0), true, new[] { "VN_DanBau_Plinth" }),
        };

        static void FaceVisitors(IDictionary<string, GameObject> roots)
        {
            foreach (var room in roots.Values)
                foreach (var f in Facing)
                {
                    var root = Find(room.transform, f.root);
                    var model = Find(room.transform, f.model);
                    if (!root || !model) continue;
                    var b = BoundsOf(model.GetComponentsInChildren<Renderer>(true));
                    if (b == null) continue;
                    var c = b.Value.center;
                    var want = VisitorDir(c, f.root);
                    var axis = model.TransformDirection(f.front); axis.y = 0;
                    if (axis.sqrMagnitude < 1e-4f) continue;
                    axis.Normalize();
                    float ang;
                    if (!f.flat) ang = Vector3.SignedAngle(axis, want, Vector3.up);
                    else
                    {
                        var side = Vector3.Cross(Vector3.up, want);
                        ang = Vector3.SignedAngle(axis, side, Vector3.up);
                        if (ang > 90f) ang -= 180f; else if (ang < -90f) ang += 180f;
                    }
                    if (Mathf.Abs(ang) < 3f) continue;
                    // the instrument may sit inside its stand/plinth (Blender parents it there): then turn the stand, which carries it
                    var turn = root;
                    foreach (var e in f.extra)
                        for (var p = root.parent; p; p = p.parent)
                            if (p.name.StartsWith(e)) turn = p;
                    turn.RotateAround(c, Vector3.up, ang);
                    Debug.Log("[MWB] Turned " + f.root + " by " + ang.ToString("0") + " deg to face visitors");
                }
        }

        // ---------- strings: the downloaded models have none, so lay them on each model's real surface
        // L = bottom-to-top (or end-to-end) axis, F = playing face normal, S = across; points = (fraction along L, lift off the surface, half spacing)
        // a negative lift means "this much above the highest point of the middle" (zithers: strings ride on the bridges)
        static readonly (string model, Vector3 L, Vector3 F, Vector3 S, int count, Vector3[] pts)[] StringSpecs =
        {
            ("KZ_Dombra_Model", new Vector3(0, 0, -1), new Vector3(0, -1, 0), new Vector3(1, 0, 0), 2,
                new[] { new Vector3(0.04f, 0.004f, 0.004f), new Vector3(0.14f, 0.012f, 0.006f), new Vector3(0.86f, 0.004f, 0.003f) }),
            ("KZ_Kobyz_Model", new Vector3(0, 0, -1), new Vector3(0, 1, 0), new Vector3(1, 0, 0), 2,
                new[] { new Vector3(0.06f, 0.004f, 0.005f), new Vector3(0.28f, 0.016f, 0.008f), new Vector3(0.86f, 0.006f, 0.005f) }),
            ("KR_Haegeum_Model", new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0), 2,
                new[] { new Vector3(0.09f, 0.008f, 0.006f), new Vector3(0.80f, 0.004f, 0.004f) }),
            ("VN_DanNhi_Model", new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0), 2,
                new[] { new Vector3(0.12f, 0.008f, 0.005f), new Vector3(0.84f, 0.004f, 0.004f) }),
            ("VN_DanNguyet_Model", new Vector3(0, 0, -1), new Vector3(0, 1, 0), new Vector3(1, 0, 0), 2,
                new[] { new Vector3(0.08f, 0.008f, 0.007f), new Vector3(0.86f, 0.004f, 0.004f) }),
            ("KR_Geomungo_Model", new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, 1, 0), 6,
                new[] { new Vector3(0.05f, 0.004f, 0.06f), new Vector3(0.15f, -0.006f, 0.08f), new Vector3(0.85f, -0.006f, 0.08f), new Vector3(0.95f, 0.004f, 0.06f) }),
            ("VN_DanBau_Model", new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, 1, 0), 1,
                new[] { new Vector3(0.06f, 0.010f, 0f), new Vector3(0.94f, 0.010f, 0f) }),
        };

        static void AddStrings(IDictionary<string, GameObject> roots)
        {
            var path = MWBBlenderLook.Dir + "/string.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, path); }
            if (mat.shader.name != "Universal Render Pipeline/Unlit") mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.76f));
            EditorUtility.SetDirty(mat);

            foreach (var room in roots.Values)
                foreach (var s in StringSpecs)
                {
                    var model = Find(room.transform, s.model);
                    if (!model) continue;
                    // the model's triangles in its own space
                    var tri = new List<Vector3>();
                    foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!mf.sharedMesh) continue;
                        var v = mf.sharedMesh.vertices; var ix = mf.sharedMesh.triangles;
                        var m = model.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        for (int i = 0; i < ix.Length; i++) tri.Add(m.MultiplyPoint3x4(v[ix[i]]));
                    }
                    if (tri.Count == 0) { Debug.LogWarning("[MWB] No readable mesh for strings on " + s.model); continue; }
                    float lo = float.MaxValue, hi = float.MinValue, flo = float.MaxValue, fhi = float.MinValue, slo = float.MaxValue, shi = float.MinValue;
                    foreach (var p in tri)
                    {
                        lo = Mathf.Min(lo, Vector3.Dot(p, s.L)); hi = Mathf.Max(hi, Vector3.Dot(p, s.L));
                        flo = Mathf.Min(flo, Vector3.Dot(p, s.F)); fhi = Mathf.Max(fhi, Vector3.Dot(p, s.F));
                        slo = Mathf.Min(slo, Vector3.Dot(p, s.S)); shi = Mathf.Max(shi, Vector3.Dot(p, s.S));
                    }
                    // surface height along F at (along, across); NaN when the ray misses
                    float Surface(float a, float c)
                    {
                        var o = s.L * a + s.S * c + s.F * (fhi + 0.1f);
                        var d = -s.F; float best = float.NaN;
                        for (int i = 0; i < tri.Count; i += 3)
                        {
                            var e1 = tri[i + 1] - tri[i]; var e2 = tri[i + 2] - tri[i];
                            var pv = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, pv);
                            if (Mathf.Abs(det) < 1e-9f) continue;
                            float inv = 1f / det; var tv = o - tri[i];
                            float u = Vector3.Dot(tv, pv) * inv; if (u < 0 || u > 1) continue;
                            var q = Vector3.Cross(tv, e1); float w = Vector3.Dot(d, q) * inv; if (w < 0 || u + w > 1) continue;
                            float t = Vector3.Dot(e2, q) * inv; if (t < 0) continue;
                            float h = fhi + 0.1f - t;
                            if (float.IsNaN(best) || h > best) best = h;
                        }
                        return best;
                    }
                    float At(float f) => Mathf.Lerp(lo, hi, f);
                    // centre line: middle of the widest solid run across the body
                    float bodyF = s.L.z != 0 ? s.pts.OrderByDescending(p => p.z).First().x : 0.5f;
                    float runStart = 0, bestStart = 0, bestLen = -1; bool inRun = false;
                    const float step = 0.003f;
                    for (float c = slo; c <= shi + step; c += step)
                    {
                        bool hit = c <= shi && !float.IsNaN(Surface(At(bodyF), c));
                        if (hit && !inRun) { inRun = true; runStart = c; }
                        if (!hit && inRun) { inRun = false; if (c - runStart > bestLen) { bestLen = c - runStart; bestStart = runStart; } }
                    }
                    if (bestLen <= 0) { Debug.LogWarning("[MWB] Strings skipped on " + s.model + ": no body found"); continue; }
                    float centre = bestStart + bestLen / 2f;
                    float SurfaceNear(float a, float c)
                    {
                        for (float off = 0; off <= 0.03f; off += 0.003f)
                        {
                            var h = Surface(a, c + off); if (!float.IsNaN(h)) return h;
                            h = Surface(a, c - off); if (!float.IsNaN(h)) return h;
                        }
                        return float.NaN;
                    }
                    float plateau = float.MinValue;
                    if (s.pts.Any(p => p.y < 0))
                        for (float f = 0.15f; f <= 0.85f; f += 0.02f)
                            for (int k = -1; k <= 1; k++)
                            {
                                var h = Surface(At(f), centre + k * bestLen * 0.25f);
                                if (!float.IsNaN(h)) plateau = Mathf.Max(plateau, h);
                            }

                    var holder = new GameObject(s.model.Replace("_Model", "") + "_Strings").transform;
                    holder.SetParent(model, false);
                    int made = 0;
                    for (int n = 0; n < s.count; n++)
                    {
                        float k = s.count == 1 ? 0f : (n / (float)(s.count - 1)) * 2f - 1f;
                        var line = new List<Vector3>();
                        foreach (var p in s.pts)
                        {
                            float across = centre + k * p.z;
                            float h = p.y < 0 ? plateau - p.y : SurfaceNear(At(p.x), centre) + p.y;
                            if (float.IsNaN(h) || h == float.MinValue) continue;
                            line.Add(s.L * At(p.x) + s.S * across + s.F * h);
                        }
                        if (line.Count < 2) continue;
                        var go = new GameObject("String" + (n + 1));
                        go.transform.SetParent(holder, false);
                        var lr = go.AddComponent<LineRenderer>();
                        lr.useWorldSpace = false;
                        lr.positionCount = line.Count;
                        lr.SetPositions(line.ToArray());
                        lr.widthMultiplier = s.count > 2 ? 0.0025f : 0.0018f;
                        lr.numCapVertices = 0;
                        lr.sharedMaterial = mat;
                        lr.shadowCastingMode = ShadowCastingMode.Off;
                        lr.receiveShadows = false;
                        made++;
                    }
                    Debug.Log("[MWB] " + made + " strings on " + s.model);
                }
        }
    }
}
