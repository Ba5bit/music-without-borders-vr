// Steps 2-5 of the setup (menu: Music Without Borders). Compiles only once XRI, OpenXR and URP are installed.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using MusicWithoutBorders;

namespace MusicWithoutBorders.EditorTools
{
    public static class MWBSetup
    {
        const string Root = "Assets/MusicWithoutBorders";
        const string Models = Root + "/Models";
        const string PrefabDir = Root + "/Prefabs";
        const string ScenePath = Root + "/Scenes/Museum.unity";
        const string XriPackage = "com.unity.xr.interaction.toolkit";

        // ------------------------------------------------------------------ 2. starter assets
        [MenuItem("Music Without Borders/2. Import XR Starter Assets", priority = 2)]
        public static void ImportStarterAssets()
        {
            if (FindRigPrefab(out _) != null)
            {
                Debug.Log("[MWB] XR Interaction Toolkit Starter Assets already imported. Next: 3. Configure for Meta Quest.");
                return;
            }
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + XriPackage);
            var samples = Sample.FindByPackage(XriPackage, info != null ? info.version : null);
            var starter = samples.FirstOrDefault(s => s.displayName == "Starter Assets");
            if (string.IsNullOrEmpty(starter.displayName))
            {
                EditorUtility.DisplayDialog("Music Without Borders", "Couldn't find the XRI 'Starter Assets' sample. Import it from Window > Package Manager > XR Interaction Toolkit > Samples.", "OK");
                return;
            }
            starter.Import(Sample.ImportOptions.OverridePreviousImports);
            AssetDatabase.Refresh();
            Debug.Log("[MWB] Imported XRI Starter Assets. Next: 3. Configure for Meta Quest.");
        }

        static GameObject FindRigPrefab(out bool isFullSetup)
        {
            isFullSetup = false;
            foreach (var name in new[] { "XR Interaction Setup", "XR Origin (XR Rig)" })
            {
                foreach (var guid in AssetDatabase.FindAssets("\"" + name + "\" t:Prefab"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.Contains("Starter Assets") || Path.GetFileNameWithoutExtension(path) != name) continue;
                    isFullSetup = name == "XR Interaction Setup";
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ 3. quest settings
        [MenuItem("Music Without Borders/3. Configure for Meta Quest", priority = 3)]
        public static void ConfigureQuest()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            PlayerSettings.companyName = "Music Without Borders Team";
            PlayerSettings.productName = "Music Without Borders";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.musicwithoutborders.vrmuseum");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            EnsureUrpAsset();
            EnableOpenXR(BuildTargetGroup.Android);
            EnableOpenXR(BuildTargetGroup.Standalone); // for testing in Play mode over Quest Link / Air Link

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                else
                    EditorUtility.DisplayDialog("Music Without Borders",
                        "Android Build Support isn't installed for this Unity version. Add it in Unity Hub > Installs > (your editor) > Add modules > Android Build Support (with OpenJDK and SDK & NDK), then run step 3 again.", "OK");
            }
            AssetDatabase.SaveAssets();
            EnsureModelsUseUrp();
            Debug.Log("[MWB] Quest settings applied. Open Edit > Project Settings > XR Plug-in Management > Project Validation and press 'Fix All' if anything is listed. Next: 4. Build Museum Scene.");
        }

        static void EnableOpenXR(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
            }
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var gs = perTarget.SettingsForBuildTarget(group);
            gs.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(gs.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group);

            var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (oxr == null) return;
            oxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            foreach (var f in oxr.GetFeatures())
            {
                var n = f.GetType().Name;
                if (n == "OculusTouchControllerProfile" || n == "MetaQuestTouchPlusControllerProfile" || n == "MetaQuestTouchProControllerProfile" ||
                    (group == BuildTargetGroup.Android && n == "MetaQuestFeature"))
                    f.enabled = true;
            }
            EditorUtility.SetDirty(oxr);
        }

        /// <summary>FBX files imported before URP was active get built-in Standard materials (pink in URP). Reimport those.</summary>
        static void EnsureModelsUseUrp()
        {
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)) return;
            // Keep extracted materials: deleting them breaks references in edited scenes.
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Models }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter imp &&
                    (imp.materialLocation != ModelImporterMaterialLocation.InPrefab || imp.materialSearch != ModelImporterMaterialSearch.Local || !imp.bakeAxisConversion))
                {
                    imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    imp.materialSearch = ModelImporterMaterialSearch.Local;
                    imp.bakeAxisConversion = true;
                    imp.SaveAndReimport();
                    continue;
                }
                bool stale = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>()
                    .Any(m => m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline"));
                if (stale) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        /// <summary>Imports TextMesh Pro Essential Resources (needed by the panels and titles) if they're missing.</summary>
        static void EnsureTmpEssentials()
        {
            if (AssetDatabase.FindAssets("\"TMP Settings\"").Length > 0) return;
            var pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (File.Exists(pkg)) AssetDatabase.ImportPackage(pkg, false);
            else Debug.LogWarning("[MWB] Import TMP Essential Resources from Window > TextMeshPro.");
        }

        static void EnsureUrpAsset()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null)
            {
                Directory.CreateDirectory(Root + "/Settings");
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, Root + "/Settings/Quest_Renderer.asset");
                urp = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(urp, Root + "/Settings/Quest_URP.asset");
                GraphicsSettings.defaultRenderPipeline = urp;
            }
            // Quest: 4x MSAA, no HDR, short shadow distance (we use no realtime shadows anyway)
            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.renderScale = 1f;
            urp.shadowDistance = 15f;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            EditorUtility.SetDirty(urp);
        }

        // ------------------------------------------------------------------ 4. build the scene
        class Spec
        {
            public string root, kind, pad, display, country, panel, text, strike, swing;
            public Voice voice; public float hz; public bool hover;
            public (string part, float semis)[] touch = new (string, float)[0];
        }

        static readonly Spec[] Exhibits =
        {
            new Spec { root = "KZ_Dombra", kind = "hero", pad = "KZ", display = "Dombra", country = "Kazakhstan", voice = Voice.Pluck, hz = 146.83f,
                panel = "KZ_Dombra_Panel", text = "KZ_Dombra", touch = new[] { ("KZ_Dombra_String0", 0f), ("KZ_Dombra_String1", 5f) } },
            new Spec { root = "KZ_Kobyz", kind = "inspect", voice = Voice.Bowed, hz = 146.83f, panel = "KZ_Kobyz_Panel", text = "KZ_Kobyz",
                touch = new[] { ("KZ_Kobyz_Hair0", 0f), ("KZ_Kobyz_Hair1", 5f) } },
            new Spec { root = "KZ_Sybyzgy", kind = "inspect", voice = Voice.Flute, hz = 587.33f, panel = "KZ_Sybyzgy_Panel", text = "KZ_Sybyzgy" },
            new Spec { root = "KZ_KorkytAta", kind = "strike", voice = Voice.Wind, hz = 73.42f, panel = "KZ_Korkyt_Panel", text = "KZ_Korkyt", hover = true },

            // The eunggo goes to the stage whole (drum stays in its tiger frame); its panel has a "Send to stage" button.
            new Spec { root = "KR_Eunggo", kind = "hero", pad = "KR", display = "Eunggo", country = "Korea", voice = Voice.Drum, hz = 98f,
                panel = "KR_Eunggo_Panel", text = "KR_Eunggo", touch = new[] { ("KR_Eunggo_Drum_HeadL", 0f), ("KR_Eunggo_Drum_HeadR", 7f) } },
            new Spec { root = "KR_Eunggo_Mallet", kind = "inspect" },
            new Spec { root = "KR_Geomungo", kind = "touch", voice = Voice.Pluck, hz = 73.42f, panel = "KR_Geomungo_Panel", text = "KR_Geomungo",
                touch = new[] { ("KR_Geomungo_Strings", 0f) } },
            new Spec { root = "KR_Haegeum", kind = "inspect", voice = Voice.Bowed, hz = 293.66f, panel = "KR_Haegeum_Panel", text = "KR_Haegeum",
                touch = new[] { ("KR_Haegeum_String0", 0f), ("KR_Haegeum_String1", 7f) } },
            new Spec { root = "KR_Bell", kind = "strike", voice = Voice.Bell, hz = 65.41f, panel = "KR_Bell_Panel", text = "KR_Bell",
                strike = "KR_Bell_Log", swing = "KR_Bell_Log" },

            new Spec { root = "VN_DanBau", kind = "hero", pad = "VN", display = "Đàn bầu", country = "Vietnam", voice = Voice.Pluck, hz = 293.66f,
                panel = "VN_DanBau_Panel", text = "VN_DanBau", touch = new[] { ("VN_DanBau_String", 0f) } },
            new Spec { root = "VN_DanTranh", kind = "touch", voice = Voice.Pluck, hz = 196f, panel = "VN_DanTranh_Panel", text = "VN_DanTranh",
                touch = new[] { ("VN_DanTranh_Strings", 0f) } },
            new Spec { root = "VN_DanNguyet", kind = "inspect", voice = Voice.Pluck, hz = 293.66f, panel = "VN_DanNguyet_Panel", text = "VN_DanNguyet" },
            new Spec { root = "VN_DanNhi", kind = "inspect", voice = Voice.Bowed, hz = 392f, panel = "VN_DanNhi_Panel", text = "VN_DanNhi" },
            new Spec { root = "VN_DongSonDrum", kind = "strike", voice = Voice.Gong, hz = 82.41f, panel = "VN_Drum_Panel", text = "VN_Drum",
                touch = new[] { ("VN_DongSonDrum_Star", 0f) } },
        };

        static readonly string[] RoomFiles = { "Hall_Stage_Foyer", "Room_Kazakhstan", "Room_Korea", "Room_Vietnam" };
        static readonly Dictionary<string, string> PreviewByPad = new Dictionary<string, string> { { "KR", "Stage_Eunggo" }, { "KZ", "Stage_Dombra" }, { "VN", "Stage_DanBau" } };
        static readonly Dictionary<string, string> RoleByPad = new Dictionary<string, string> { { "KR", "rhythm" }, { "KZ", "harmony" }, { "VN", "melody" } };

        static bool silent;

        /// <summary>Same as step 4 but answers every question itself: rebuilds the prefabs and overwrites the scene.</summary>
        [MenuItem("Music Without Borders/4b. Rebuild Museum Scene (no questions)", priority = 4)]
        public static void BuildSceneSilent()
        {
            silent = true;
            try { BuildScene(); } finally { silent = false; }
        }

        static bool Ask(string msg, string ok, string cancel) => silent || EditorUtility.DisplayDialog("Music Without Borders", msg, ok, cancel);

        [MenuItem("Music Without Borders/4. Build Museum Scene", priority = 4)]
        public static void BuildScene()
        {
            EnsureTmpEssentials();
            EnsureModelsUseUrp();
            var rig = FindRigPrefab(out bool fullSetup);
            if (rig == null && !Ask("XRI Starter Assets aren't imported yet (step 2), so the scene will have no XR rig. Continue anyway?", "Continue", "Cancel"))
                return;
            bool anyPrefab = RoomFiles.Any(r => File.Exists($"{PrefabDir}/{r}.prefab"));
            bool rebuild = !anyPrefab || Ask(
                "Room prefabs already exist in " + PrefabDir + ".\n\nRebuild them from the FBX files? This overwrites the room prefabs (do it after re-exporting from Blender). Choose 'Keep' to reuse your edited prefabs and only rebuild the scene.",
                "Rebuild prefabs", "Keep prefabs");
            if (File.Exists(ScenePath) && !Ask("Overwrite " + ScenePath + "?", "Overwrite", "Cancel")) return;
            if (!silent && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var roots = new Dictionary<string, GameObject>();
            foreach (var r in RoomFiles)
            {
                var prefabPath = $"{PrefabDir}/{r}.prefab";
                if (!rebuild && File.Exists(prefabPath))
                {
                    roots[r] = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
                    continue;
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{r}.fbx");
                if (model == null) { Debug.LogError("[MWB] Missing model " + r + ".fbx"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = r;
                roots[r] = go;
            }
            if (rebuild)
            {
                var all = roots.Values.ToList();
                MWBSeams.BeforeSetup(roots);
                var lightDb = LoadLights();
                foreach (var go in all) SetupLights(go, lightDb);
                var interactableRoots = new HashSet<Transform>();
                foreach (var go in all) SetupExhibits(go, interactableRoots);
                foreach (var go in all) SetupEnvironment(go, interactableRoots);
                foreach (var go in all) HideProxies(go);
                foreach (var go in all) FixTransparentMaterials(go);
                foreach (var go in all) MWBBlenderLook.Apply(go);
                if (roots.TryGetValue("Hall_Stage_Foyer", out var hall)) SetupStageAndFoyer(hall);
                MWBSeams.AfterSetup(roots);
                // Preserve prefab GUIDs so other scenes keep their room references.
                // All serialized behaviours have matching script filenames.
                foreach (var kv in roots)
                    PrefabUtility.SaveAsPrefabAssetAndConnect(kv.Value, $"{PrefabDir}/{kv.Key}.prefab", InteractionMode.AutomatedAction);
            }

            // lighting environment (indoor museum: no sun)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.48f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.31f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.1f);
            RenderSettings.skybox = null;

            if (!fullSetup) new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            SetupRig(rig, fullSetup, roots);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[MWB] Museum scene built and saved to " + ScenePath + ". Press Play with Quest Link, or File > Build And Run with the headset plugged in.");
        }

        // ---------- lights: the Blender export leaves LIGHT_<name> + LIGHTAIM_<name> marker empties
        [System.Serializable] class LightRec { public string name, type; public float[] color; public float energy, spot_angle, spot_blend; public bool realtime; }
        [System.Serializable] class LightDb { public List<LightRec> lights = new List<LightRec>(); }

        static Dictionary<string, LightRec> LoadLights()
        {
            var ta = Resources.Load<TextAsset>("mwb_lights");
            var db = ta ? JsonUtility.FromJson<LightDb>(ta.text) : new LightDb();
            return db.lights.ToDictionary(l => l.name, l => l);
        }

        static void SetupLights(GameObject root, Dictionary<string, LightRec> db)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("LIGHT_")).ToList())
            {
                var key = t.name.Substring(6);
                if (!db.TryGetValue(key, out var rec)) continue;
                var l = t.gameObject.GetComponent<Light>();
                if (l == null) l = t.gameObject.AddComponent<Light>();
                l.color = new Color(rec.color[0], rec.color[1], rec.color[2]);
                l.shadows = LightShadows.None;
                switch (rec.type)
                {
                    case "SPOT":
                        l.type = LightType.Spot;
                        l.spotAngle = Mathf.Clamp(rec.spot_angle, 10f, 120f);
                        l.innerSpotAngle = l.spotAngle * (1f - Mathf.Clamp01(rec.spot_blend));
                        l.intensity = Mathf.Clamp(rec.energy / 250f, 0.8f, 4f);
                        l.range = 10f;
                        var aim = FindDeep(root.transform, "LIGHTAIM_" + key);
                        if (aim) t.LookAt(aim.position);
                        break;
                    case "SUN":
                        l.type = LightType.Directional;
                        l.intensity = 1f;
                        break;
                    default: // POINT and AREA (URP area lights are bake-only, points behave the same before baking)
                        l.type = LightType.Point;
                        l.intensity = Mathf.Clamp(rec.energy / 120f, 0.3f, 3f);
                        l.range = Mathf.Clamp(Mathf.Sqrt(rec.energy) * 0.45f, 2.5f, 9f);
                        break;
                }
                l.lightmapBakeType = rec.realtime ? LightmapBakeType.Realtime : LightmapBakeType.Mixed;
            }
        }

        // ---------- exhibits
        static void SetupExhibits(GameObject room, HashSet<Transform> interactableRoots)
        {
            foreach (var s in Exhibits)
            {
                var t = FindDeep(room.transform, s.root);
                if (t == null) continue;
                interactableRoots.Add(t);
                ExhibitAudio audio = null;
                if (s.kind != "inspect" || s.panel != null)
                {
                    audio = t.gameObject.AddComponent<ExhibitAudio>();
                    audio.voice = s.voice;
                    audio.baseHz = s.hz;
                }

                if (s.kind == "hero" || s.kind == "inspect")
                {
                    AddBoundsCollider(t.gameObject, false);
                    var rb = t.gameObject.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    var g = t.gameObject.AddComponent<XRGrabInteractable>();
                    g.movementType = XRBaseInteractable.MovementType.Instantaneous;
                    g.throwOnDetach = false;
                    g.useDynamicAttach = true;
                    if (s.kind == "hero")
                    {
                        var mi = t.gameObject.AddComponent<MuseumInstrument>();
                        mi.padId = s.pad; mi.displayName = s.display; mi.country = s.country;
                        t.gameObject.AddComponent<HeroInstrument>();
                    }
                    else t.gameObject.AddComponent<InspectReturn>();
                }
                if (s.kind == "strike")
                {
                    var target = s.strike != null ? FindDeep(t, s.strike) : t;
                    if (target != null)
                    {
                        AddBoundsCollider(target.gameObject, false);
                        target.gameObject.AddComponent<XRSimpleInteractable>();
                        var st = target.gameObject.AddComponent<StrikeInteractable>();
                        st.target = audio;
                        st.playOnHover = s.hover;
                        st.cooldown = s.voice == Voice.Bell ? 2.5f : 1f;
                        if (s.swing != null)
                        {
                            st.swing = FindDeep(t, s.swing);
                            var bell = FindDeep(t, s.root + "_Bell");
                            if (st.swing && bell)
                            {
                                var d = bell.position - st.swing.position; d.y = 0;
                                st.swingDirection = st.swing.parent.InverseTransformDirection(d.normalized);
                            }
                        }
                    }
                }
                if (s.kind == "touch") AddBoundsCollider(t.gameObject, false);

                foreach (var (part, semis) in s.touch)
                {
                    var p = FindDeep(t, part);
                    if (p == null) continue;
                    AddBoundsCollider(p.gameObject, true, 0.03f);
                    var z = p.gameObject.AddComponent<TouchZone>();
                    z.target = audio;
                    z.semitones = semis;
                }

                // info: look at the exhibit for a moment and its card appears in front of you (GazeInfo on the camera)
                if (s.panel != null)
                {
                    if (!t.GetComponentInChildren<Collider>()) AddBoundsCollider(t.gameObject, true, 0.05f);
                    var info = t.gameObject.AddComponent<ExhibitInfo>();
                    info.exhibitId = s.text;
                    info.audioTarget = audio;
                    info.isHero = s.kind == "hero";
                }
            }
        }

        static void AddInfoPanel(Transform room, Spec s, ExhibitAudio audio)
        {
            var plate = FindDeep(room, s.panel + "_Plate");
            if (plate == null) return;
            var mf = plate.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var b = mf.sharedMesh.bounds;
            var ext = b.extents;
            // thin axis = panel normal, longest = width, middle = height
            var axes = new[] { (ext.x, Vector3.right), (ext.y, Vector3.up), (ext.z, Vector3.forward) }.OrderBy(a => a.Item1).ToArray();
            Vector3 normal = plate.TransformDirection(axes[0].Item2).normalized;
            Vector3 up = plate.TransformDirection(axes[1].Item2).normalized;
            Vector3 centre = plate.TransformPoint(b.center);
            Vector3 toHall = -centre; toHall.y = 0;
            if (Vector3.Dot(normal, toHall) < 0) normal = -normal;
            if (up.y < 0) up = -up;
            var go = new GameObject("InfoPanel_" + s.text);
            go.transform.SetParent(plate.parent, true);
            go.transform.SetPositionAndRotation(centre + normal * (axes[0].Item1 * plate.lossyScale.magnitude / 1.732f + 0.006f), Quaternion.LookRotation(-normal, up));
            var ip = go.AddComponent<InfoPanel>();
            ip.exhibitId = s.text;
            ip.audioTarget = audio;
            ip.isHero = s.kind == "hero";
            ip.size = new Vector2(axes[2].Item1 * 2f, axes[1].Item1 * 2f) * 0.98f;
        }

        // ---------- environment: colliders, teleport floors, static flags
        static readonly string[] NoCollider = { "Glass", "_Beam", "SunBeam", "Glow", "_Light", "Rope", "Cord", "Tassel", "Water" };

        static void SetupEnvironment(GameObject room, HashSet<Transform> interactableRoots)
        {
            int teleportMask = InteractionLayerMask.GetMask("Teleport");
            if (teleportMask == 0) { teleportMask = 1 << 31; Debug.LogWarning("[MWB] No 'Teleport' interaction layer found; using layer 31."); }
            var preview = FindDeep(room.transform, "Stage_FinalePreview");
            foreach (var mr in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                var t = mr.transform;
                if (IsUnder(t, interactableRoots) || (preview && t.IsChildOf(preview))) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                if (NoCollider.Any(n => t.name.Contains(n))) continue;
                if (t.GetComponent<Collider>() == null) t.gameObject.AddComponent<MeshCollider>();
                var wb = mr.bounds;
                bool floorLike = (wb.size.y <= 0.13f && wb.max.y <= 0.13f) || t.name == "Stage_Base" || t.name == "Stage_Step";
                if (floorLike)
                {
                    var area = t.gameObject.AddComponent<TeleportationArea>();
                    area.interactionLayers = teleportMask;
                }
            }
        }

        /// <summary>Block-out parts kept only as touch/strike volumes under the real models (material MWB_Proxy): hide them.</summary>
        static void HideProxies(GameObject room)
        {
            foreach (var mr in room.GetComponentsInChildren<MeshRenderer>(true))
                if (mr.sharedMaterials.Any(m => m != null && m.name.StartsWith("MWB_Proxy")))
                {
                    mr.enabled = false;
                    var mc = mr.GetComponent<MeshCollider>();
                    if (mc) Object.DestroyImmediate(mc);
                }
        }

        // ---------- light beams, glass and water: FBX import makes them opaque, so swap in transparent URP materials
        static readonly Dictionary<string, Material> transparentCache = new Dictionary<string, Material>();
        static void FixTransparentMaterials(GameObject room)
        {
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    var key = m.name.Replace(" (Instance)", "");
                    key = key.Substring(key.LastIndexOf('-') + 1); // "Room_X-beam_sun" when materials were named model-material
                    float alpha; bool unlit;
                    if (key.StartsWith("beam_")) { alpha = key == "beam_sun" ? 0.10f : 0.16f; unlit = true; }
                    else if (key == "glass") { alpha = 0.12f; unlit = false; }
                    else if (key == "water") { alpha = 0.55f; unlit = false; }
                    else continue;
                    if (!transparentCache.TryGetValue(key, out var t) || t == null)
                    {
                        var dir = Root + "/Materials";
                        Directory.CreateDirectory(dir);
                        var path = $"{dir}/{key}_Transparent.mat";
                        t = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (t == null)
                        {
                            t = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
                            AssetDatabase.CreateAsset(t, path);
                        }
                        var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                        c.a = alpha;
                        t.SetColor("_BaseColor", c);
                        t.SetFloat("_Surface", 1f);
                        t.SetFloat("_Blend", 0f);
                        t.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        t.SetFloat("_DstBlend", (float)(unlit ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                        t.SetFloat("_ZWrite", 0f);
                        t.SetFloat("_Cull", unlit ? 0f : 2f);
                        if (!unlit) t.SetFloat("_Smoothness", 0.9f);
                        t.SetOverrideTag("RenderType", "Transparent");
                        t.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        t.renderQueue = (int)RenderQueue.Transparent;
                        EditorUtility.SetDirty(t);
                        transparentCache[key] = t;
                    }
                    mats[i] = t; changed = true;
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // ---------- stage pads, finale, foyer title
        static void SetupStageAndFoyer(GameObject hallRoot)
        {
            var hall = FindDeep(hallRoot.transform, "Hall") ?? hallRoot.transform;
            var band = hall.gameObject.AddComponent<StageBand>();
            var preview = FindDeep(hallRoot.transform, "Stage_FinalePreview");
            var foyer = FindDeep(hallRoot.transform, "Foyer");
            var stageCentre = (FindDeep(hallRoot.transform, "Stage_Base") ?? hall).position;

            foreach (var pad in new[] { "KR", "KZ", "VN" })
            {
                var padT = FindDeep(hallRoot.transform, "Pad_" + pad);
                if (padT == null) continue;
                var sock = new GameObject("Socket_" + pad);
                sock.transform.SetParent(hall, false);
                var padTop = padT.GetComponent<Renderer>() ? padT.GetComponent<Renderer>().bounds.max.y : padT.position.y;
                var padCentre = padT.GetComponent<Renderer>() ? padT.GetComponent<Renderer>().bounds.center : padT.position;
                sock.transform.position = new Vector3(padCentre.x, padTop, padCentre.z);
                var col = sock.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.5f;
                col.center = new Vector3(0, 0.35f, 0);
                var attach = new GameObject("Attach_" + pad).transform;
                attach.SetParent(sock.transform, false);
                var pv = preview ? FindDeep(preview, PreviewByPad[pad]) : null;
                if (pv) attach.SetPositionAndRotation(pv.position, pv.rotation);
                var ps = sock.AddComponent<PadSocket>();
                ps.padId = pad;
                ps.band = band;
                ps.attachTransform = attach;
                ps.showInteractableHoverMeshes = true;
                var ring = FindDeep(hallRoot.transform, "Pad_" + pad + "_Ring");
                ps.ring = ring ? ring.GetComponent<Renderer>() : null;
                var spot = FindDeep(hallRoot.transform, "LIGHT_Pad_" + pad + "_Spot");
                if (spot && spot.GetComponent<Light>()) { ps.spot = spot.GetComponent<Light>(); ps.spot.enabled = false; }
                var beam = FindDeep(hallRoot.transform, "Pad_" + pad + "_Beam");
                if (beam) { ps.beam = beam.gameObject; beam.gameObject.SetActive(false); }
                var part = band.parts.Find(p => p.padId == pad);
                if (part != null) part.role = RoleByPad[pad];
            }
            if (preview) preview.gameObject.SetActive(false);
            var amb = FindDeep(hallRoot.transform, "LIGHT_Hall_Ambient");
            if (amb && amb.GetComponent<Light>()) band.finaleLights.Add(amb.GetComponent<Light>());

            // labels facing the foyer entrance
            Vector3 toFoyer = foyer ? foyer.position - stageCentre : Vector3.back;
            toFoyer.y = 0; toFoyer.Normalize();
            var rot = Quaternion.LookRotation(-toFoyer, Vector3.up);
            band.nowPlayingLabel = WorldText(hall, "StageLabel", "Bring one instrument from each room", stageCentre + Vector3.up * 2.6f + toFoyer * 2.2f, rot, new Vector2(2.4f, 0.5f), 60, FontStyle.Bold, new Color(1f, 0.85f, 0.6f));
            var banner = new GameObject("FinaleBanner");
            banner.transform.SetParent(hall, false);
            WorldText(banner.transform, "Title", "MUSIC WITHOUT BORDERS", stageCentre + Vector3.up * 3.7f + toFoyer * 2.2f, rot, new Vector2(5f, 0.6f), 110, FontStyle.Bold, Color.white);
            WorldText(banner.transform, "Cousins", "Cousins across borders:  zithers  geomungo ↔ đàn tranh   ·   long-necked lutes  dombra ↔ đàn nguyệt   ·   bowed strings  kobyz ↔ haegeum",
                stageCentre + Vector3.up * 3.25f + toFoyer * 2.2f, rot, new Vector2(5f, 0.3f), 44, FontStyle.Normal, new Color(1f, 0.85f, 0.6f));
            band.finaleBanner = banner;
            // floating labels over the stage: turn to whoever looks, so they never read mirrored from the side rooms
            band.nowPlayingLabel.transform.parent.gameObject.AddComponent<FaceViewer>();
            foreach (var c in banner.GetComponentsInChildren<Canvas>(true)) c.gameObject.AddComponent<FaceViewer>();

            if (foyer)
            {
                var wall = FindDeep(hallRoot.transform, "Foyer_Side-1");
                if (wall && wall.GetComponent<Renderer>())
                {
                    var wb = wall.GetComponent<Renderer>().bounds;
                    var n = foyer.position - wb.center; n.y = 0; n.Normalize();
                    var r = Quaternion.LookRotation(-n, Vector3.up);
                    var c = new Vector3(wb.center.x, 0, wb.center.z) + n * (Mathf.Min(wb.extents.x, wb.extents.z) + 0.01f);
                    WorldText(foyer, "FoyerTitle", "MUSIC WITHOUT BORDERS", c + Vector3.up * 2.45f, r, new Vector2(4.2f, 0.45f), 100, FontStyle.Bold, Color.white);
                    WorldText(foyer, "FoyerSub", "Explore different cultures, bring their sounds together", c + Vector3.up * 2.05f, r, new Vector2(4.2f, 0.25f), 50, FontStyle.Italic, new Color(1f, 0.85f, 0.6f));
                    WorldText(foyer, "FoyerHowTo", "Look at an instrument for two seconds: its story card opens in front of you (point and pull the trigger on its buttons)\nTeleport: push the right thumbstick forward, aim, release  ·  Grab: grip button (let go and it returns)\nPlay: point at an instrument and pull the trigger, or strike / strum it with your hand  ·  Stage: carry each hero to its glowing pad, or press \"Send to stage\" on its card",
                        c + Vector3.up * 1.4f, r, new Vector2(4.2f, 0.7f), 34, FontStyle.Normal, Color.white);
                }
            }
        }

        static UnityEngine.UI.Text WorldText(Transform parent, string name, string s, Vector3 pos, Quaternion rot, Vector2 sizeM, int fontSize, FontStyle style, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, true);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = sizeM * 200f;
            rt.localScale = Vector3.one / 200f;
            rt.SetPositionAndRotation(pos, rot);
            var tgo = new GameObject("Text", typeof(RectTransform));
            var trt = (RectTransform)tgo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            var t = tgo.AddComponent<UnityEngine.UI.Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = s; t.fontSize = fontSize; t.fontStyle = style; t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Shrink long labels to fit their box instead of spilling onto the line below.
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(8, fontSize / 4);
            t.resizeTextMaxSize = fontSize;
            t.raycastTarget = false;
            return t;
        }

        // ---------- XR rig
        static void SetupRig(GameObject rigPrefab, bool fullSetup, Dictionary<string, GameObject> roots)
        {
            if (rigPrefab == null) return;
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            var origin = rig.GetComponentInChildren<XROrigin>(true);
            Transform spawn = null, aim = null;
            foreach (var r in roots.Values) { spawn = spawn ?? FindDeep(r.transform, "Spawn_Player"); aim = aim ?? FindDeep(r.transform, "Spawn_Player_Aim"); }
            var t = origin ? origin.transform : rig.transform;
            if (spawn)
            {
                var fwd = aim ? aim.position - spawn.position : Vector3.forward;
                fwd.y = 0;
                t.SetPositionAndRotation(new Vector3(spawn.position.x, 0f, spawn.position.z), Quaternion.LookRotation(fwd.normalized, Vector3.up));
            }
            if (Camera.main) Camera.main.nearClipPlane = 0.05f;
            if (origin && !origin.GetComponent<ControlsHelp>()) origin.gameObject.AddComponent<ControlsHelp>(); // desktop play: on-screen controls card
            if (origin && !origin.GetComponent<SimulatorBody>()) origin.gameObject.AddComponent<SimulatorBody>(); // desktop play: walls stop you, normal walking speed
            var head = origin && origin.Camera ? origin.Camera : Camera.main;
            if (head && !head.GetComponent<GazeInfo>()) head.gameObject.AddComponent<GazeInfo>(); // look at an exhibit: its info card appears

            foreach (var side in new[] { "Left", "Right" })
            {
                var ctrl = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == side + " Controller")
                           ?? t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.Contains(side) && x.name.Contains("Controller"));
                if (ctrl == null) { Debug.LogWarning("[MWB] Couldn't find " + side + " Controller in the rig; touch-to-play won't work for that hand."); continue; }
                var hand = new GameObject("HandToucher_" + side);
                hand.transform.SetParent(ctrl, false);
                hand.AddComponent<Rigidbody>();
                hand.AddComponent<SphereCollider>();
                hand.AddComponent<HandToucher>().isLeft = side == "Left";
            }

            if (!fullSetup)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<XRUIInputModule>();
                var guid = AssetDatabase.FindAssets("\"XRI Default Input Actions\" t:InputActionAsset").FirstOrDefault();
                if (guid != null)
                {
                    var iam = rig.AddComponent<InputActionManager>();
                    iam.actionAssets = new List<UnityEngine.InputSystem.InputActionAsset> { AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(AssetDatabase.GUIDToAssetPath(guid)) };
                }
            }
        }

        // ---------- helpers
        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r) return r;
            }
            return null;
        }

        static bool IsUnder(Transform t, HashSet<Transform> roots)
        {
            for (var p = t; p != null; p = p.parent) if (roots.Contains(p)) return true;
            return false;
        }

        /// <summary>Box collider around everything under go (in go's local space). Trigger boxes are inflated a bit.</summary>
        static void AddBoundsCollider(GameObject go, bool trigger, float pad = 0f)
        {
            var rs = go.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null).ToArray();
            if (rs.Length == 0) return;
            var inv = go.transform.worldToLocalMatrix;
            var b = new Bounds();
            bool first = true;
            foreach (var mf in rs)
            {
                var mb = mf.sharedMesh.bounds;
                var m = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(corner);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size + Vector3.one * pad, Vector3.one * 0.02f);
            bc.isTrigger = trigger;
        }

        // ------------------------------------------------------------------ 5. bake lighting
        [MenuItem("Music Without Borders/5. Bake Lighting for Quest (optional, slow)", priority = 5)]
        public static void BakeLighting()
        {
            if (!EditorUtility.DisplayDialog("Music Without Borders", "Switch room lights to Baked and start a lightmap bake? Stage pad spotlights stay realtime. This can take a while.", "Bake", "Cancel")) return;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.lightmapBakeType != LightmapBakeType.Realtime) l.lightmapBakeType = LightmapBakeType.Baked;
            var settings = new LightingSettings { bakedGI = true, realtimeGI = false, lightmapResolution = 12, lightmapMaxSize = 1024, mixedBakeMode = MixedLightingMode.IndirectOnly };
            Lightmapping.lightingSettings = settings;
            Lightmapping.BakeAsync();
        }

        // ------------------------------------------------------------------ helper: swap a block-out for a downloaded model
        [MenuItem("Music Without Borders/Swap Placeholder With Model (select both)", priority = 20)]
        public static void SwapPlaceholder()
        {
            var placeholder = Selection.gameObjects.FirstOrDefault(g => g.scene.IsValid());
            var model = Selection.objects.OfType<GameObject>().FirstOrDefault(g => !g.scene.IsValid());
            if (placeholder == null || model == null)
            {
                EditorUtility.DisplayDialog("Swap placeholder", "Select the placeholder object in the Hierarchy (e.g. KR_Geomungo) AND the downloaded model in the Project window (Ctrl+click), then run this again.", "OK");
                return;
            }
            Undo.RegisterFullObjectHierarchyUndo(placeholder, "Swap placeholder");
            // skip renderers that belong to another interactable inside it (e.g. the carry-able drum inside KR_Eunggo)
            var own = placeholder.GetComponent<XRBaseInteractable>();
            var renderers = placeholder.GetComponentsInChildren<Renderer>(true)
                .Where(r => { var i = r.GetComponentInParent<XRBaseInteractable>(true); return i == null || i == own; }).ToArray();
            var pb = renderers.Length > 0 ? renderers[0].bounds : new Bounds(placeholder.transform.position, Vector3.one * 0.3f);
            foreach (var r in renderers) pb.Encapsulate(r.bounds);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            Undo.RegisterCreatedObjectUndo(inst, "Swap placeholder");
            inst.name = placeholder.name + "_Model";
            inst.transform.SetParent(placeholder.transform, false);
            inst.transform.localRotation = Quaternion.identity;
            var mr = inst.GetComponentsInChildren<Renderer>(true);
            if (mr.Length > 0)
            {
                var mb = mr[0].bounds; foreach (var r in mr) mb.Encapsulate(r.bounds);
                float scale = Mathf.Max(pb.size.x, pb.size.y, pb.size.z) / Mathf.Max(1e-4f, Mathf.Max(mb.size.x, mb.size.y, mb.size.z));
                inst.transform.localScale *= scale;
                mb = mr[0].bounds; foreach (var r in mr) mb.Encapsulate(r.bounds);
                inst.transform.position += new Vector3(pb.center.x - mb.center.x, pb.min.y - mb.min.y, pb.center.z - mb.center.z);
            }
            foreach (var r in renderers) r.enabled = false; // keep colliders, touch zones and scripts
            Debug.Log("[MWB] Swapped " + placeholder.name + " -> " + model.name + ". Check rotation (rotate the _Model child) and apply the room prefab overrides.");
        }
    }

    /// <summary>Import settings for the museum FBX files: real-world scale, lightmap UVs, no cameras/lights/animation.</summary>
    public class MWBModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("/MusicWithoutBorders/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true; // Blender Z-up -> Unity Y-up without rotating the room roots
            mi.generateSecondaryUV = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialSearch = ModelImporterMaterialSearch.Local;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab; // URP Lit materials embedded in the FBX
        }
    }
}
