using System.Collections.Generic;

namespace LostSalvage
{
    // 아이템의 고유 번호로 소지 한도와 이동 속도 배율을 관리한다.
    public sealed class PlayerInventory
    {
        public const int Capacity = 15;
        public const float LightSprintMultiplier = 1.25f;
        private readonly List<int> itemIds = new List<int>();
        public IReadOnlyList<int> ItemIds => itemIds.AsReadOnly();
        public int Count => itemIds.Count;
        public bool IsFull => Count >= Capacity;
        public float SprintMultiplier => Count >= 10 ? 0.9f : LightSprintMultiplier;

        public bool Add(int id)
        {
            if (IsFull || itemIds.Contains(id)) return false;
            itemIds.Add(id);
            return true;
        }

        public void Clear() => itemIds.Clear();
    }
}
