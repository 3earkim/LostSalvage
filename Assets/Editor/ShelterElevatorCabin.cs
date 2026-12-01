using UnityEditor;
using UnityEngine;

namespace LostSalvage
{
    // 기존 닫힌 문 뒤에 실제로 들어갈 수 있는 공간을 저장한다.
    public static class ShelterElevatorCabin
    {
        public static void Build(LevelZeroArea area, Transform elevator)
        {
            if (elevator.Find("Cabin")) return;
            const string folder = "Assets/Art/ShelterFacilities/";
            Material steel = AssetDatabase.LoadAssetAtPath<Material>(folder + "Brushed_elevator_steel.mat");
            Material dark = AssetDatabase.LoadAssetAtPath<Material>(folder + "Elevator_recess.mat");
            Material frame = AssetDatabase.LoadAssetAtPath<Material>(folder + "Elevator_frame.mat");
            Transform cabin = new GameObject("Cabin").transform;
            cabin.SetParent(elevator, false);

            GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true)
                => EditorModeling.Box(parent, name, position, size, material, solid);

            Transform backing = elevator.Find("Recess backing");
            if (backing) Object.DestroyImmediate(backing.gameObject);
            Transform rearWall = null;
            foreach (Transform part in area.GetComponentsInChildren<Transform>())
                if (part.name == "Shelter rear wall") rearWall = part;
            if (!rearWall) throw new System.InvalidOperationException("Shelter rear wall missing");
            Vector3 wallSize = rearWall.localScale;
            Vector3 wallPosition = area.Root.InverseTransformPoint(rearWall.position);
            Material wallMaterial = rearWall.GetComponent<Renderer>().sharedMaterial;
            float sideWidth = (wallSize.x - 2.2f) / 2f;
            foreach (float side in new[] { -1f, 1f })
                Box(area.Root, "Shelter elevator wall side", new Vector3(side * (1.1f + sideWidth / 2f), wallPosition.y, wallPosition.z),
                    new Vector3(sideWidth, wallSize.y, wallSize.z), wallMaterial);
            Box(area.Root, "Shelter elevator wall lintel", new Vector3(0f, 2.72f, wallPosition.z), new Vector3(2.2f, .56f, wallSize.z), wallMaterial);
            Object.DestroyImmediate(rearWall.gameObject);
            foreach (Transform part in area.GetComponentsInChildren<Transform>())
            {
                if (part.name != "Shelter wall base") continue;
                Vector3 position = area.Root.InverseTransformPoint(part.position);
                if (Mathf.Abs(position.x) < .1f && position.z < -3f) Object.DestroyImmediate(part.gameObject);
            }

            Box(cabin, "Cabin floor", new Vector3(0f, -.06f, -1.15f), new Vector3(2.16f, .12f, 2.5f), frame);
            Box(cabin, "Cabin rear wall", new Vector3(0f, 1.22f, -2.4f), new Vector3(2.3f, 2.44f, .12f), steel);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(cabin, "Cabin side wall", new Vector3(side * 1.12f, 1.22f, -1.15f), new Vector3(.12f, 2.44f, 2.5f), steel);
                Box(cabin, "Cabin handrail", new Vector3(side * 1.02f, .95f, -1.2f), new Vector3(.06f, .055f, 1.8f), frame, false);
            }
            Box(cabin, "Cabin rear handrail", new Vector3(0f, .95f, -2.29f), new Vector3(1.95f, .055f, .06f), frame, false);
            Box(cabin, "Cabin ceiling", new Vector3(0f, 2.48f, -1.15f), new Vector3(2.3f, .1f, 2.5f), dark);
            Box(cabin, "Cabin ceiling diffuser", new Vector3(0f, 2.42f, -1.2f), new Vector3(1.35f, .025f, .65f), steel, false);
            Light light = new GameObject("Repaired cabin light").AddComponent<Light>();
            light.transform.SetParent(cabin, false);
            light.transform.localPosition = new Vector3(0f, 2.2f, -1.2f);
            light.type = LightType.Point;
            light.color = new Color(.83f, .95f, .87f);
            light.intensity = 2f;
            light.range = 3f;
            light.shadows = LightShadows.Soft;
            light.enabled = false;

            Transform left = new GameObject("Left sliding door").transform;
            Transform right = new GameObject("Right sliding door").transform;
            left.SetParent(elevator, false);
            right.SetParent(elevator, false);
            foreach (Transform part in elevator.GetComponentsInChildren<Transform>())
            {
                if (part.parent != elevator) continue;
                if (part.name == "Closed sliding leaf" || part.name == "Door bottom inset" || part.name == "Sliding leaf edge")
                    part.SetParent(part.localPosition.x < 0f ? left : right, true);
            }
            elevator.GetComponent<BrokenElevator>().Configure(left, right, light);
            EditorUtility.SetDirty(elevator.GetComponent<BrokenElevator>());
        }
    }
}
