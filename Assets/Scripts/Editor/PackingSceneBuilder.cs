using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Seedlionaire.EditorTools.BuildKit;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Dựng scene bản thử đóng gói bằng khối xám (graybox).
    /// Menu: Seedlionaire > Build Packing Prototype Scene. Chạy lại sẽ ghi đè scene cũ.
    /// </summary>
    public static class PackingSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/PackingPrototype.unity";

        [MenuItem("Seedlionaire/Build Packing Prototype Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floorMat = Mat("Floor", new Color(0.55f, 0.55f, 0.55f));
            CommonBuilder.BuildLight();

            var room = new GameObject("Room").transform;
            Box("Floor", room, new Vector3(0f, -0.05f, 0f), new Vector3(8f, 0.1f, 8f), floorMat);
            Box("Wall_N", room, new Vector3(0f, 1.5f, 4f), new Vector3(8f, 3f, 0.2f), floorMat);
            Box("Wall_S", room, new Vector3(0f, 1.5f, -4f), new Vector3(8f, 3f, 0.2f), floorMat);
            Box("Wall_E", room, new Vector3(4f, 1.5f, 0f), new Vector3(0.2f, 3f, 8f), floorMat);
            Box("Wall_W", room, new Vector3(-4f, 1.5f, 0f), new Vector3(0.2f, 3f, 8f), floorMat);

            PackingStationBuilder.Build(null, new Vector3(0f, 0f, 0.6f), Quaternion.identity, infiniteSeeds: true);

            CommonBuilder.BuildPlayer(new Vector3(0f, 0f, 0f), 0f);
            CommonBuilder.BuildSystems();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath, false);
            Debug.Log("[Seedlionaire] Đã dựng scene " + ScenePath);
        }
    }
}
