using Seedlionaire.Core;
using Seedlionaire.Input;
using Seedlionaire.Packing;
using Seedlionaire.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Dựng scene bản thử đóng gói bằng khối xám (graybox).
    /// Menu: Seedlionaire > Build Packing Prototype Scene. Chạy lại sẽ ghi đè scene cũ.
    /// </summary>
    public static class PackingSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/PackingPrototype.unity";
        const string MaterialFolder = "Assets/Materials/Graybox";

        [MenuItem("Seedlionaire/Build Packing Prototype Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floorMat = GetMaterial("Floor", new Color(0.55f, 0.55f, 0.55f));
            Material tableMat = GetMaterial("Table", new Color(0.7f, 0.7f, 0.7f));
            Material binMat = GetMaterial("SeedBin", new Color(0.45f, 0.45f, 0.5f));
            Material propMat = GetMaterial("Prop", new Color(0.85f, 0.85f, 0.85f));
            Material accentMat = GetMaterial("Accent", new Color(0.95f, 0.75f, 0.35f));

            // Ánh sáng
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Sàn + 4 bức tường thấp cho khỏi rơi ra ngoài
            var room = new GameObject("Room").transform;
            Box("Floor", room, new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 10f), floorMat);
            Box("Wall_N", room, new Vector3(0f, 1f, 5f), new Vector3(10f, 2f, 0.2f), floorMat);
            Box("Wall_S", room, new Vector3(0f, 1f, -5f), new Vector3(10f, 2f, 0.2f), floorMat);
            Box("Wall_E", room, new Vector3(5f, 1f, 0f), new Vector3(0.2f, 2f, 10f), floorMat);
            Box("Wall_W", room, new Vector3(-5f, 1f, 0f), new Vector3(0.2f, 2f, 10f), floorMat);

            // Bàn đóng gói: mặt bàn cao 0.9m, rộng 2m x sâu 0.8m
            var table = new GameObject("PackingTable").transform;
            table.position = new Vector3(0f, 0f, 1.2f);
            Box("Top", table, new Vector3(0f, 0.875f, 0f), new Vector3(2f, 0.05f, 0.8f), tableMat);
            foreach (var x in new[] { -0.9f, 0.9f })
            foreach (var z in new[] { -0.33f, 0.33f })
                Box("Leg", table, new Vector3(x, 0.425f, z), new Vector3(0.08f, 0.85f, 0.08f), tableMat);

            // Thùng mè (rỗng, đứng yên) bên trái mặt bàn
            OpenBox("SeedBin", table, new Vector3(-0.6f, 0.9f, 0.05f), new Vector3(0.5f, 0.3f, 0.45f), 0.03f, binMat, null);

            // Đồ cầm được (tạm): túi, muỗng, vài khối để thử vật lý
            var props = new GameObject("Props").transform;
            var bag = OpenBox("Bag_Placeholder", props, new Vector3(0.2f, 0.91f, 1.1f), new Vector3(0.16f, 0.22f, 0.08f), 0.01f, accentMat, 0.05f);
            bag.AddComponent<Grabbable>();

            var scoop = Box("Scoop_Placeholder", props, new Vector3(0.6f, 0.93f, 1.1f), new Vector3(0.08f, 0.04f, 0.25f), propMat);
            MakeDynamic(scoop, 0.15f).AddComponent<Grabbable>();

            for (int i = 0; i < 3; i++)
            {
                var cube = Box("TestBlock_" + i, props, new Vector3(-1.5f + i * 0.4f, 0.15f, -1f), Vector3.one * 0.3f, propMat);
                MakeDynamic(cube, 1f).AddComponent<Grabbable>().handling = 0.6f;
            }

            // Người chơi
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            player.AddComponent<DesktopPlayerInput>();
            player.AddComponent<FirstPersonController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<HandGrabber>();
            camGo.AddComponent<Crosshair>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Seedlionaire] Đã dựng scene " + ScenePath);
        }

        static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Hộp mở nắp: đáy + 4 thành. mass = null thì đứng yên, có giá trị thì là vật lý.</summary>
        static GameObject OpenBox(string name, Transform parent, Vector3 localBottomCenter, Vector3 size, float wall,
            Material mat, float? mass)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localBottomCenter;
            float h = size.y, w = size.x, d = size.z;
            Box("Bottom", root.transform, new Vector3(0f, wall / 2f, 0f), new Vector3(w, wall, d), mat);
            Box("Side_L", root.transform, new Vector3(-w / 2f + wall / 2f, h / 2f, 0f), new Vector3(wall, h, d), mat);
            Box("Side_R", root.transform, new Vector3(w / 2f - wall / 2f, h / 2f, 0f), new Vector3(wall, h, d), mat);
            Box("Side_F", root.transform, new Vector3(0f, h / 2f, -d / 2f + wall / 2f), new Vector3(w, h, wall), mat);
            Box("Side_B", root.transform, new Vector3(0f, h / 2f, d / 2f - wall / 2f), new Vector3(w, h, wall), mat);
            if (mass.HasValue) MakeDynamic(root, mass.Value);
            return root;
        }

        static GameObject MakeDynamic(GameObject go, float mass)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return go;
        }

        static Material GetMaterial(string name, Color color)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/Materials", "Graybox");
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
