using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostSalvage
{
    // 안전실에 저장할 고장 난 엘리베이터 외형과 문·객실 연결을 만든다.
    public static class ShelterElevatorAuthoring
    {
        private const string AssetFolder = "Assets/Art/ShelterFacilities";

        [MenuItem("Lost Salvage/Add Broken Shelter Elevator")]
        public static void AddToShelter()
        {
            if (EditorApplication.isPlaying) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel0.unity");
            LevelZeroArea area = LevelZeroArea.Find(scene, true);
            // 다시 실행해도 기존에 배치한 시설과 수작업 수정을 덮어쓰지 않는다.
            Transform facilities = area.Root.Find("Facilities");
            if (!facilities)
            {
                facilities = new GameObject("Facilities").transform;
                facilities.SetParent(area.Root, false);
            }
            if (facilities.Find("Broken Elevator")) return;
            if (!AssetDatabase.IsValidFolder(AssetFolder)) AssetDatabase.CreateFolder("Assets/Art", "ShelterFacilities");

            Material steel = CreateMaterial("Brushed elevator steel", new Color(0.35f, 0.39f, 0.39f), 0.75f, 0.34f);
            Material frame = CreateMaterial("Elevator frame", new Color(0.19f, 0.22f, 0.22f), 0.7f, 0.27f);
            Material dark = CreateMaterial("Elevator recess", new Color(0.025f, 0.032f, 0.031f), 0.2f, 0.2f);
            Material red = CreateMaterial("Elevator fault indicator", new Color(0.55f, 0.045f, 0.025f), 0.1f, 0.2f);
            AddBrushedTexture(steel);

            Transform elevator = new GameObject("Broken Elevator").transform;
            elevator.SetParent(facilities, false);
            // 탐험 문은 +Z 벽에 있으므로 반대쪽 -Z 벽에서 방 안쪽을 바라보게 한다.
            elevator.localPosition = new Vector3(0f, 0f, -LevelZeroEnvironment.ShelterSize / 2f + 0.23f);
            Undo.RegisterCreatedObjectUndo(elevator.gameObject, "Add broken elevator");

            GameObject Part(string name, Vector3 position, Vector3 size, Material material, bool solid = false)
                => EditorModeling.Box(elevator, name, position, size, material, solid);

            void Bolt(float x, float y, float z)
            {
                var bolt = EditorModeling.Part(elevator, "Recessed fixing bolt", new Vector3(x, y, z),
                    new Vector3(.027f, .005f, .027f), steel, PrimitiveType.Cylinder);
                bolt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Part("Bolt slot", new Vector3(x, y, z + .006f), new Vector3(.017f, .003f, .003f), dark);
            }

            Part("Recess backing", new Vector3(0f, 1.22f, -0.04f), new Vector3(2.58f, 2.44f, 0.12f), dark, true);
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Outer jamb", new Vector3(side * 1.19f, 1.22f, 0.045f), new Vector3(0.2f, 2.44f, 0.18f), frame, true);
                Part("Jamb edge trim", new Vector3(side * 1.09f, 1.22f, 0.14f), new Vector3(0.035f, 2.44f, 0.035f), steel);
                Part("Closed sliding leaf", new Vector3(side * 0.535f, 1.13f, 0.035f), new Vector3(1.055f, 2.20f, 0.09f), steel, true);
                Part("Door bottom inset", new Vector3(side * 0.535f, 0.13f, 0.084f), new Vector3(0.95f, 0.07f, 0.006f), frame);
                Part("Sliding leaf edge", new Vector3(side * 0.021f, 1.13f, 0.086f), new Vector3(0.012f, 2.20f, 0.01f), frame);
                foreach (float y in new[] { 0.18f, 1.23f, 2.28f }) Bolt(side * 1.2f, y, 0.14f);
            }
            Part("Top lintel", new Vector3(0f, 2.41f, 0.045f), new Vector3(2.58f, 0.18f, 0.18f), frame, true);
            Part("Door track sill", new Vector3(0f, 0.02f, 0.11f), new Vector3(2.3f, 0.04f, 0.28f), steel);
            foreach (float z in new[] { 0.08f, 0.16f, 0.22f })
                Part("Sill guide groove", new Vector3(0f, 0.042f, z), new Vector3(2.15f, 0.003f, 0.012f), dark);


            // 호출 버튼에는 아직 기능을 붙이지 않고, 고장 상태만 외형으로 표현한다.
            Part("Call panel backing", new Vector3(1.56f, 1.25f, 0f), new Vector3(0.27f, 0.57f, 0.12f), frame, true);
            Part("Call panel face", new Vector3(1.56f, 1.25f, 0.067f), new Vector3(0.23f, 0.51f, 0.02f), steel);
            Part("Unlit call button", new Vector3(1.56f, 1.2f, 0.084f), new Vector3(0.13f, 0.13f, 0.02f), dark);
            Part("Fault indicator lens", new Vector3(1.56f, 1.41f, 0.084f), new Vector3(0.035f, 0.025f, 0.012f), red);
            Bolt(1.56f, 1.48f, 0.084f);
            Bolt(1.56f, 1.02f, 0.084f);

            Part("Service cabinet", new Vector3(-1.7f, 1.15f, -0.02f), new Vector3(0.52f, 0.94f, 0.14f), frame, true);
            Part("Service hatch", new Vector3(-1.7f, 1.15f, 0.057f), new Vector3(0.46f, 0.86f, 0.018f), steel);
            for (int i = 0; i < 5; i++)
                Part("Cabinet ventilation slot", new Vector3(-1.7f, 0.88f + i * 0.045f, 0.071f), new Vector3(0.32f, 0.012f, 0.007f), dark);
            foreach (float x in new[] { -1.89f, -1.51f })
                foreach (float y in new[] { 0.77f, 1.53f }) Bolt(x, y, 0.073f);


            RestoreDisplay(elevator);
            ShelterElevatorCabin.Build(area, elevator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = elevator.gameObject;
        }

        public static void RestoreDisplay(Transform elevator)
        {
            if (!elevator.GetComponent<BrokenElevator>()) elevator.gameObject.AddComponent<BrokenElevator>();
            if (elevator.Find("Floor display surround")) return;

            Material frame = AssetDatabase.LoadAssetAtPath<Material>(AssetFolder + "/Elevator_frame.mat");
            Material dark = AssetDatabase.LoadAssetAtPath<Material>(AssetFolder + "/Elevator_recess.mat");
            void DisplayPart(string name, Vector3 position, Vector3 size, Material material)
                => EditorModeling.Box(elevator, name, position, size, material);

            DisplayPart("Floor display surround", new Vector3(0f, 2.64f, 0.025f), new Vector3(0.95f, 0.25f, 0.12f), frame);
            DisplayPart("Unpowered display glass", new Vector3(0f, 2.64f, 0.09f), new Vector3(0.82f, 0.16f, 0.015f), dark);
            foreach (float x in new[] { -0.11f, 0.11f })
                DisplayPart("Unpowered display segment", new Vector3(x, 2.64f, 0.101f), new Vector3(0.065f, 0.015f, 0.006f), frame);
        }

        private static Material CreateMaterial(string name, Color color, float metallic, float smoothness)
            => EditorModeling.LoadMaterial(AssetFolder, name, color, metallic, smoothness);

        private static void AddBrushedTexture(Material material)
        {
            string path = AssetFolder + "/BrushedSteel.asset";
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                texture = new Texture2D(128, 128, TextureFormat.RGBA32, true);
                texture.name = "Brushed steel grain";
                texture.wrapMode = TextureWrapMode.Repeat;
                for (int y = 0; y < 128; y++)
                {
                    for (int x = 0; x < 128; x++)
                    {
                        float grain = 0.78f + Mathf.PerlinNoise(x * 0.07f, y * 0.9f) * 0.22f;
                        texture.SetPixel(x, y, new Color(grain, grain, grain));
                    }
                }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, path);
            }
            material.mainTexture = texture;
            material.mainTextureScale = new Vector2(1f, 3f);
            EditorUtility.SetDirty(material);
        }
    }
}
