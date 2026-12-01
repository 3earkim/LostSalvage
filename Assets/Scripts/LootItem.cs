using UnityEngine;

namespace LostSalvage
{
    public sealed class LootItem : MonoBehaviour
    {
        public int Id { get; private set; }
        public void Initialize(int id)
        {
            Id = id;
            // 고리나 표시 없이 아이템 바로 주변에만 아주 약한 빛을 비춘다.
            var light = new GameObject("Faint salvage light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = GetComponent<BoxCollider>().center + Vector3.up * .12f;
            light.type = LightType.Point;
            light.color = new Color(.9f, .84f, .64f);
            light.intensity = .025f;
            light.range = .9f;
            light.shadows = LightShadows.None;
        }
    }
}
