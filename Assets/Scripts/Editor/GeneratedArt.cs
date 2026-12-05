using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Seedlionaire.Upgrades;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Đặt model tự dựng bằng Blender (Assets/Art/Generated/, script trong Tools/blender/) vào scene.
    /// - Vật liệu: thay vật liệu nhúng trong FBX bằng vật liệu URP riêng (kính trong suốt, phần phát sáng có Emission).
    /// - Bộ phận chuyển động đặt tên Spin_X_/Spin_Y_/Spin_Z_/Bob_ được gắn Spinner tự động.
    /// - Mặt trước model trong Unity quay về +Z; builder cũ quay mặt trước về -Z nên Place xoay thêm 180°.
    /// Không có model thì trả về null để builder dùng lại khối xám.
    /// </summary>
    public static class GeneratedArt
    {
        public const string Root = "Assets/Art/Generated/";
        const string MatDir = Root + "Materials";

        static readonly Dictionary<string, (Color color, float intensity)> Emissive = new()
        {
            { "Fire", (new Color(1f, 0.55f, 0.12f), 3f) }, { "Glow", (new Color(0.45f, 0.95f, 1f), 2.5f) },
            { "HotStrip", (new Color(1f, 0.5f, 0.15f), 1.5f) }, { "FlameBlue", (new Color(0.35f, 0.6f, 1f), 2.5f) },
            { "Holo", (new Color(0.5f, 0.95f, 1f), 2f) }, { "OvenGlow", (new Color(1f, 0.75f, 0.25f), 2f) },
            { "Beam", (new Color(1f, 0.85f, 0.35f), 2.5f) }, { "GlowYellow", (new Color(1f, 0.92f, 0.45f), 2f) },
            { "MagicGlow", (new Color(1f, 0.8f, 0.35f), 1.2f) },
        };
        static readonly HashSet<string> Metal = new() { "Steel", "SteelDark", "Iron", "Gold" };

        // ================== Cài đặt nhập ==================

        /// <summary>Gán vật liệu riêng cho mọi FBX trong Generated (chỉ nhập lại file nào cần).</summary>
        public static void SetupImports()
        {
            BuildKit.EnsureFolder(MatDir);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.importAnimation || imp.importCameras || imp.importLights)
                {
                    imp.importAnimation = false; imp.importCameras = false; imp.importLights = false;
                    dirty = true;
                }
                var map = imp.GetExternalObjectMap();
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is not Material embedded) continue;
                    var mat = MaterialFor(embedded);
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name);
                    if (map.TryGetValue(id, out var cur) && cur == mat) continue;
                    imp.AddRemap(id, mat);
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
            }
        }

        /// <summary>Vật liệu URP cho tên M_xxx (màu lấy từ vật liệu nhúng do Blender xuất).</summary>
        static Material MaterialFor(Material embedded)
        {
            string name = embedded.name.StartsWith("M_") ? embedded.name.Substring(2) : embedded.name;
            string path = $"{MatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Color c = embedded.HasProperty("_BaseColor") ? embedded.GetColor("_BaseColor") : embedded.color;
            c.a = 1f;
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Metallic", Metal.Contains(name) ? 0.55f : 0f);
            mat.SetFloat("_Smoothness", Metal.Contains(name) ? 0.6f : 0.25f);
            if (Emissive.TryGetValue(name, out var e))
            {
                mat.SetColor("_BaseColor", e.color);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", e.color * e.intensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (name == "Glass")
            {
                mat.SetColor("_BaseColor", new Color(0.7f, 0.88f, 0.96f, 0.3f));
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Smoothness", 0.9f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ================== Đặt model ==================

        public static bool Has(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}{name}/{name}.fbx") != null;

        /// <summary>
        /// Đặt model "name" (Assets/Art/Generated/name/name.fbx). Mặt trước quay về -Z của parent (như khối cũ).
        /// fitWidth > 0: thu nhỏ (không phóng to) để bề ngang X không quá fitWidth.
        /// </summary>
        public static GameObject Place(string name, Transform parent, Vector3 localPos, float yaw = 0f, float scale = 1f,
            float fitWidth = 0f, bool collider = false, bool spinners = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}{name}/{name}.fbx");
            if (src == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (fitWidth > 0f)
            {
                var b = LocalBounds(go);
                if (b.size.x > fitWidth) go.transform.localScale = Vector3.one * scale * (fitWidth / b.size.x);
            }
            if (spinners) AddSpinners(go);
            if (collider) ArtLibrary.AddBoundsCollider(go);
            return go;
        }

        /// <summary>Khung bao của model tính theo trục của chính nó (trước khi scale).</summary>
        static Bounds LocalBounds(GameObject go)
        {
            var inv = go.transform.worldToLocalMatrix;
            bool any = false;
            var b = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var rb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = inv.MultiplyPoint3x4(rb.center + Vector3.Scale(rb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>Gắn Spinner cho bộ phận theo tên (trục quay theo hệ toạ độ của chính bộ phận).</summary>
        public static void AddSpinners(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                Vector3 axis;
                if (n.StartsWith("Spin_X_")) axis = Vector3.right;
                else if (n.StartsWith("Spin_Y_")) axis = Vector3.up;
                else if (n.StartsWith("Spin_Z_")) axis = Vector3.forward;
                else if (n.StartsWith("Bob_"))
                {
                    var b = t.gameObject.AddComponent<Spinner>();
                    b.degreesPerSecond = 0f; b.bob = 0.15f; b.bobSpeed = 2.5f;
                    continue;
                }
                else continue;
                var s = t.gameObject.AddComponent<Spinner>();
                s.axis = axis;
                s.degreesPerSecond = SpeedFor(n);
            }
        }

        static float SpeedFor(string n)
        {
            if (n.Contains("Fan")) return 540f;
            if (n.Contains("Tornado")) return 360f;
            if (n.Contains("Tower")) return 30f;
            if (n.Contains("Mirror")) return 12f;
            if (n.Contains("Dish")) return 60f;
            if (n.Contains("Drum")) return 90f;
            if (n.Contains("Gear2")) return -160f;
            if (n.Contains("Gear")) return 120f;
            return 200f; // bánh đà, cuộn gặt, bánh xe
        }

        /// <summary>Ẩn phần hình của khối cũ nhưng giữ collider (để vật lý và nhắm vẫn như cũ).</summary>
        public static void HideRenderers(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        // ================== Chú Tư (nhân vật Kenney + da + nón) ==================

        const string KenneyDir = "Assets/Art/ThirdParty/Kenney_AnimatedProtagonists/";
        const string ChuTuDir = Root + "ChuTu_Kenney/";

        /// <summary>Cài đặt nhập cho nhân vật và động tác Kenney (Generic, dùng chung avatar, idle/walk lặp lại).</summary>
        static Avatar SetupKenneyCharacter()
        {
            string modelPath = KenneyDir + "character-medium.fbx";
            var mi = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (mi == null) return null;
            if (mi.animationType != ModelImporterAnimationType.Generic || mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.SaveAndReimport();
            }
            Avatar avatar = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(modelPath)) if (o is Avatar a) avatar = a;
            foreach (var clip in new[] { "idle", "walk" })
            {
                string p = KenneyDir + "Animations/" + clip + ".fbx";
                var ai = AssetImporter.GetAtPath(p) as ModelImporter;
                if (ai == null) continue;
                bool dirty = ai.animationType != ModelImporterAnimationType.Generic || ai.sourceAvatar != avatar;
                ai.animationType = ModelImporterAnimationType.Generic;
                ai.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                ai.sourceAvatar = avatar;
                var clips = ai.clipAnimations.Length > 0 ? ai.clipAnimations : ai.defaultClipAnimations;
                foreach (var c in clips) { if (!c.loopTime) dirty = true; c.loopTime = true; }
                ai.clipAnimations = clips;
                if (dirty) ai.SaveAndReimport();
            }
            return avatar;
        }

        static AnimationClip ClipFrom(string fbx)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(KenneyDir + "Animations/" + fbx + ".fbx"))
                if (o is AnimationClip c && !c.name.StartsWith("__preview") && !c.name.Contains("Targeting")) return c;
            return null;
        }

        /// <summary>Dựng chú Tư dưới parent. Trả về (gốc nhân vật, xương đầu). null nếu thiếu model.</summary>
        public static (GameObject body, Transform head)? PlaceChuTu(Transform parent, float height = 1.75f)
        {
            var avatar = SetupKenneyCharacter();
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyDir + "character-medium.fbx");
            if (src == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.name = "ChuTu_Model";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            float raw = smr.bounds.size.y;
            float top = smr.bounds.max.y - go.transform.position.y;

            // Da chú Tư
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ChuTuDir + "ChuTu_Skin.png");
            var skin = BuildKit.Mat("ChuTu_Skin", Color.white, 0.15f);
            if (tex != null) skin.SetTexture("_BaseMap", tex);
            smr.sharedMaterial = skin;

            // Nón lá: đặt lên đỉnh đầu ở tư thế gốc rồi gắn vào xương Head để đi theo động tác
            Transform head = null;
            foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; }
            var hatSrc = AssetDatabase.LoadAssetAtPath<GameObject>(ChuTuDir + "ChuTu_Hat.fbx");
            if (hatSrc != null)
            {
                SetupImports();
                var hat = (GameObject)PrefabUtility.InstantiatePrefab(hatSrc, go.transform);
                hat.name = "Hat";
                hat.transform.localPosition = new Vector3(0f, top, 0f);
                hat.transform.localRotation = Quaternion.identity;
                hat.transform.localScale = Vector3.one; // nón dựng cùng đơn vị với nhân vật
                if (head != null) hat.transform.SetParent(head, true);
            }

            go.transform.localScale = Vector3.one * (height / Mathf.Max(raw, 0.01f));

            // Động tác đứng yên (có sẵn trạng thái đi bộ nếu sau này cần)
            var idle = ClipFrom("idle");
            if (idle != null)
            {
                string ctrlPath = ChuTuDir + "ChuTu.controller";
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath)
                           ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, idle);
                var walk = ClipFrom("walk");
                var sm = ctrl.layers[0].stateMachine;
                if (walk != null && System.Array.TrueForAll(sm.states, s => s.state.name != "Walk"))
                    sm.AddState("Walk").motion = walk;
                // Clip Kenney ghi đường dẫn tính từ nút "Root" (kể cả độ phóng to 100 của nút đó),
                // nên Animator phải nằm trên nút Root chứ không phải gốc model, nếu không nhân vật bị phóng to 100 lần.
                var oldAnim = go.GetComponent<Animator>();
                if (oldAnim != null) Object.DestroyImmediate(oldAnim);
                var rigRoot = go.transform.Find("Root");
                if (rigRoot == null) rigRoot = go.transform;
                var anim = rigRoot.gameObject.GetComponent<Animator>();
                if (anim == null) anim = rigRoot.gameObject.AddComponent<Animator>(); // không dùng ?? với đối tượng Unity
                anim.runtimeAnimatorController = ctrl;
                anim.avatar = null; // gắn theo đường dẫn, không cần avatar
                anim.applyRootMotion = false;
            }
            return (go, head);
        }
    }
}
