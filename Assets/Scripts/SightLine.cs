using UnityEngine;

namespace LostSalvage
{
    // 검사 대상과 검사자 자신을 제외하고 사이에 장애물이 있는지 확인한다.
    public static class SightLine
    {
        public static bool Clear(Vector3 from, Vector3 to, Transform observer, Transform target,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            Vector3 direction = to - from;
            foreach (RaycastHit hit in Physics.RaycastAll(from, direction.normalized, direction.magnitude, ~0, triggers))
                if (!hit.transform.IsChildOf(observer) && !hit.transform.IsChildOf(target)) return false;
            return true;
        }
    }
}
