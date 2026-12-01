using System.Collections.Generic;
using UnityEngine;

namespace LostSalvage
{
    // 저장된 맵의 실제 바닥과 충돌체를 기준으로 아이템을 배치한다.
    public sealed class LootManager : MonoBehaviour
    {
        public const int ItemCount = 50;
        public const float MinimumSpacing = 12f;
        private const float PickupReach = 1.8f;
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<LootItem> activeItems = new List<LootItem>();
        // 보관한 아이템은 유지하고, 사망 시 들고 있던 아이템의 수집 기록만 취소한다.
        private readonly HashSet<int> collectedIds = new HashSet<int>();
        private PlayerInventory inventory;
        private GameObject itemPrefab;
        private Vector3 spawnCenter;
        private Vector3 spawnHalfExtents;
        private Transform itemRoot;

        public void Initialize(PlayerInventory playerInventory)
        {
            inventory = playerInventory;
            itemPrefab = Resources.Load<GameObject>("LootItem");
            if (!itemPrefab)
            {
                Debug.LogError("LootItem 프리팹이 없습니다. 편집 메뉴에서 Build Loot Item Prefab을 실행하세요.");
                return;
            }
            BoxCollider collider = itemPrefab.GetComponent<BoxCollider>();
            spawnCenter = collider.center;
            spawnHalfExtents = collider.size * .5f + new Vector3(.15f, .015f, .15f);
        }

        public void Populate(LevelZeroArea area)
        {
            if (!itemPrefab) return;
            if (itemRoot && itemRoot.IsChildOf(area.Root)) return;
            activeItems.Clear();
            if (positions.Count == 0) ChoosePositions(area);
            itemRoot = new GameObject("Loot / Salvage Items").transform;
            itemRoot.SetParent(area.Root, false);
            for (int i = 0; i < positions.Count; i++)
            {
                if (collectedIds.Contains(i)) continue;
                GameObject instance = Instantiate(itemPrefab, itemRoot, false);
                instance.name = "Salvage Item " + (i + 1).ToString("00");
                instance.transform.localPosition = positions[i];
                LootItem item = instance.GetComponent<LootItem>();
                item.Initialize(i);
                activeItems.Add(item);
            }
            Physics.SyncTransforms();
        }

        private void ChoosePositions(LevelZeroArea area)
        {
            var floors = new List<Collider>();
            Bounds bounds = new Bounds();
            foreach (Collider collider in area.GetComponentsInChildren<Collider>())
            {
                if (collider.name != "Carpet") continue;
                if (floors.Count == 0) bounds = collider.bounds;
                else bounds.Encapsulate(collider.bounds);
                floors.Add(collider);
            }
            // 9구역을 번갈아 선택해 무작위 배치가 한쪽에 몰리지 않게 한다.
            var sections = new List<Collider>[9];
            for (int i = 0; i < sections.Length; i++) sections[i] = new List<Collider>();
            foreach (Collider floor in floors)
            {
                Vector3 point = floor.bounds.center;
                int x = Mathf.Clamp((int)((point.x - bounds.min.x) / bounds.size.x * 3), 0, 2);
                int z = Mathf.Clamp((int)((point.z - bounds.min.z) / bounds.size.z * 3), 0, 2);
                sections[z * 3 + x].Add(floor);
            }
            var random = new System.Random();
            for (int i = 0; i < ItemCount; i++)
            {
                bool placed = false;
                for (int offset = 0; offset < 9 && !placed; offset++)
                {
                    List<Collider> candidates = sections[(i + offset) % 9];
                    while (candidates.Count > 0)
                    {
                        int index = random.Next(candidates.Count);
                        Collider floor = candidates[index];
                        candidates.RemoveAt(index);
                        Vector3 point = floor.bounds.center;
                        point.x += (float)(random.NextDouble() - .5) * 1.2f;
                        point.z += (float)(random.NextDouble() - .5) * 1.2f;
                        point.y = floor.bounds.max.y + .01f;
                        if (Vector3.Distance(point, area.arrival.position) < 3f) continue;
                        bool clear = true;
                        foreach (Vector3 existing in positions)
                        {
                            if (Vector3.Distance(area.Root.TransformPoint(existing), point) < MinimumSpacing)
                            {
                                clear = false;
                                break;
                            }
                        }
                        if (!clear) continue;
                        // 아이템보다 넓은 여유 공간을 검사해 벽·기둥에 파묻히지 않게 한다.
                        foreach (Collider obstacle in Physics.OverlapBox(point + spawnCenter, spawnHalfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (obstacle != floor) { clear = false; break; }
                        }
                        if (!clear) continue;
                        positions.Add(area.Root.InverseTransformPoint(point));
                        placed = true;
                        break;
                    }
                }
                if (!placed) break;
            }
            if (positions.Count != ItemCount) Debug.LogWarning("배치 가능한 파밍 아이템: " + positions.Count + "/" + ItemCount);
        }

        public LootItem FindNearest(Transform player, Camera camera)
        {
            LootItem nearest = null;
            float nearestDistance = PickupReach;
            foreach (LootItem item in activeItems)
            {
                if (!item || !item.gameObject.activeSelf) continue;
                Vector3 point = item.GetComponent<Collider>().bounds.center;
                float distance = Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(point.x, point.z));
                if (distance > nearestDistance) continue;
                if (!SightLine.Clear(camera.transform.position, point, player, item.transform)) continue;
                nearest = item;
                nearestDistance = distance;
            }
            return nearest;
        }

        public void ReturnCarriedItems()
        {
            collectedIds.ExceptWith(inventory.ItemIds);
            inventory.Clear();
            // 탐험 씬을 다시 불러올 때 저장된 원래 위치에 생성된다.
        }

        public bool Collect(LootItem item)
        {
            if (!item || !activeItems.Contains(item) || !inventory.Add(item.Id)) return false;
            collectedIds.Add(item.Id);
            activeItems.Remove(item);
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
            return true;
        }
    }
}
