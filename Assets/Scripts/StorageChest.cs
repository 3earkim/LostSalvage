using System.Collections.Generic;
using UnityEngine;

namespace LostSalvage
{
    // 목표 수량을 초과해도 버리지 않고 모두 보관한다.
    public sealed class StorageChest : MonoBehaviour
    {
        private readonly List<int> itemIds = new List<int>();
        public int Count => itemIds.Count;

        public void DepositAll(PlayerInventory inventory)
        {
            foreach (int id in inventory.ItemIds)
            {
                if (itemIds.Contains(id)) continue;
                itemIds.Add(id);
            }
            inventory.Clear();
        }
    }
}
