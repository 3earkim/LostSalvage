using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LostSalvage
{
    // 씬에 저장한 구역 정보다. 실제 벽과 바닥은 Play 중 다시 만들지 않는다.
    public sealed class LevelZeroArea : MonoBehaviour
    {
        [Tooltip("안전실이면 체크, 탐험 구역이면 해제")]
        public bool isShelter;
        [HideInInspector]
        public bool organizedForEditing;
        [Tooltip("처음 게임을 시작할 때 플레이어 위치")]
        public Transform initialSpawn;
        [Tooltip("문으로 이동한 뒤 도착할 위치와 방향")]
        public Transform arrival;
        public List<Light> fixtures = new List<Light>();
        public Transform Root => transform;

        private float[] baseIntensities;
        public float GetBaseIntensity(int index)
        {
            if (baseIntensities == null || baseIntensities.Length != fixtures.Count)
            {
                baseIntensities = new float[fixtures.Count];
                for (int i = 0; i < fixtures.Count; i++)
                {
                    baseIntensities[i] = fixtures[i] ? fixtures[i].intensity : 0;
                }
            }

            return baseIntensities[index];
        }

        public static LevelZeroArea Find(Scene scene, bool safe)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var area in root.GetComponentsInChildren<LevelZeroArea>(true))
                {
                    if (area.isShelter == safe) return area;
                }
            }

            throw new System.InvalidOperationException("Saved LevelZeroArea missing in scene " + scene.name);
        }
    }
}
