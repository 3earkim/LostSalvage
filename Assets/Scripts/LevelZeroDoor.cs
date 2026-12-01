using UnityEngine;

namespace LostSalvage
{
    // 문 콜라이더의 부모에 붙여 이동 목적지를 구분한다.
    public sealed class LevelZeroDoor : MonoBehaviour
    {
        [Tooltip("탐험 구역으로 나가는 문이면 체크, 안전실로 돌아오는 문이면 해제")]
        public bool leadsToExploration;
    }
}
