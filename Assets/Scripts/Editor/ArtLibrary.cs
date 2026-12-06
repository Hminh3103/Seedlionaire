using UnityEditor;
using UnityEngine;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Đặt model bên thứ ba (Kenney, Quaternius) vào scene khi dựng.
    /// Nếu không tìm thấy model, Place trả về null để builder dùng lại khối xám.
    /// Nguồn và giấy phép: Assets/Art/ThirdParty/CREDITS.md.
    /// </summary>
    public static class ArtLibrary
    {
        public const string Root = "Assets/Art/ThirdParty/";
        public const string Nature = Root + "Quaternius_NatureMegaKit/";
        public const string Farm = Root + "Quaternius_FarmBuildings/";
        public const string Cars = Root + "Kenney_CarKit/";

        /// <summary>Tạo một bản sao của model. relPath tính từ Assets/Art/ThirdParty/.</summary>
        public static GameObject Place(string relPath, Transform parent, Vector3 pos, float yaw = 0f,
            float scale = 1f, bool collider = false)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Root + relPath);
            if (src == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
            go.transform.localScale = go.transform.localScale * scale;
            if (collider) AddBoundsCollider(go);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            foreach (Transform t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>
        /// Vật trang trí nhỏ (cỏ, hoa, sỏi): không đổ bóng, và ẩn hẳn khi ở xa (chiếm dưới cullScreen chiều cao màn hình).
        /// Đỡ cho card đồ họa rất nhiều vì cảnh có hàng trăm bụi cỏ.
        /// </summary>
        public static void MakeSmallDetail(GameObject go, float cullScreen = 0.02f, bool castShadows = false)
        {
            if (go == null) return;
            var rends = go.GetComponentsInChildren<Renderer>();
            if (!castShadows)
                foreach (var r in rends) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Không dùng "??" với component Unity: đối tượng rỗng của Unity không phải null thật.
            if (!go.TryGetComponent<LODGroup>(out var lod)) lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(cullScreen, rends) });
            lod.RecalculateBounds();
        }

        public static bool Has(string relPath) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + relPath) != null;

        /// <summary>Một hộp va chạm bao quanh toàn bộ model (đủ cho nhà, đá, xe).</summary>
        public static void AddBoundsCollider(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var col = go.AddComponent<BoxCollider>();
            var inv = go.transform.worldToLocalMatrix;
            col.center = inv.MultiplyPoint3x4(b.center);
            var s = go.transform.lossyScale;
            col.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
        }

        /// <summary>Thân cây: một ống va chạm mảnh ở gốc để không đi xuyên qua cây.</summary>
        public static void AddTrunkCollider(GameObject go, float radius, float height)
        {
            var col = go.AddComponent<CapsuleCollider>();
            var s = go.transform.lossyScale.y;
            col.radius = radius / s;
            col.height = height / s;
            col.center = new Vector3(0f, height / 2f / s, 0f);
        }

        // ================== Vật liệu cho bộ Nature MegaKit ==================

        /// <summary>
        /// Lá, cỏ, hoa cần cắt trong suốt (alpha clip) và vẽ cả hai mặt, nếu không sẽ thành mảng vuông.
        /// Tạo vật liệu riêng rồi gán thay cho vật liệu trong file FBX (lưu vào cài đặt nhập model).
        /// </summary>
        public static void SetupNatureMaterials()
        {
            string matDir = Nature + "Materials";
            BuildKit.EnsureFolder(matDir);
            string tex = Nature + "Textures/";
            var map = new System.Collections.Generic.Dictionary<string, Material>
            {
                { "Leaves_NormalTree", Cutout(matDir, "Leaves_NormalTree", tex + "Leaves_NormalTree_C.png") },
                { "Leaves_TwistedTree", Cutout(matDir, "Leaves_TwistedTree", tex + "Leaves_NormalTree_C.png") }, // lá xanh thay cho lá đỏ mùa thu
                { "Leaves_Pine", Cutout(matDir, "Leaves_Pine", tex + "Leaf_Pine_C.png") },
                { "Leaves", Cutout(matDir, "Leaves", tex + "Leaves.png") },
                { "Grass", Cutout(matDir, "Grass", tex + "Grass.png") },
                { "Flowers", Cutout(matDir, "Flowers", tex + "Flowers.png") },
                { "Bark_NormalTree", Opaque(matDir, "Bark_NormalTree", tex + "Bark_NormalTree.png", tex + "Bark_NormalTree_Normal.png") },
                { "Rocks", Opaque(matDir, "Rocks", tex + "Rocks_Diffuse.png", null) },
                { "PathRocks", Opaque(matDir, "PathRocks", tex + "PathRocks_Diffuse.png", null) },
            };

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Nature.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                bool changed = false;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is not Material m) continue;
                    if (!map.TryGetValue(m.name, out var target) || target == null) continue;
                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), target);
                    changed = true;
                }
                if (changed) imp.SaveAndReimport();
            }
        }

        static Material GetOrCreate(string dir, string name)
        {
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        static Material Cutout(string dir, string name, string texPath)
        {
            var mat = GetOrCreate(dir, name);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.4f);
            mat.SetFloat("_Cull", 0f); // vẽ hai mặt
            mat.SetFloat("_Smoothness", 0.05f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Opaque(string dir, string name, string texPath, string normalPath)
        {
            var mat = GetOrCreate(dir, name);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.1f);
            if (normalPath != null)
            {
                MarkNormalMap(normalPath);
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void MarkNormalMap(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
        }
    }
}
