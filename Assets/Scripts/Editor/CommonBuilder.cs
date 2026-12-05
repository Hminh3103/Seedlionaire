using Seedlionaire.Core;
using Seedlionaire.Economy;
using Seedlionaire.Input;
using Seedlionaire.Packing;
using Seedlionaire.UI;
using UnityEditor;
using UnityEngine;
using static Seedlionaire.EditorTools.BuildKit;

namespace Seedlionaire.EditorTools
{
    /// <summary>Dựng người chơi, ánh sáng và các hệ thống chung (ví tiền, hạt mè, âm thanh, HUD).</summary>
    public static class CommonBuilder
    {
        public const string EconomyConfigPath = "Assets/ScriptableObjects/EconomyConfig.asset";
        public const string SfxLibraryPath = "Assets/ScriptableObjects/SfxLibrary.asset";

        public static GameObject BuildPlayer(Vector3 position, float yaw)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.3f;
            player.AddComponent<DesktopPlayerInput>();
            player.AddComponent<FirstPersonController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<Interactor>();
            camGo.AddComponent<HandGrabber>();
            camGo.AddComponent<CameraShake>();
            var urp = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            return player;
        }

        public static GameObject BuildLight()
        {
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.8f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.68f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.4f, 0.32f);
            LookAndSoundBuilder.ApplyLook();
            return lightGo;
        }

        public static GameObject BuildSystems()
        {
            int seeds = EnsureLayer("Seeds");
            var sys = new GameObject("Systems");

            var wallet = sys.AddComponent<Wallet>();
            SetField(wallet, "config", LoadOrCreateAsset<EconomyConfig>(EconomyConfigPath));

            var pool = sys.AddComponent<SeedPelletPool>();
            SetField(pool, "pelletMaterial", Mat("Sesame", PackingStationBuilder.SesameColor, 0.35f));
            SetField(pool, "pelletPhysics", SeedPhysics());

            var sfx = sys.AddComponent<Sfx>();
            LookAndSoundBuilder.BuildSfxLibrary();
            SetField(sfx, "library", AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath));

            sys.AddComponent<HUD>();
            sys.AddComponent<Crosshair>();
            Physics.IgnoreLayerCollision(seeds, seeds, true);
            return sys;
        }

        static PhysicsMaterial SeedPhysics()
        {
            const string path = "Assets/Materials/Graybox/SeedPhysics.asset";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm != null) return pm;
            EnsureFolder("Assets/Materials/Graybox");
            pm = new PhysicsMaterial("SeedPhysics") { bounciness = 0.15f, dynamicFriction = 0.6f, staticFriction = 0.7f };
            AssetDatabase.CreateAsset(pm, path);
            return pm;
        }
    }
}
