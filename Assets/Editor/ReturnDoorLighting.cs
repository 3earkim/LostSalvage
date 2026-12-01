using UnityEditor;
using UnityEngine;

namespace LostSalvage
{
    // 귀환 표지등은 천장 조명 목록에 넣지 않아 항상 일정한 밝기를 유지한다.
    public static class ReturnDoorLighting
    {
        public static void Add(Transform door)
        {
            if (door.Find("Green return beacon")) return;
            Transform oldStrip = door.Find("Door locator strip");
            if (oldStrip) Object.DestroyImmediate(oldStrip.gameObject);
            const string folder = "Assets/Art/LevelZeroGenerated/Exploration/";
            Material housing = AssetDatabase.LoadAssetAtPath<Material>(folder + "07_Bakelite.mat");
            string path = folder + "Return_beacon_green.mat";
            Material green = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!green)
            {
                green = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                green.name = "Return beacon green";
                green.color = new Color(.12f, .8f, .30f);
                green.EnableKeyword("_EMISSION");
                green.SetColor("_EmissionColor", new Color(.10f, 1f, .3f) * 2f);
                AssetDatabase.CreateAsset(green, path);
            }
            Transform root = new GameObject("Green return beacon").transform;
            root.SetParent(door, false);
            void Part(string name, Vector3 position, Vector3 size, Material material)
                => EditorModeling.Box(root, name, position, size, material);
            Part("Beacon housing", new Vector3(0, 2.63f, .12f), new Vector3(1.1f, .18f, .16f), housing);
            Part("Green diffuser", new Vector3(0, 2.63f, .209f), new Vector3(.98f, .105f, .025f), green);
            Light light = new GameObject("Steady green return light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(0, 2.48f, .48f);
            light.type = LightType.Point;
            light.color = new Color(.12f, 1f, .32f);
            light.intensity = 1.8f;
            light.range = 8f;
            light.shadows = LightShadows.Soft;
        }
    }
}
