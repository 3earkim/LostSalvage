using System.Collections.Generic;
using UnityEngine;

namespace LostSalvage
{
    // 저장된 모델을 유지하면서 조명 배치만 정리하는 편집 도구다.
    public static class LevelZeroLighting
    {
        private static bool IsLampPart(string name)
        {
            return name == "Fluorescent housing" || name == "Fluorescent tube" ||
                   name == "Fluorescent warm pool" || name == "Shelter lamp housing" ||
                   name == "Shelter lamp diffuser" || name == "Shelter ceiling illumination";
        }

        private static bool IsObstacle(string name)
        {
            return name == "Wallpaper partition" || name == "Wallpaper wrapped column" ||
                   name == "Column ceiling collar" || name.StartsWith("Shelter ") && name.Contains("wall");
        }

        public static int RemoveOverlappingFixtures(Transform root)
        {
            var obstacles = new List<Bounds>();
            var parts = new List<Renderer>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (IsObstacle(renderer.name)) obstacles.Add(renderer.bounds);
                if (IsLampPart(renderer.name)) parts.Add(renderer);
            }

            var blockedPositions = new List<Vector3>();
            foreach (Renderer part in parts)
            {
                // 면이 닿기만 하는 경우를 제외하고 실제로 파고든 모델만 제거한다.
                Bounds bounds = part.bounds;
                bounds.Expand(-0.002f);
                foreach (Bounds obstacle in obstacles)
                {
                    if (!bounds.Intersects(obstacle)) continue;
                    blockedPositions.Add(part.transform.position);
                    break;
                }
            }

            int removed = 0;
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
            {
                if (!IsLampPart(part.name)) continue;
                foreach (Vector3 position in blockedPositions)
                {
                    Vector3 delta = part.position - position;
                    // 형광등 두 관과 하우징, 그 아래의 광원을 함께 제거한다.
                    if (Mathf.Abs(delta.x) > 0.3f || Mathf.Abs(delta.z) > 0.1f || Mathf.Abs(delta.y) > 0.6f) continue;
                    Object.DestroyImmediate(part.gameObject);
                    removed++;
                    break;
                }
            }
            return removed;
        }

    }
}
