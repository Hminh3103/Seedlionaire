using Seedlionaire.Packing;
using UnityEngine;
using static Seedlionaire.EditorTools.BuildKit;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Dựng bàn đóng gói (thùng mè, muỗng, chồng túi, máy ép, nhãn, thùng giao hàng)
    /// và tạo prefab túi/nhãn. Dùng chung cho scene thử và scene nông trại.
    /// </summary>
    public static class PackingStationBuilder
    {
        public static readonly Color SesameColor = new(0.93f, 0.84f, 0.62f);

        public class Result
        {
            public GameObject root;
            public SeedSource seedSource;
            public Transform autoPackerSpot; // chỗ đặt máy đóng gói tự động (nâng cấp)
        }

        /// <param name="parent">Cha của bàn.</param>
        /// <param name="localPos">Vị trí giữa mép trước bàn (chỗ người chơi đứng nhìn vào), bàn kéo dài theo +Z.</param>
        /// <param name="infiniteSeeds">Thùng mè không bao giờ hết (bản thử).</param>
        public static Result Build(Transform parent, Vector3 localPos, Quaternion localRot, bool infiniteSeeds)
        {
            var tableMat = Mat("Table", new Color(0.72f, 0.68f, 0.62f));
            var binMat = Mat("SeedBin", new Color(0.45f, 0.47f, 0.55f));
            var sesameMat = Mat("Sesame", SesameColor, 0.35f);
            var metalMat = Mat("Metal", new Color(0.6f, 0.62f, 0.66f), 0.6f);
            var redMat = Mat("Red", new Color(0.85f, 0.3f, 0.25f));
            var greenMat = Mat("Green", new Color(0.4f, 0.7f, 0.35f));
            var bagMat = Mat("Bag", new Color(0.98f, 0.82f, 0.4f), 0.4f);
            var labelMat = Mat("Label", new Color(0.98f, 0.97f, 0.92f));
            var paperMat = Mat("Paper", new Color(0.95f, 0.75f, 0.35f));

            var root = new GameObject("PackingStation");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = localRot;
            var t = root.transform;

            // Bàn: mặt cao 0.9m, rộng 2m (X) x sâu 0.8m (Z), mép trước ở z = 0.
            const float top = 0.9f;
            var table = Empty("Table", t, new Vector3(0f, 0f, 0.4f)).transform;
            Box("Top", table, new Vector3(0f, top - 0.025f, 0f), new Vector3(2f, 0.05f, 0.8f), tableMat);
            foreach (var x in new[] { -0.92f, 0.92f })
            foreach (var z in new[] { -0.33f, 0.33f })
                Box("Leg", table, new Vector3(x, (top - 0.05f) / 2f, z), new Vector3(0.07f, top - 0.05f, 0.07f), tableMat);

            // ---- Thùng mè (đặt dưới đất trên bục thấp, bên trái bàn, giống thùng giao hàng) ----
            var binStand = Box("BinStand", t, new Vector3(-1.38f, 0.275f, 0.4f), new Vector3(0.5f, 0.55f, 0.5f), tableMat);
            Object.DestroyImmediate(binStand.GetComponent<Collider>());
            binStand.AddComponent<BoxCollider>();
            var bin = OpenBox("SeedBin", t, new Vector3(-1.38f, 0.55f, 0.4f), new Vector3(0.5f, 0.3f, 0.45f), 0.03f, binMat);
            if (GeneratedArt.Place("SeedBin", t, new Vector3(-1.38f, 0.55f, 0.4f), spinners: false) != null)
                foreach (Transform w in bin.transform) if (w.name.StartsWith("Side_") || w.name == "Bottom") GeneratedArt.HideRenderers(w.gameObject);
            var source = bin.AddComponent<SeedSource>();
            source.infinite = infiniteSeeds;
            source.innerSize = new Vector3(0.44f, 0.27f, 0.39f);
            source.innerBottom = 0.03f;
            source.visualCapacity = 5000f;
            var surface = Box("Seeds", bin.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.44f, 0.2f, 0.39f), sesameMat, false);
            source.surfaceVisual = surface.transform;
            var binCatch = Trigger("Catcher", bin.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.44f, 0.26f, 0.39f));
            binCatch.gameObject.AddComponent<SeedCatcher>().SetReceiver(source);
            // Bảng nhỏ nổi trên thùng: còn bao nhiêu mè
            Empty("BinLabel", bin.transform, new Vector3(0f, 0.75f, 0f)).AddComponent<Seedlionaire.UI.SeedBinLabel>();

            // ---- Muỗng ----
            var scoop = BuildScoop(t, new Vector3(-0.3f, top + 0.005f, 0.25f), metalMat, sesameMat);

            // ---- Prefab túi + nhãn ----
            var bagPrefab = BuildBagPrefab(bagMat, sesameMat, redMat);
            var labelPrefab = BuildLabelPrefab(labelMat, redMat);

            // ---- Chồng túi ----
            var bagStack = Box("BagStack", t, new Vector3(-0.2f, top + 0.04f, 0.62f), new Vector3(0.2f, 0.08f, 0.12f), paperMat);
            if (GeneratedArt.Place("BagStack", t, new Vector3(-0.2f, top, 0.62f), spinners: false) != null)
                GeneratedArt.HideRenderers(bagStack);
            var bagDisp = bagStack.AddComponent<Dispenser>();
            var bagSpawn = Empty("Spawn", t, new Vector3(-0.05f, top + 0.05f, 0.3f));
            SetField(bagDisp, "prefab", bagPrefab);
            SetField(bagDisp, "spawnPoint", bagSpawn.transform);
            SetString(bagDisp, "promptKey", "prompt_take_bag");
            // Đặt sẵn 2 túi trên bàn.
            Object.Instantiate(bagPrefab, t.TransformPoint(new Vector3(0.1f, top + 0.002f, 0.25f)), t.rotation, t).name = "Bag";
            Object.Instantiate(bagPrefab, t.TransformPoint(new Vector3(0.25f, top + 0.002f, 0.3f)), t.rotation, t).name = "Bag";

            // ---- Máy ép ----
            BuildSealer(t, new Vector3(0.55f, top, 0.4f), metalMat, redMat, binMat);

            // ---- Nhãn ----
            var labelStack = Box("LabelStack", t, new Vector3(0.85f, top + 0.03f, 0.62f), new Vector3(0.14f, 0.06f, 0.1f), labelMat);
            Box("Stripe", labelStack.transform, new Vector3(0f, 0.51f, 0f), new Vector3(0.8f, 0.02f, 0.4f), redMat, false);
            var labelDisp = labelStack.AddComponent<Dispenser>();
            var labelSpawn = Empty("Spawn", t, new Vector3(0.82f, top + 0.08f, 0.3f));
            SetField(labelDisp, "prefab", labelPrefab);
            SetField(labelDisp, "spawnPoint", labelSpawn.transform);
            SetString(labelDisp, "promptKey", "prompt_take_label");
            SetInt(labelDisp, "maxAlive", 4);

            // ---- Thùng giao hàng (bên phải bàn) ----
            var crateStand = Box("CrateStand", t, new Vector3(1.38f, 0.275f, 0.4f), new Vector3(0.5f, 0.55f, 0.5f), tableMat);
            var crate = OpenBox("DeliveryCrate", t, new Vector3(1.38f, 0.55f, 0.4f), new Vector3(0.56f, 0.32f, 0.56f), 0.03f, greenMat);
            if (GeneratedArt.Place("DeliveryCrate", t, new Vector3(1.38f, 0.55f, 0.4f), spinners: false) != null)
                foreach (Transform w in crate.transform) if (w.name.StartsWith("Side_") || w.name == "Bottom") GeneratedArt.HideRenderers(w.gameObject);
            var chute = Trigger("SellZone", crate.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.48f, 0.26f, 0.48f));
            chute.gameObject.AddComponent<DeliveryChute>();
            Box("Sign", crate.transform, new Vector3(0f, 0.55f, 0.27f), new Vector3(0.5f, 0.2f, 0.02f), greenMat, false);
            Object.DestroyImmediate(crateStand.GetComponent<Collider>());
            crateStand.AddComponent<BoxCollider>();

            var autoSpot = Empty("AutoPackerSpot", t, new Vector3(0f, 0f, 1.6f)).transform;

            return new Result { root = root, seedSource = source, autoPackerSpot = autoSpot };
        }

        /// <summary>
        /// Muỗng xúc kiểu máng, dùng model Assets/Art/Generated/Scoop (Tools/blender/assets_props.py → small_scoop).
        /// Hệ trục: mũi (đầu hở) chĩa +Z, cán ở -Z, gốc ở giữa đáy. Ống dài 0,17 m, bán kính 0,055 m;
        /// 30% phía sau là ống kín, từ đó mép trên vát xuống tới mũi (mép mũi cao ~0,04 m).
        /// Collider là các khối ghép gần đúng hình máng; không có model thì các khối này hiện ra làm hình tạm.
        /// </summary>
        static GameObject BuildScoop(Transform parent, Vector3 localPos, Material metal, Material sesame)
        {
            const float L = 0.17f, R = 0.055f, wall = 0.006f;
            const float backZ = -L / 2f, closedEnd = -L / 2f + L * 0.3f;
            var scoop = new GameObject("Scoop");
            scoop.transform.SetParent(parent, false);
            scoop.transform.localPosition = localPos;
            var tr = scoop.transform;

            var parts = new System.Collections.Generic.List<GameObject>
            {
                Box("Bottom", tr, new Vector3(0f, wall / 2f, 0f), new Vector3(0.07f, wall, L), metal),
                Box("Side_L", tr, new Vector3(-0.05f, 0.03f, 0f), new Vector3(wall, 0.045f, L), metal),
                Box("Side_R", tr, new Vector3(0.05f, 0.03f, 0f), new Vector3(wall, 0.045f, L), metal),
                // phần ống kín phía sau
                Box("Back_Cap", tr, new Vector3(0f, R, backZ + wall / 2f), new Vector3(0.1f, 2f * R, wall), metal),
                Box("Back_Top", tr, new Vector3(0f, 2f * R - wall / 2f, (backZ + closedEnd) / 2f), new Vector3(0.08f, wall, closedEnd - backZ), metal),
                Box("Back_UpL", tr, new Vector3(-0.047f, 0.08f, (backZ + closedEnd) / 2f), new Vector3(wall, 0.05f, closedEnd - backZ), metal),
                Box("Back_UpR", tr, new Vector3(0.047f, 0.08f, (backZ + closedEnd) / 2f), new Vector3(wall, 0.05f, closedEnd - backZ), metal),
                Box("Handle", tr, new Vector3(0f, 0.068f, backZ - 0.07f), new Vector3(0.025f, 0.025f, 0.13f), metal),
            };

            // Đống mè trong lòng máng (khối cầu dẹt, phình to theo lượng mè).
            var fill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fill.name = "Fill";
            Object.DestroyImmediate(fill.GetComponent<Collider>());
            fill.transform.SetParent(tr, false);
            fill.transform.localPosition = new Vector3(0f, wall, -0.01f);
            fill.transform.localScale = new Vector3(0.084f, 0.05f, 0.14f);
            fill.GetComponent<MeshRenderer>().sharedMaterial = sesame;

            if (GeneratedArt.Place("Scoop", tr, Vector3.zero, yaw: -90f, spinners: false) != null)
                foreach (var p in parts) GeneratedArt.HideRenderers(p);

            var c = scoop.AddComponent<SeedContainer>();
            c.mouthKind = SeedContainer.MouthKind.Front;
            c.capacity = 60f;
            c.innerBottom = wall;
            c.rimHeight = R * 0.7f;
            c.mouthHalfSize = new Vector2(0.045f, 0.02f);
            c.spoutLocal = new Vector3(0f, 0.014f, L / 2f + 0.004f);
            c.scoopProbeLocal = new Vector3(0f, 0.016f, L / 2f - 0.035f);
            c.canScoop = true;
            c.scoopRate = 160f;
            c.fillVisual = fill.transform;
            c.pileVisual = true;
            var pourer = scoop.AddComponent<Pourer>();
            // Mũi chúc xuống bao nhiêu độ thì bắt đầu chảy: đầy chỉ cần 8°, gần hết phải 35°.
            SetFloat(pourer, "fullThreshold", 8f);
            SetFloat(pourer, "emptyThreshold", 35f);
            SetFloat(pourer, "rampDegrees", 30f);
            var catcher = Trigger("Catcher", tr, new Vector3(0f, 0.03f, -0.005f), new Vector3(0.08f, 0.05f, 0.14f));
            catcher.gameObject.AddComponent<SeedCatcher>().SetReceiver(c);
            MakeDynamic(scoop, 0.2f);
            var g = scoop.AddComponent<Grabbable>();
            g.promptKey = "prompt_grab_scoop";
            g.alignToView = true;
            g.maxTilt = 45f; // giữ chuột phải thì mũi chúc xuống tối đa 45°, không lật ngược để mè đổ hết ra ngoài
            return scoop;
        }

        public static GameObject BuildBagPrefab(Material bagMat, Material sesame, Material crimpMat)
        {
            var bag = new GameObject("Bag");
            var size = new Vector3(0.16f, 0.22f, 0.08f);
            const float wall = 0.008f;
            var body = Empty("Body", bag.transform, Vector3.zero).transform;
            AddWalls(body, size, wall, bagMat);
            var fill = Box("Fill", body, new Vector3(0f, 0.05f, 0f), new Vector3(size.x - wall * 2f, 0.01f, size.z - wall * 2f), sesame, false);
            var sealedTop = Empty("SealedTop", body, Vector3.zero);
            Box("Lid", sealedTop.transform, new Vector3(0f, size.y - 0.006f, 0f), new Vector3(size.x, 0.012f, size.z), bagMat, false);
            Box("Crimp", sealedTop.transform, new Vector3(0f, size.y + 0.008f, 0f), new Vector3(size.x + 0.01f, 0.022f, 0.025f), crimpMat, false);
            // Model túi + miệng ép (SesameBag, SesameBagSeal): thay hình khối, giữ collider của các thành túi.
            if (GeneratedArt.Place("SesameBag", body, Vector3.zero, spinners: false) != null)
            {
                foreach (Transform w in body)
                    if (w.name.StartsWith("Side_") || w.name == "Bottom") GeneratedArt.HideRenderers(w.gameObject);
                fill.transform.localScale = Vector3.Scale(fill.transform.localScale, new Vector3(0.92f, 1f, 0.92f));
            }
            if (GeneratedArt.Place("SesameBagSeal", sealedTop.transform, Vector3.zero, spinners: false) != null)
                foreach (Transform w in sealedTop.transform)
                    if (w.name == "Lid" || w.name == "Crimp") GeneratedArt.HideRenderers(w.gameObject);

            var c = bag.AddComponent<SeedContainer>();
            c.capacity = 140f;
            c.innerBottom = wall;
            c.rimHeight = size.y;
            c.mouthHalfSize = new Vector2(size.x / 2f - wall, size.z / 2f - wall);
            c.fillVisual = fill.transform;
            bag.AddComponent<Pourer>();
            var catcher = Trigger("Catcher", bag.transform, new Vector3(0f, size.y / 2f + 0.01f, 0f), new Vector3(size.x - wall * 2.5f, size.y - wall, size.z - wall * 2.5f));
            catcher.gameObject.AddComponent<SeedCatcher>().SetReceiver(c);
            MakeDynamic(bag, 0.08f);
            var g = bag.AddComponent<Grabbable>();
            g.promptKey = "prompt_grab_bag";
            var pb = bag.AddComponent<PackBag>();
            SetField(pb, "sealedTop", sealedTop);
            SetField(pb, "squashRoot", body);
            return SavePrefab(bag, "Bag");
        }

        static GameObject BuildLabelPrefab(Material labelMat, Material stripeMat)
        {
            var label = GameObject.CreatePrimitive(PrimitiveType.Cube);
            label.name = "Label";
            label.transform.localScale = Vector3.one;
            Object.DestroyImmediate(label.GetComponent<MeshFilter>());
            Object.DestroyImmediate(label.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(label.GetComponent<BoxCollider>());
            var face = Box("Face", label.transform, Vector3.zero, new Vector3(0.1f, 0.07f, 0.004f), labelMat);
            Box("Stripe", label.transform, new Vector3(0f, 0.012f, -0.0025f), new Vector3(0.1f, 0.02f, 0.001f), stripeMat, false);
            Box("Dot", label.transform, new Vector3(0f, -0.015f, -0.0025f), new Vector3(0.03f, 0.03f, 0.001f), stripeMat, false);
            MakeDynamic(label, 0.01f);
            var g = label.AddComponent<Grabbable>();
            g.promptKey = "prompt_grab_label";
            label.AddComponent<PackLabel>();
            return SavePrefab(label, "Label");
        }

        static void BuildSealer(Transform parent, Vector3 localPos, Material metal, Material red, Material dark)
        {
            var root = Empty("HeatSealer", parent, localPos);
            var r = root.transform;
            Box("Base", r, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.04f, 0.26f), dark);
            Box("Post_L", r, new Vector3(-0.17f, 0.18f, 0.08f), new Vector3(0.03f, 0.32f, 0.03f), metal);
            Box("Post_R", r, new Vector3(0.17f, 0.18f, 0.08f), new Vector3(0.03f, 0.32f, 0.03f), metal);
            Box("Beam", r, new Vector3(0f, 0.35f, 0.08f), new Vector3(0.37f, 0.03f, 0.03f), metal);
            var jaw = Box("Jaw", r, new Vector3(0f, 0.31f, 0f), new Vector3(0.32f, 0.025f, 0.06f), red, false);
            Box("Heater", jaw.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.95f, 0.3f, 0.5f), Mat("Hot", new Color(1f, 0.55f, 0.2f)), false);
            Box("Lever", r, new Vector3(0.21f, 0.28f, 0f), new Vector3(0.03f, 0.03f, 0.18f), red);
            Box("Knob", r, new Vector3(0.21f, 0.28f, -0.1f), new Vector3(0.05f, 0.05f, 0.05f), red);

            var sealer = root.AddComponent<HeatSealer>();
            SetField(sealer, "jaw", jaw.transform);
            SetVector3(sealer, "zoneCenter", new Vector3(0f, 0.15f, 0f));
            SetVector3(sealer, "zoneSize", new Vector3(0.3f, 0.26f, 0.22f));
            SetFloat(sealer, "jawTravel", 0.05f);

            // Hơi nước khi ép
            var steamGo = Empty("Steam", r, new Vector3(0f, 0.27f, 0f));
            var ps = steamGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.3f;
            main.startLifetime = 0.8f;
            main.startSpeed = 0.4f;
            main.startSize = 0.06f;
            main.startColor = new Color(1f, 1f, 1f, 0.6f);
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.28f, 0.01f, 0.04f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0.7f, 0), new GradientAlphaKey(0f, 1) });
            col.color = grad;
            steamGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat("Steam", Color.white);
            SetField(sealer, "steam", ps);
        }
    }
}
