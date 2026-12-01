using System.Collections;
using UnityEngine;

namespace LostSalvage
{
    // 문 두 장의 이동과 엘리베이터 내부 진입 범위를 관리한다.
    public sealed class BrokenElevator : MonoBehaviour
    {
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private Light cabinLight;
        public bool IsRepairing { get; private set; }
        public bool IsOpen { get; private set; }

        public void Configure(Transform left, Transform right, Light light)
        {
            leftDoor = left;
            rightDoor = right;
            cabinLight = light;
        }

        public bool BeginRepair()
        {
            if (IsRepairing || IsOpen || !leftDoor || !rightDoor) return false;
            IsRepairing = true;
            return true;
        }

        public IEnumerator OpenDoors(BackroomsLevelZero game)
        {
            Vector3 leftStart = leftDoor.localPosition, rightStart = rightDoor.localPosition;
            if (cabinLight) cabinLight.enabled = true;
            float elapsed = 0f;
            while (elapsed < .65f)
            {
                if (game.IsPlaying)
                {
                    elapsed += Time.deltaTime;
                    float amount = Mathf.SmoothStep(0f, 1f, elapsed / .65f);
                    // 열린 문은 벽 뒤쪽으로 들어가 호출 버튼과 점검함을 가리지 않는다.
                    leftDoor.localPosition = leftStart + (Vector3.left * 1.12f + Vector3.back * .25f) * amount;
                    rightDoor.localPosition = rightStart + (Vector3.right * 1.12f + Vector3.back * .25f) * amount;
                }
                yield return null;
            }
            IsOpen = true;
            IsRepairing = false;
            Physics.SyncTransforms();
        }

        public bool ContainsPlayer(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return IsOpen && Mathf.Abs(local.x) < .8f && local.z < -.65f &&
                   local.z > -2.25f && local.y > -.1f && local.y < 2.3f;
        }

        public IEnumerator CloseDoors()
        {
            IsOpen = false;
            Vector3 leftStart = leftDoor.localPosition, rightStart = rightDoor.localPosition;
            float elapsed = 0f;
            while (elapsed < .75f)
            {
                elapsed += Time.unscaledDeltaTime;
                float amount = Mathf.SmoothStep(0f, 1f, elapsed / .75f);
                leftDoor.localPosition = Vector3.Lerp(leftStart, Vector3.zero, amount);
                rightDoor.localPosition = Vector3.Lerp(rightStart, Vector3.zero, amount);
                yield return null;
            }
            Physics.SyncTransforms();
        }

        public void UpdateRideLighting(float time)
        {
            if (!cabinLight) return;
            cabinLight.color = Color.Lerp(new Color(.83f, .95f, .87f), new Color(1f, .86f, .63f), Mathf.Clamp01(time / .7f));
            cabinLight.intensity = 2f * (.94f + .06f * Mathf.Sin(time * 6f));
        }
    }
}
