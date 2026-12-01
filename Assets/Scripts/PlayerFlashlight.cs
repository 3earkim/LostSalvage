using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LostSalvage
{
    // 손전등의 모델, 빛, 배터리와 걷기 흔들림을 관리한다.
    public sealed class PlayerFlashlight : MonoBehaviour
    {
        private const float BatteryDuration = 60f;
        private float batterySeconds = BatteryDuration;
        public float BatteryRatio => batterySeconds / BatteryDuration;
        private readonly List<Material> materials = new List<Material>();
        private Transform hand;
        private Light beam;
        public bool IsOn => beam && beam.enabled;

        public void Initialize(Transform camera)
        {
            hand = new GameObject("Handheld torch").transform;
            hand.SetParent(camera);
            hand.localPosition = new Vector3(0.27f, -0.27f, 0.37f);
            hand.localRotation = Quaternion.Euler(-6f, -6f, 0f);
            CreateModel();
            beam = new GameObject("Flashlight beam").AddComponent<Light>();
            beam.transform.SetParent(camera);
            beam.transform.localPosition = new Vector3(0.12f, -0.08f, 0.25f);
            beam.transform.localRotation = Quaternion.identity;
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.96f, 0.86f);
            beam.intensity = 42f;
            beam.range = 17f;
            beam.spotAngle = 74f;
            beam.innerSpotAngle = 42f;
            beam.shadows = LightShadows.Soft;
            beam.enabled = false;
        }

        private void CreateModel()
        {
            Material rubber = CreateMaterial("Torch rubber", new Color(0.065f, 0.07f, 0.065f));
            Material sleeve = CreateMaterial("Jacket sleeve", new Color(0.22f, 0.24f, 0.19f));
            Material metal = CreateMaterial("Torch metal ring", new Color(0.3f, 0.31f, 0.28f));
            Material lens = CreateMaterial("Torch lens glass", new Color(0.78f, 0.79f, 0.58f));
            CreatePart("Torch barrel", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.075f, 0.125f, 0.075f), rubber);
            CreatePart("Torch bezel", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.14f), new Vector3(0.105f, 0.026f, 0.105f), metal);
            CreatePart("Torch lens", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.168f), new Vector3(0.085f, 0.004f, 0.085f), lens);
            CreatePart("Sleeve", PrimitiveType.Capsule, new Vector3(0.015f, -0.04f, -0.23f), new Vector3(0.105f, 0.2f, 0.105f), sleeve);
            for (int i = 0; i < 4; i++)
            {
                Vector3 position = new Vector3(0f, 0f, -0.09f + i * 0.04f);
                CreatePart("Rubber grip ring", PrimitiveType.Cylinder, position, new Vector3(0.082f, 0.006f, 0.082f), rubber);
            }
        }

        private Material CreateMaterial(string name, Color color)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.color = color;
            material.SetFloat("_Smoothness", 0.12f);
            materials.Add(material);
            return material;
        }

        private void CreatePart(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(hand);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            part.transform.localScale = scale;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Toggle()
        {
            beam.enabled = !beam.enabled && batterySeconds > 0f;
        }

        public void TickBattery(float deltaTime)
        {
            if (!IsOn) return;

            // 남은 시간을 줄이는 방식으로 켜진 시간만 계산한다.
            batterySeconds = Mathf.Max(0f, batterySeconds - deltaTime);
            if (batterySeconds <= 0f) beam.enabled = false;
        }

        public void Recharge()
        {
            // 충전은 잔량만 채우고 손전등의 켜짐·꺼짐 상태는 유지한다.
            batterySeconds = BatteryDuration;
        }

        public bool IsIlluminating(Collider target)
        {
            if (!IsOn || !target) return false;
            Vector3 point = target.bounds.center + Vector3.up * target.bounds.extents.y * .3f;
            Vector3 direction = point - beam.transform.position;
            if (direction.magnitude > beam.range || Vector3.Angle(beam.transform.forward, direction) > beam.spotAngle * .5f) return false;
            return SightLine.Clear(beam.transform.position, point, transform.parent, target.transform);
        }

        public void SetModelVisible(bool visible)
        {
            hand.gameObject.SetActive(visible);
        }

        public void UpdateSway(float walkCycle)
        {
            hand.localPosition = new Vector3(0.27f + Mathf.Sin(walkCycle * 0.5f) * 0.005f, -0.27f + Mathf.Cos(walkCycle) * 0.006f, 0.37f);
        }

        private void OnDestroy()
        {
            foreach (Material material in materials)
            {
                if (material) Destroy(material);
            }
        }
    }
}
