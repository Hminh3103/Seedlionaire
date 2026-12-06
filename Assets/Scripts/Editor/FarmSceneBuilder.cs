using Seedlionaire.Core;
using Seedlionaire.Economy;
using Seedlionaire.Harvest;
using Seedlionaire.Packing;
using Seedlionaire.Processing;
using Seedlionaire.UI;
using Seedlionaire.Upgrades;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Seedlionaire.EditorTools.BuildKit;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Dựng scene chính: nông trại với nhà kho đóng gói, ruộng mè, sân sơ chế, người thu mua.
    /// Menu: Seedlionaire > Build Farm Scene. Chạy lại sẽ ghi đè scene.
    /// Hình ảnh lấy từ ArtLibrary (nếu có model) hoặc khối xám.
    /// </summary>
    public static class FarmSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Farm.unity";

        static Material wood, darkWood, grass, dirt, roof, metal, red, green, yellow, sesame, stem, white, blue, purple;

        [MenuItem("Seedlionaire/Build Farm Scene")]
        public static void Build()
        {
            EditorSceneManager.SaveOpenScenes();
            var prodConfig = BalanceImporter.Apply();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Materials();
            ArtLibrary.SetupNatureMaterials();
            GeneratedArt.SetupImports();

            CommonBuilder.BuildLight();
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 110f;
            RenderSettings.fogColor = new Color(0.8f, 0.86f, 0.92f);

            var world = new GameObject("World").transform;
            Box("Ground", world, new Vector3(0f, -0.05f, 0f), new Vector3(90f, 0.1f, 90f), grass);
            Box("FarGround", world, new Vector3(0f, -0.12f, 0f), new Vector3(1200f, 0.1f, 1200f), Mat("FarGrass", new Color(0.5f, 0.72f, 0.38f)), false);
            // Dải đất làm việc dọc tường nam nhà kho, giữa nhà kho và ruộng
            Box("Path_Work", world, new Vector3(0f, 0.005f, -5.3f), new Vector3(10.5f, 0.02f, 2.4f), dirt, false);
            Box("Path_Door", world, new Vector3(4f, 0.006f, -5f), new Vector3(1.8f, 0.02f, 4f), dirt, false);
            BuildFence(world);
            BuildScenery(world);

            // ---- Nhà kho + dây chuyền tay sát tường nam (cạnh ruộng mè) ----
            // Từ tây sang đông: đập → sàng → rang → thùng mè → bàn đóng gói → thùng bán → cửa kho.
            var barn = BuildBarn(world);
            var workLine = new GameObject("WorkLine").transform;
            workLine.SetParent(world, false);
            var packing = PackingStationBuilder.Build(workLine, new Vector3(1.38f, 0f, -4.05f), Quaternion.identity, infiniteSeeds: false);
            var scoop = packing.root.transform.Find("Scoop");
            if (scoop != null) scoop.gameObject.AddComponent<ScoopUpgrade>();
            // Bảng nâng cấp treo trên tường, ngay sau bàn đóng gói
            var board = Box("UpgradeBoard", workLine, new Vector3(1.38f, 1.85f, -3.17f), new Vector3(1.6f, 0.9f, 0.08f), darkWood);
            board.AddComponent<UpgradeBoard>();
            Box("Paper", board.transform, new Vector3(0f, 0.03f, -0.6f), new Vector3(0.8f, 0.8f, 0.2f), white, false);

            // ---- Ruộng mè ----
            var bundlePrefab = BuildBundlePrefab();
            var plantPrefab = BuildPlantPrefab(bundlePrefab);
            var field = new GameObject("Field").transform;
            field.SetParent(world, false);
            Box("Soil", field, new Vector3(0f, 0.01f, -12f), new Vector3(13f, 0.04f, 9f), dirt, false);
            for (int x = 0; x < 7; x++)
            for (int z = 0; z < 5; z++)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(plantPrefab, field);
                p.transform.position = new Vector3(-5.4f + x * 1.8f, 0.03f, -8.5f - z * 1.7f);
                p.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
            var harvestSpot = new Vector3(8.5f, 0f, -9f);
            var harvester = BuildHarvesterRobot(field);
            var ahv = field.gameObject.AddComponent<AutoHarvestVisual>();
            SetField(ahv, "harvester", harvester.transform);
            SetVector3(ahv, "fieldMin", new Vector3(-6f, 0f, -16f));
            SetVector3(ahv, "fieldMax", new Vector3(6f, 0f, -8f));
            var harvestVis = BuildStageVisuals(world, StageId.Harvest, harvestSpot, new Vector3(1.8f, 0f, 0f), green, toolPos: new Vector3(2.5f, 0f, -6.9f), toolKind: "sickle");
            Sign(world, StageId.Harvest, new Vector3(5.6f, 2.4f, -7.6f), false);

            // ---- Trạm sơ chế tay: lưng tựa tường nam, mặt nhìn ra ruộng ----
            var thresher = BuildThresher(workLine, new Vector3(-4.2f, 0f, -3.85f));
            var winnower = BuildWinnower(workLine, new Vector3(-2.6f, 0f, -3.75f));
            var roaster = BuildRoaster(workLine, new Vector3(-1.1f, 0f, -3.7f));
            // Bảng tên so le cao thấp để không đè lên nhau (các trạm đứng sát nhau)
            Sign(workLine, StageId.Thresh, new Vector3(-4.2f, 2.0f, -3.5f), true);
            Sign(workLine, StageId.Winnow, new Vector3(-2.6f, 2.7f, -3.5f), true);
            Sign(workLine, StageId.Roast, new Vector3(-1.1f, 2.0f, -3.5f), true);
            Sign(workLine, StageId.Pack, new Vector3(1.38f, 2.75f, -3.5f), true);

            // ---- Bãi máy (phía tây): máy tự động mọc ra ở đây khi nâng cấp ----
            var yard = new GameObject("MachineYard").transform;
            yard.SetParent(world, false);
            Box("YardFloor", yard, new Vector3(-12f, 0.01f, -4f), new Vector3(10f, 0.04f, 20f), Mat("Concrete", new Color(0.78f, 0.75f, 0.7f)), false);
            var machineCopy = new Vector3(-2.6f, 0f, 0f);
            BuildStageVisuals(yard, StageId.Thresh, new Vector3(-8.5f, 0f, -3.5f), machineCopy, blue, toolPos: new Vector3(-3.6f, 0f, -5.0f), toolKind: "flail");
            BuildStageVisuals(yard, StageId.Winnow, new Vector3(-8.5f, 0f, -7.5f), machineCopy, yellow, toolPos: new Vector3(-2.05f, 0f, -5.0f), toolKind: "sieve");
            BuildStageVisuals(yard, StageId.Roast, new Vector3(-8.5f, 0f, -11.5f), machineCopy, red, toolPos: new Vector3(-0.55f, 0f, -5.0f), toolKind: "paddle");
            var packSpot = new Vector3(-8.5f, 0f, 1.5f);
            var packVis = BuildStageVisuals(yard, StageId.Pack, packSpot, new Vector3(-1.6f, 0f, 0f), purple, toolPos: Vector3.zero, toolKind: null, scale: 0.7f);
            SetInt(packVis.GetComponent<StageVisuals>(), "maxCopies", 3);

            // ---- Băng chuyền giữa các công đoạn ----
            var flowItem = BuildFlowItemPrefab();
            Flow(world, StageId.Harvest, new Vector3(-4.2f, 0.3f, -7.6f), new Vector3(-4.2f, 0.9f, -3.85f), flowItem, 1.0f);
            Flow(world, StageId.Thresh, new Vector3(-3.6f, 0.8f, -3.85f), new Vector3(-2.9f, 0.9f, -3.75f), flowItem, 0.5f);
            Flow(world, StageId.Winnow, new Vector3(-2.3f, 0.9f, -3.75f), new Vector3(-1.4f, 1.0f, -3.7f), flowItem, 0.5f);
            Flow(world, StageId.Roast, new Vector3(-1.1f, 1.2f, -3.9f), packing.seedSource.transform.position + Vector3.up * 0.5f, flowItem, 0.8f);
            var packFlowItem = BuildPackItemPrefab();
            var truckPos = new Vector3(-9f, 0f, 5f);
            Flow(world, StageId.Pack, packSpot + Vector3.up * 0.8f, truckPos + new Vector3(0f, 1.3f, 0f), packFlowItem, 0.8f);
            BuildTruck(world, truckPos);

            // ---- Người thu mua: đứng ngoài góc nhà kho, cạnh cửa ----
            var buyer = BuildBuyer(workLine, new Vector3(5.5f, 0f, -4.6f));

            // ---- Người chơi + hệ thống: đứng trước bàn đóng gói, nhìn vào tường ----
            CommonBuilder.BuildPlayer(new Vector3(0.8f, 0f, -5.4f), 0f);
            var systems = CommonBuilder.BuildSystems();
            var ups = systems.AddComponent<UpgradeState>();
            SetField(ups, "config", AssetDatabase.LoadAssetAtPath<ProductionConfig>(BalanceImporter.ConfigPath));
            var line = systems.AddComponent<ProductionLine>();
            SetField(line, "packingBin", packing.seedSource);
            systems.AddComponent<UpgradeMenu>();
            systems.AddComponent<PauseMenu>();
            systems.AddComponent<GameFlow>();
            BuildConfetti(systems.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath, true);
            Debug.Log("[Seedlionaire] Đã dựng scene " + ScenePath);
        }

        // ================== Vật liệu ==================

        static void Materials()
        {
            wood = Mat("Wood", new Color(0.72f, 0.52f, 0.33f));
            darkWood = Mat("DarkWood", new Color(0.45f, 0.3f, 0.18f));
            grass = Mat("Grass", new Color(0.52f, 0.74f, 0.36f));
            dirt = Mat("Dirt", new Color(0.55f, 0.4f, 0.27f));
            roof = Mat("Roof", new Color(0.78f, 0.32f, 0.24f));
            metal = Mat("Metal", new Color(0.6f, 0.62f, 0.66f), 0.6f);
            red = Mat("Red", new Color(0.85f, 0.3f, 0.25f));
            green = Mat("Green", new Color(0.4f, 0.7f, 0.35f));
            yellow = Mat("Yellow", new Color(0.97f, 0.8f, 0.3f));
            blue = Mat("Blue", new Color(0.35f, 0.55f, 0.85f));
            purple = Mat("Purple", new Color(0.62f, 0.45f, 0.8f));
            sesame = Mat("Sesame", PackingStationBuilder.SesameColor, 0.35f);
            stem = Mat("Stem", new Color(0.45f, 0.62f, 0.25f));
            white = Mat("White", new Color(0.97f, 0.96f, 0.92f));
        }

        // ================== Nhà kho ==================

        static Transform BuildBarn(Transform world)
        {
            var barn = new GameObject("Barn").transform;
            barn.SetParent(world, false);
            const float h = 3.6f;
            // Màu đỏ, mái tối cho hợp với bộ nhà nông trại Quaternius
            var wood = Mat("BarnRed", new Color(0.74f, 0.29f, 0.23f));
            var roof = Mat("BarnRoof", new Color(0.22f, 0.2f, 0.2f));
            Box("Floor", barn, new Vector3(0f, 0.01f, 1f), new Vector3(10f, 0.04f, 8f), Mat("BarnFloor", new Color(0.66f, 0.55f, 0.42f)), false);
            Box("Wall_N", barn, new Vector3(0f, h / 2f, 5f), new Vector3(10f, h, 0.2f), wood);
            Box("Wall_W", barn, new Vector3(-5f, h / 2f, 1f), new Vector3(0.2f, h, 8f), wood);
            // Tường đông có cửa lớn ra sân sơ chế (z -1.5..1.5)
            Box("Wall_E1", barn, new Vector3(5f, h / 2f, 3.75f), new Vector3(0.2f, h, 2.5f), wood);
            Box("Wall_E2", barn, new Vector3(5f, h / 2f, -2.25f), new Vector3(0.2f, h, 1.5f), wood);
            Box("Wall_E_Top", barn, new Vector3(5f, h - 0.5f, 0.75f), new Vector3(0.2f, 1f, 3.5f), wood);
            // Tường nam (dây chuyền tay tựa vào đây), cửa ra ruộng dời sang góc đông (x 3.2..4.8)
            Box("Wall_S1", barn, new Vector3(-0.9f, h / 2f, -3f), new Vector3(8.2f, h, 0.2f), wood);
            Box("Wall_S2", barn, new Vector3(4.95f, h / 2f, -3f), new Vector3(0.3f, h, 0.2f), wood);
            Box("Wall_S_Top", barn, new Vector3(4f, h - 0.5f, -3f), new Vector3(1.6f, 1f, 0.2f), wood);
            var roofL = Box("Roof_L", barn, new Vector3(-2.6f, h + 1.1f, 1f), new Vector3(6f, 0.15f, 8.6f), roof);
            roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            var roofR = Box("Roof_R", barn, new Vector3(2.6f, h + 1.1f, 1f), new Vector3(6f, 0.15f, 8.6f), roof);
            roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
            Box("Gable_N", barn, new Vector3(0f, h + 0.9f, 4.95f), new Vector3(7f, 1.8f, 0.1f), wood, false);
            Box("Gable_S", barn, new Vector3(0f, h + 0.9f, -2.95f), new Vector3(7f, 1.8f, 0.1f), wood, false);
            var lampGo = new GameObject("Lamp");
            lampGo.transform.SetParent(barn, false);
            lampGo.transform.localPosition = new Vector3(0f, 3.2f, 1.2f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 2.5f;
            lamp.color = new Color(1f, 0.85f, 0.6f);
            Box("Bulb", lampGo.transform, Vector3.zero, Vector3.one * 0.15f, Mat("Bulb", new Color(1f, 0.95f, 0.7f)), false);
            return barn;
        }

        static void BuildFence(Transform world)
        {
            var fence = new GameObject("Fence").transform;
            fence.SetParent(world, false);
            const float r = 26f;
            if (ArtLibrary.Has("Quaternius_FarmBuildings/Fence.fbx"))
            {
                // Hàng rào gỗ Quaternius: mỗi đoạn dài ~5,9 m, xếp 9 đoạn mỗi cạnh
                const int n = 9;
                float seg = 2f * r / n;
                float sx = seg / 5.89f;
                for (int side = 0; side < 4; side++)
                for (int i = 0; i < n; i++)
                {
                    float k = -r + seg * (i + 0.5f);
                    (Vector3 p, float yaw) = side switch
                    {
                        0 => (new Vector3(k, 0f, r), 0f),
                        1 => (new Vector3(k, 0f, -r), 180f),
                        2 => (new Vector3(r, 0f, k), 90f),
                        _ => (new Vector3(-r, 0f, k), -90f),
                    };
                    var f = ArtLibrary.Place("Quaternius_FarmBuildings/" + (i % 3 == 1 ? "Fence2.fbx" : "Fence.fbx"), fence, p, yaw);
                    f.transform.localScale = Vector3.Scale(f.transform.localScale, new Vector3(sx, 1f, 1f));
                }
            }
            else
            {
                for (int side = 0; side < 4; side++)
                for (float k = -r; k <= r; k += 2f)
                {
                    Vector3 p = side switch
                    {
                        0 => new Vector3(k, 0f, r),
                        1 => new Vector3(k, 0f, -r),
                        2 => new Vector3(r, 0f, k),
                        _ => new Vector3(-r, 0f, k),
                    };
                    Box("Post", fence, p + Vector3.up * 0.5f, new Vector3(0.15f, 1f, 0.15f), darkWood, false);
                }
                Box("Rail_N", fence, new Vector3(0f, 0.7f, r), new Vector3(2 * r, 0.1f, 0.06f), wood, false);
                Box("Rail_S", fence, new Vector3(0f, 0.7f, -r), new Vector3(2 * r, 0.1f, 0.06f), wood, false);
                Box("Rail_E", fence, new Vector3(r, 0.7f, 0f), new Vector3(0.06f, 0.1f, 2 * r), wood, false);
                Box("Rail_W", fence, new Vector3(-r, 0.7f, 0f), new Vector3(0.06f, 0.1f, 2 * r), wood, false);
            }
            // Tường vô hình để không đi ra khỏi nông trại
            foreach (var (pos, size) in new[] {
                         (new Vector3(0, 1.5f, r), new Vector3(2 * r, 3, 0.2f)), (new Vector3(0, 1.5f, -r), new Vector3(2 * r, 3, 0.2f)),
                         (new Vector3(r, 1.5f, 0), new Vector3(0.2f, 3, 2 * r)), (new Vector3(-r, 1.5f, 0), new Vector3(0.2f, 3, 2 * r)) })
            {
                var go = new GameObject("Bound");
                go.transform.SetParent(fence, false);
                go.transform.localPosition = pos;
                go.AddComponent<BoxCollider>().size = size;
            }
        }

        // ================== Cảnh trang trí (model CC0) ==================

        // Các vùng làm việc: không mọc cỏ, cây, đá ở đây (x/z min, x/z max)
        static readonly Rect[] KeepClear =
        {
            Rect.MinMaxRect(-6.5f, -4.5f, 6.5f, 6.5f),     // nhà kho + dải đất trước tường nam
            Rect.MinMaxRect(-7.5f, -17.5f, 7.5f, -6.5f),   // ruộng mè
            Rect.MinMaxRect(-23f, -15f, -6f, 7.5f),        // bãi máy (máy mọc thêm về phía tây) + xe tải
            Rect.MinMaxRect(1.5f, -8f, 10.5f, -3f),        // người thu mua, lối ra cửa kho
            Rect.MinMaxRect(7f, -11f, 19.5f, -7f),           // chỗ máy gặt mọc thêm
        };

        static bool IsClear(float x, float z, float margin)
        {
            foreach (var r in KeepClear)
                if (x > r.xMin - margin && x < r.xMax + margin && z > r.yMin - margin && z < r.yMax + margin) return false;
            return true;
        }

        static void BuildScenery(Transform world)
        {
            if (!ArtLibrary.Has("Quaternius_NatureMegaKit/CommonTree_1.fbx")) return;
            var root = new GameObject("Scenery").transform;
            root.SetParent(world, false);
            var state = Random.state;
            Random.InitState(3103); // cố định để mỗi lần dựng lại cảnh giống nhau

            // Nhà nông trại làm phông nền (không vào được, có va chạm)
            const string F = "Quaternius_FarmBuildings/";
            ArtLibrary.Place(F + "Silo_House.fbx", root, new Vector3(14f, 0f, 14f), -150f, 1f, true);
            ArtLibrary.Place(F + "Windmill.fbx", root, new Vector3(18f, 0f, -16f), -60f, 1f, true);
            ArtLibrary.Place(F + "WaterTower.fbx", root, new Vector3(-20f, 0f, 16f), 0f, 1f, true);
            ArtLibrary.Place(F + "ChickenCoop.fbx", root, new Vector3(13f, 0f, 3f), -90f, 1f, true);
            ArtLibrary.Place(F + "Well.fbx", root, new Vector3(9f, 0f, 9f), 20f, 1f, true);
            ArtLibrary.Place(F + "OpenBarn.fbx", root, new Vector3(-2f, 0f, 16f), 180f, 1f, true);
            // Ngoài hàng rào, xa xa
            ArtLibrary.Place(F + "BigBarn.fbx", root, new Vector3(-36f, 0f, 30f), 140f, 1.2f);
            ArtLibrary.Place(F + "TowerWindmill.fbx", root, new Vector3(38f, 0f, 34f), -130f, 1.2f);
            ArtLibrary.Place(F + "Silo.fbx", root, new Vector3(40f, 0f, -30f), 0f, 1.2f);

            // Vòng cây ngoài hàng rào
            const string N = "Quaternius_NatureMegaKit/";
            string[] trees = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_1", "Pine_2", "Pine_3" };
            for (int i = 0; i < 70; i++)
            {
                float a = i / 70f * Mathf.PI * 2f + Random.Range(-0.04f, 0.04f);
                float d = Random.Range(29f, 44f);
                var p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                // Cây ngoài hàng rào: vẫn đổ bóng nhưng ẩn khi rất xa.
                ArtLibrary.MakeSmallDetail(ArtLibrary.Place(N + trees[Random.Range(0, trees.Length)] + ".fbx", root, p, Random.Range(0f, 360f), Random.Range(0.9f, 1.3f)), 0.01f, true);
            }

            // Vài cây to trong nông trại cho có bóng mát
            foreach (var p in new[] { new Vector3(20f, 0f, -4f), new Vector3(22f, 0f, 20f), new Vector3(-22f, 0f, -20f), new Vector3(8f, 0f, 21f), new Vector3(-12f, 0f, 21f), new Vector3(16f, 0f, -22f) })
            {
                var t = ArtLibrary.Place(N + trees[Random.Range(0, 5)] + ".fbx", root, p, Random.Range(0f, 360f), Random.Range(0.9f, 1.1f));
                ArtLibrary.AddTrunkCollider(t, 0.35f, 3f);
            }

            // Bụi cây, đá dọc hàng rào bên trong
            for (int i = 0; i < 28; i++)
            {
                int side = i % 4;
                float k = Random.Range(-23f, 23f);
                float e = Random.Range(23.2f, 24.6f);
                var p = side switch { 0 => new Vector3(k, 0f, e), 1 => new Vector3(k, 0f, -e), 2 => new Vector3(e, 0f, k), _ => new Vector3(-e, 0f, k) };
                if (!IsClear(p.x, p.z, 1.5f)) continue;
                bool rock = Random.value < 0.25f;
                var go = ArtLibrary.Place(N + (rock ? "Rock_Medium_" + Random.Range(1, 4) : (Random.value < 0.5f ? "Bush_Common" : "Bush_Common_Flowers")) + ".fbx",
                    root, p, Random.Range(0f, 360f), rock ? Random.Range(0.4f, 0.7f) : Random.Range(0.8f, 1.2f), rock);
            }

            // Cỏ, hoa, cỏ ba lá rải khắp chỗ trống
            string[] small = { "Grass_Common_Short", "Grass_Common_Short", "Grass_Wispy_Short", "Grass_Wispy_Short", "Grass_Common_Tall", "Grass_Wispy_Tall", "Clover_1", "Clover_2", "Plant_7", "Flower_3_Group", "Flower_4_Group", "Plant_1" };
            int placed = 0;
            for (int tries = 0; tries < 900 && placed < 260; tries++)
            {
                float x = Random.Range(-25f, 25f), z = Random.Range(-25f, 25f);
                if (!IsClear(x, z, 0.4f)) continue;
                string m = small[Random.Range(0, small.Length)];
                float s = m.StartsWith("Flower") ? Random.Range(0.3f, 0.45f) : Random.Range(0.35f, 0.6f);
                ArtLibrary.MakeSmallDetail(ArtLibrary.Place(N + m + ".fbx", root, new Vector3(x, 0f, z), Random.Range(0f, 360f), s));
                placed++;
            }

            // Sỏi nhỏ dọc lối đi ra cửa kho
            for (int i = 0; i < 14; i++)
                ArtLibrary.MakeSmallDetail(ArtLibrary.Place(N + "Pebble_Round_" + Random.Range(1, 4) + ".fbx", root,
                    new Vector3(Random.Range(2.8f, 5.2f), 0.01f, Random.Range(-7f, -3.4f)), Random.Range(0f, 360f), Random.Range(0.6f, 1f)));

            Random.state = state;
        }

        // ================== Ruộng ==================

        static GameObject BuildBundlePrefab()
        {
            var b = new GameObject("SesameBundle");
            // Model Blender (gốc ở giữa bó), không có thì dùng khối
            if (GeneratedArt.Place("SesameBundle", b.transform, Vector3.zero, spinners: false) == null)
            {
                var body = Cylinder("Stalks", b.transform, Vector3.zero, new Vector3(0.22f, 0.32f, 0.22f), stem);
                Object.DestroyImmediate(body.GetComponent<Collider>());
                Cylinder("Tie", b.transform, Vector3.zero, new Vector3(0.24f, 0.04f, 0.24f), Mat("Rope", new Color(0.8f, 0.65f, 0.4f)), false);
                Box("Pods", b.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.26f, 0.12f, 0.26f), sesame, false);
            }
            var col = b.AddComponent<CapsuleCollider>();
            col.radius = 0.12f; col.height = 0.72f; col.direction = 1;
            MakeDynamic(b, 1.5f);
            var g = b.AddComponent<Grabbable>();
            g.promptKey = "prompt_grab_bundle";
            g.handling = 0.8f;
            b.AddComponent<SesameBundle>();
            return SavePrefab(b, "SesameBundle");
        }

        static GameObject BuildPlantPrefab(GameObject bundle)
        {
            var p = new GameObject("SesamePlant");
            var stalks = Empty("Stalks", p.transform, Vector3.zero).transform;
            var plantModel = GeneratedArt.Place("SesamePlant", stalks, Vector3.zero, spinners: false);
            if (plantModel != null)
            {
                // FBX có SesamePlant_LOD0 (đầy đủ) và _LOD1 (giản lược): Unity tự tạo LODGroup.
                // Đặt ngưỡng: cây chiếm trên 18% chiều cao màn hình mới vẽ bản đầy đủ; bản nhẹ không bao giờ ẩn.
                var lodGroup = plantModel.GetComponentInChildren<LODGroup>();
                if (lodGroup != null)
                {
                    var lods = lodGroup.GetLODs();
                    if (lods.Length >= 2)
                    {
                        lods[0].screenRelativeTransitionHeight = 0.18f;
                        for (int i = 1; i < lods.Length; i++) lods[i].screenRelativeTransitionHeight = 0f;
                        lodGroup.SetLODs(new[] { lods[0], lods[lods.Length - 1] });
                    }
                }
            }
            else
            {
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var s = Cylinder("Stem", stalks, new Vector3(Mathf.Cos(a) * 0.08f, 0.55f, Mathf.Sin(a) * 0.08f), new Vector3(0.05f, 0.55f, 0.05f), stem, false);
                s.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 6f, 0f, Mathf.Cos(a) * 6f);
                for (int k = 0; k < 3; k++)
                    Box("Pod", s.transform, new Vector3(0.9f, 0.1f + k * 0.3f, 0f), new Vector3(1.2f, 0.12f, 1.2f), sesame, false);
            }
            Box("Leaves", stalks, new Vector3(0f, 0.9f, 0f), new Vector3(0.45f, 0.08f, 0.45f), Mat("Leaf", new Color(0.35f, 0.6f, 0.22f)), false);
            }
            var col = p.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.55f, 0f); col.radius = 0.25f; col.height = 1.1f;
            col.isTrigger = false;
            var plant = p.AddComponent<SesamePlant>();
            SetField(plant, "stalks", stalks);
            SetField(plant, "bundlePrefab", bundle);
            // Cây không cản người chơi đi xuyên (chỉ để nhắm vào): đặt layer IgnorePlayer qua collider trigger riêng
            return SavePrefab(p, "SesamePlant");
        }

        static GameObject BuildHarvesterRobot(Transform parent)
        {
            var h = new GameObject("Harvester");
            h.transform.SetParent(parent, false);
            h.transform.localPosition = new Vector3(0f, 0f, -12f);
            // Máy gặt mini (Blender), mặt trước hướng +Z theo đường chạy
            if (GeneratedArt.Place("Harvest_L2", h.transform, Vector3.zero, yaw: 180f) != null)
            {
                h.SetActive(false);
                return h;
            }
            Box("Body", h.transform, new Vector3(0f, 0.6f, 0f), new Vector3(1.1f, 0.7f, 1.4f), green, false);
            Box("Cab", h.transform, new Vector3(0f, 1.2f, -0.2f), new Vector3(0.8f, 0.6f, 0.7f), Mat("Glass", new Color(0.7f, 0.85f, 0.95f), 0.8f), false);
            var reel = Cylinder("Reel", h.transform, new Vector3(0f, 0.5f, 0.85f), new Vector3(0.4f, 0.65f, 0.4f), yellow, false);
            reel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var sp = reel.AddComponent<Spinner>();
            sp.axis = Vector3.up; sp.degreesPerSecond = 360f;
            foreach (var x in new[] { -0.5f, 0.5f })
            foreach (var z in new[] { -0.45f, 0.45f })
            {
                var w = Cylinder("Wheel", h.transform, new Vector3(x, 0.25f, z), new Vector3(0.5f, 0.08f, 0.5f), darkWood, false);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            h.SetActive(false);
            return h;
        }

        // ================== Sân sơ chế ==================

        static GameObject BuildThresher(Transform parent, Vector3 pos)
        {
            var root = Empty("Thresher", parent, pos);
            var tub = OpenBox("Tub", root.transform, Vector3.zero, new Vector3(1.3f, 0.7f, 1.1f), 0.08f, wood);
            var straw = Box("Straw", tub.transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.1f, 0.25f, 0.9f), sesame, false);
            if (GeneratedArt.Place("ThreshTub", root.transform, Vector3.zero, spinners: false) != null)
                GeneratedArt.HideRenderers(tub); // giữ thành thùng để va chạm
            var hopper = Trigger("Hopper", root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(1.15f, 0.8f, 0.95f));
            hopper.gameObject.AddComponent<BundleHopper>();
            var flail = Empty("Flail", root.transform, new Vector3(0f, 1.05f, 0f));
            var stick = Cylinder("Stick", flail.transform, Vector3.zero, new Vector3(0.08f, 0.45f, 0.08f), darkWood, false);
            stick.transform.localRotation = Quaternion.Euler(0f, 0f, 70f);
            var ws = root.AddComponent<WorkStation>();
            SetInt(ws, "stage", (int)StageId.Thresh);
            SetInt(ws, "mode", (int)WorkStation.Mode.Click);
            SetString(ws, "verbKey", "prompt_thresh");
            SetString(ws, "emptyKey", "station_empty_thresh");
            SetString(ws, "sound", "thresh");
            SetField(ws, "workPart", flail.transform);
            SetField(ws, "workParticles", Particles(root.transform, new Vector3(0f, 0.6f, 0f), new Color(0.9f, 0.8f, 0.45f), 0.6f, -1f));
            return root;
        }

        static GameObject BuildWinnower(Transform parent, Vector3 pos)
        {
            var root = Empty("Winnower", parent, pos);
            var stand = Box("Stand", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.8f, 0.8f), darkWood);
            var basket = Empty("Basket", root.transform, new Vector3(0f, 0.85f, 0f));
            if (GeneratedArt.Place("WinnowStand", root.transform, Vector3.zero, spinners: false) != null &&
                GeneratedArt.Place("WinnowTray", basket.transform, new Vector3(0f, -0.02f, 0f), spinners: false) != null)
            {
                GeneratedArt.HideRenderers(stand);
            }
            else
            {
                Cylinder("Tray", basket.transform, Vector3.zero, new Vector3(1.1f, 0.03f, 1.1f), Mat("Bamboo", new Color(0.85f, 0.7f, 0.42f)), false);
                Cylinder("Seeds", basket.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.7f, 0.02f, 0.7f), sesame, false);
            }
            var ws = root.AddComponent<WorkStation>();
            SetInt(ws, "stage", (int)StageId.Winnow);
            SetInt(ws, "mode", (int)WorkStation.Mode.Hold);
            SetString(ws, "verbKey", "prompt_winnow");
            SetString(ws, "emptyKey", "station_empty_winnow");
            SetString(ws, "sound", "winnow");
            SetField(ws, "workPart", basket.transform);
            SetField(ws, "workParticles", Particles(root.transform, new Vector3(0f, 1f, 0f), new Color(0.75f, 0.62f, 0.4f, 0.8f), 1.2f, -0.2f));
            return root;
        }

        static GameObject BuildRoaster(Transform parent, Vector3 pos)
        {
            var root = Empty("Roaster", parent, pos);
            var stove = Box("Stove", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.9f), Mat("Brick", new Color(0.7f, 0.38f, 0.28f)));
            if (GeneratedArt.Place("RoastStove", root.transform, Vector3.zero, scale: 0.9f, spinners: false) != null)
                GeneratedArt.HideRenderers(stove);
            else
            {
                Box("Fire", root.transform, new Vector3(0f, 0.25f, -0.46f), new Vector3(0.4f, 0.25f, 0.02f), Mat("Fire", new Color(1f, 0.55f, 0.15f)), false);
                Cylinder("Wok", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.8f, 0.06f, 0.8f), Mat("Iron", new Color(0.25f, 0.25f, 0.27f), 0.5f), false);
                Cylinder("Seeds", root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.02f, 0.6f), Mat("Roasted", new Color(0.8f, 0.6f, 0.35f)), false);
            }
            var paddle = Empty("Paddle", root.transform, new Vector3(0f, 1.05f, 0f));
            var stick = Cylinder("Stick", paddle.transform, new Vector3(0.1f, 0.1f, 0f), new Vector3(0.05f, 0.35f, 0.05f), darkWood, false);
            stick.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            var ws = root.AddComponent<WorkStation>();
            SetInt(ws, "stage", (int)StageId.Roast);
            SetInt(ws, "mode", (int)WorkStation.Mode.Hold);
            SetString(ws, "verbKey", "prompt_roast");
            SetString(ws, "emptyKey", "station_empty_roast");
            SetString(ws, "sound", "roast");
            SetField(ws, "workPart", paddle.transform);
            SetField(ws, "workParticles", Particles(root.transform, new Vector3(0f, 1f, 0f), new Color(0.9f, 0.9f, 0.9f, 0.6f), 1.5f, -0.3f));
            return root;
        }

        static ParticleSystem Particles(Transform parent, Vector3 pos, Color color, float speed, float gravity)
        {
            var go = Empty("Particles", parent, pos);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.9f;
            main.startSpeed = speed;
            main.startSize = 0.07f;
            main.startColor = color;
            main.gravityModifier = gravity;
            var em = ps.emission; em.rateOverTime = 0;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = 0.4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(color.a, 0), new GradientAlphaKey(0f, 1) });
            col.color = grad;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat("Puff", Color.white);
            return ps;
        }

        // ================== Máy theo cấp ==================

        static GameObject BuildStageVisuals(Transform parent, StageId stage, Vector3 machinePos, Vector3 copyOffset, Material accent,
            Vector3 toolPos, string toolKind, float scale = 1f)
        {
            var root = new GameObject("Machines_" + stage);
            root.transform.SetParent(parent, false);
            var sv = root.AddComponent<StageVisuals>();
            SetInt(sv, "stage", (int)stage);
            SetVector3(sv, "copyOffset", copyOffset);

            if (toolKind != null)
            {
                var tool = BuildTool(root.transform, toolPos, toolKind);
                SetField(sv, "tool", tool);
            }

            var so = new SerializedObject(sv);
            var arr = so.FindProperty("machines");
            arr.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var m = BuildMachine(root.transform, stage, machinePos, i + 2, accent, scale);
                arr.GetArrayElementAtIndex(i).objectReferenceValue = m;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static GameObject BuildTool(Transform parent, Vector3 pos, string kind)
        {
            var t = Empty("Tool_" + kind, parent, pos);
            Box("Crate", t.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 0.5f), wood);
            string model = kind switch { "sickle" => "Tool_Sickle", "flail" => "Tool_DoubleFlail", "sieve" => "Tool_PremiumTray", _ => "Tool_MagicPaddle" };
            var placed = kind == "sieve"
                ? GeneratedArt.Place(model, t.transform, new Vector3(0f, 0.4f, 0f), scale: 0.6f, spinners: false)
                : GeneratedArt.Place(model, t.transform, new Vector3(0f, 0.4f, 0f), yaw: 20f, scale: 0.9f, spinners: false);
            if (placed != null) kind = "model";
            switch (kind)
            {
                case "sickle":
                    Cylinder("Handle", t.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.05f, 0.18f, 0.05f), darkWood, false);
                    Box("Blade", t.transform, new Vector3(0.12f, 0.75f, 0f), new Vector3(0.3f, 0.04f, 0.02f), metal, false);
                    break;
                case "flail":
                    Cylinder("Handle", t.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.06f, 0.3f, 0.06f), darkWood, false);
                    Cylinder("Swing", t.transform, new Vector3(0.12f, 0.95f, 0f), new Vector3(0.07f, 0.15f, 0.07f), wood, false);
                    break;
                case "sieve":
                    Cylinder("Sieve", t.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.05f, 0.6f), metal, false);
                    break;
                case "model":
                    break;
                default:
                    Cylinder("Paddle", t.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.05f, 0.3f, 0.05f), darkWood, false);
                    Box("Blade", t.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.15f, 0.12f, 0.02f), wood, false);
                    break;
            }
            Box("Star", t.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.15f, 0.15f, 0.15f), yellow, false)
                .AddComponent<Spinner>().degreesPerSecond = 90f;
            t.SetActive(false);
            return t;
        }

        /// <summary>Máy khối xám: cấp 2 nhỏ, cấp 3 to có ống khói, cấp 4 khổng lồ phi lý.</summary>
        static GameObject BuildMachine(Transform parent, StageId stage, Vector3 pos, int level, Material accent, float scale)
        {
            var m = Empty($"Machine_L{level}", parent, pos);
            m.transform.localScale = Vector3.one * scale;
            var t = m.transform;
            // Model Blender theo công đoạn + cấp; giữ bề ngang như khối cũ để các bản sao không chồng nhau
            float width = level == 2 ? 1.2f : level == 3 ? 1.7f : 2.3f;
            if (GeneratedArt.Place($"{stage}_L{level}", t, Vector3.zero, fitWidth: width, collider: true) != null)
            {
                m.SetActive(false);
                return m;
            }
            switch (level)
            {
                case 2:
                    Box("Body", t, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 1.1f), metal);
                    Box("Stripe", t, new Vector3(0f, 0.9f, -0.56f), new Vector3(1.0f, 0.15f, 0.02f), accent, false);
                    var w = Cylinder("Wheel", t, new Vector3(0.58f, 0.6f, 0f), new Vector3(0.6f, 0.05f, 0.6f), accent, false);
                    w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    w.AddComponent<Spinner>().degreesPerSecond = 240f;
                    break;
                case 3:
                    Box("Body", t, new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 1.6f, 1.4f), accent);
                    Box("Panel", t, new Vector3(0f, 0.9f, -0.71f), new Vector3(1.2f, 0.6f, 0.02f), white, false);
                    Cylinder("Chimney", t, new Vector3(0.5f, 2.0f, 0.3f), new Vector3(0.25f, 0.5f, 0.25f), metal, false)
                        .AddComponent<Spinner>().bob = 0.05f;
                    foreach (var x in new[] { -0.5f, 0.3f })
                    {
                        var g = Cylinder("Gear", t, new Vector3(x, 1.2f, -0.75f), new Vector3(0.4f, 0.04f, 0.4f), yellow, false);
                        g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        g.AddComponent<Spinner>().degreesPerSecond = x < 0 ? 300f : -300f;
                    }
                    Box("Belt", t, new Vector3(0f, 0.3f, -1.2f), new Vector3(1.4f, 0.1f, 1f), Mat("Belt", new Color(0.2f, 0.2f, 0.22f)), false);
                    break;
                default:
                    Box("Base", t, new Vector3(0f, 0.6f, 0f), new Vector3(2.2f, 1.2f, 2.2f), metal);
                    var tower = Box("Tower", t, new Vector3(0f, 2.2f, 0f), new Vector3(1.4f, 2f, 1.4f), accent, false);
                    tower.AddComponent<Spinner>().degreesPerSecond = 40f;
                    var dish = Cylinder("Dish", t, new Vector3(0f, 3.6f, 0f), new Vector3(1.8f, 0.08f, 1.8f), yellow, false);
                    dish.AddComponent<Spinner>().degreesPerSecond = -120f;
                    var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    orb.name = "Orb";
                    Object.DestroyImmediate(orb.GetComponent<Collider>());
                    orb.transform.SetParent(t, false);
                    orb.transform.localPosition = new Vector3(0f, 4.1f, 0f);
                    orb.transform.localScale = Vector3.one * 0.6f;
                    orb.GetComponent<MeshRenderer>().sharedMaterial = Mat("Glow", new Color(0.6f, 1f, 0.9f), 0.9f);
                    var sp = orb.AddComponent<Spinner>(); sp.bob = 0.25f; sp.bobSpeed = 3f;
                    break;
            }
            m.SetActive(false);
            return m;
        }

        static void Sign(Transform parent, StageId stage, Vector3 pos, bool showInput)
        {
            var go = Empty("Sign_" + stage, parent, pos);
            var s = go.AddComponent<StationSign>();
            SetInt(s, "stage", (int)stage);
            var so = new SerializedObject(s);
            so.FindProperty("showInput").boolValue = showInput;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject BuildFlowItemPrefab()
        {
            var go = Box("Sack", null, Vector3.zero, new Vector3(0.25f, 0.18f, 0.3f), Mat("Sack", new Color(0.85f, 0.75f, 0.55f)), false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return SavePrefab(go, "FlowSack");
        }

        static GameObject BuildPackItemPrefab()
        {
            var go = Box("Pack", null, Vector3.zero, new Vector3(0.16f, 0.22f, 0.08f), Mat("Bag", new Color(0.98f, 0.82f, 0.4f), 0.4f), false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return SavePrefab(go, "FlowPack");
        }

        static void Flow(Transform parent, StageId stage, Vector3 from, Vector3 to, GameObject item, float arc)
        {
            var go = new GameObject("Flow_" + stage);
            go.transform.SetParent(parent, false);
            var a = Empty("From", go.transform, from);
            var b = Empty("To", go.transform, to);
            var f = go.AddComponent<FlowVisual>();
            SetInt(f, "stage", (int)stage);
            SetField(f, "from", a.transform);
            SetField(f, "to", b.transform);
            SetField(f, "itemPrefab", item);
            SetFloat(f, "arcHeight", arc);
        }

        static void BuildTruck(Transform parent, Vector3 pos)
        {
            var t = Empty("Truck", parent, pos);
            t.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // Xe tải Kenney (CC0) nếu có, không thì dựng bằng khối
            var model = ArtLibrary.Place("Kenney_CarKit/delivery.fbx", t.transform, Vector3.zero, 0f, 1.35f, true);
            if (model != null) return;
            Box("Bed", t.transform, new Vector3(0f, 0.9f, -0.6f), new Vector3(1.8f, 0.9f, 2.6f), blue);
            Box("Cab", t.transform, new Vector3(0f, 1.1f, 1.3f), new Vector3(1.8f, 1.4f, 1.2f), white);
            Box("Window", t.transform, new Vector3(0f, 1.4f, 1.91f), new Vector3(1.5f, 0.5f, 0.02f), Mat("Glass", new Color(0.7f, 0.85f, 0.95f), 0.8f), false);
            foreach (var x in new[] { -0.9f, 0.9f })
            foreach (var z in new[] { -1.2f, 1.3f })
            {
                var w = Cylinder("Wheel", t.transform, new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.12f, 0.8f), Mat("Tire", new Color(0.15f, 0.15f, 0.15f)), false);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        // ================== Người thu mua ==================

        static GameObject BuildBuyer(Transform parent, Vector3 pos)
        {
            var b = Empty("Buyer_ChuTu", parent, pos);
            b.transform.localRotation = Quaternion.Euler(0f, -110f, 0f);
            // Nhân vật Kenney (CC0) mặc da chú Tư, đội nón lá, có động tác đứng yên
            var kenney = GeneratedArt.PlaceChuTu(b.transform);
            if (kenney.HasValue)
            {
                var col = b.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.85f, 0f); col.radius = 0.3f; col.height = 1.7f;
                var anchorK = Empty("BubbleAnchor", b.transform, new Vector3(0f, 2.25f, 0f));
                var buyerK = b.AddComponent<Buyer>();
                SetField(buyerK, "head", kenney.Value.head);
                SetField(buyerK, "bubbleAnchor", anchorK.transform);
                return b;
            }
            var body = Cylinder("Body", b.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.55f, 0.55f, 0.45f), Mat("Shirt", new Color(0.3f, 0.6f, 0.75f)));
            Box("Pants", b.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.5f, 0.35f), Mat("Pants", new Color(0.25f, 0.25f, 0.3f)), false);
            var head = Empty("Head", b.transform, new Vector3(0f, 1.45f, 0f));
            var face = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            face.name = "Face";
            face.transform.SetParent(head.transform, false);
            face.transform.localScale = Vector3.one * 0.42f;
            face.GetComponent<MeshRenderer>().sharedMaterial = Mat("Skin", new Color(0.92f, 0.72f, 0.55f));
            Object.DestroyImmediate(face.GetComponent<Collider>());
            var eyeMat = Mat("Eye", new Color(0.1f, 0.08f, 0.06f));
            Box("Eye_L", head.transform, new Vector3(-0.08f, 0.04f, 0.19f), new Vector3(0.05f, 0.07f, 0.02f), eyeMat, false);
            Box("Eye_R", head.transform, new Vector3(0.08f, 0.04f, 0.19f), new Vector3(0.05f, 0.07f, 0.02f), eyeMat, false);
            Box("Mustache", head.transform, new Vector3(0f, -0.06f, 0.2f), new Vector3(0.18f, 0.04f, 0.03f), eyeMat, false);
            var hat = Cylinder("Hat", head.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.08f, 0.6f), Mat("Straw", new Color(0.9f, 0.8f, 0.5f)), false);
            Cylinder("HatTop", hat.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.6f, 1.5f, 0.6f), Mat("Straw", new Color(0.9f, 0.8f, 0.5f)), false);
            var anchor = Empty("BubbleAnchor", b.transform, new Vector3(0f, 2.25f, 0f));
            var buyer = b.AddComponent<Buyer>();
            SetField(buyer, "head", head.transform);
            SetField(buyer, "bubbleAnchor", anchor.transform);
            return b;
        }

        static void BuildConfetti(Transform parent)
        {
            var go = Empty("Confetti", parent, Vector3.zero);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 3f;
            main.startLifetime = 4f; main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.4f));
            main.gravityModifier = 0.4f;
            main.useUnscaledTime = true;
            main.maxParticles = 2000;
            var em = ps.emission; em.rateOverTime = 300;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 50f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat("Confetti", Color.white);
            go.AddComponent<Confetti>();
        }
    }
}
