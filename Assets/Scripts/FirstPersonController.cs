using UnityEngine;
using UnityEngine.InputSystem;

namespace LostSalvage
{
    // 이동과 시점 회전만 담당한다. 일시정지 여부는 게임 흐름 스크립트가 결정한다.
    public sealed class FirstPersonController : MonoBehaviour
    {
        private const float WalkSpeed = 2.625f; // 최초 걷기 속도 2.5의 105%
        public const float BaseRunSpeed = 4.3f;
        private const float SprintDuration = 15f;
        private float stamina = 1f;
        private bool sprintExhausted;
        public float StaminaRatio => stamina;
        private const float Gravity = 20f;
        private const float ViewHeight = 1.61f;
        private const float PitchLimit = 78f;
        private CharacterController character;
        private GameAudio audioPlayer;
        private float pitch;
        private float verticalSpeed;
        private float stepTimer;
        private float walkCycle;
        public Camera View { get; private set; }
        public float WalkCycle => walkCycle;

        public void Initialize(Camera camera, Transform spawn, GameAudio gameAudio)
        {
            transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            audioPlayer = gameAudio;
            character = gameObject.AddComponent<CharacterController>();
            character.height = 1.75f;
            character.radius = 0.24f;
            character.center = Vector3.up * 0.88f;
            character.stepOffset = 0.25f;
            View = camera;
            if (!View)
            {
                GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                View = cameraObject.GetComponent<Camera>();
            }

            View.transform.SetParent(transform);
            View.transform.localPosition = Vector3.up * ViewHeight;
            View.transform.localRotation = Quaternion.identity;
            View.orthographic = false;
            View.nearClipPlane = 0.035f;
            View.farClipPlane = 75f;
            View.clearFlags = CameraClearFlags.SolidColor;
        }

        public void Tick(float deltaTime, float mouseSensitivity, bool headBob, float sprintMultiplier = 1f)
        {
            UpdateLook(mouseSensitivity);
            Keyboard keyboard = Keyboard.current;
            Vector2 input = ReadMovement(keyboard);
            bool shiftHeld = keyboard != null && keyboard.leftShiftKey.isPressed;
            if (!shiftHeld)
            {
                sprintExhausted = false;
            }

            bool running = shiftHeld && input.y > 0f && !sprintExhausted && stamina > 0f;
            // 소모와 회복 모두 15초가 걸린다. 완전히 지치면 Shift를 놓아야 다시 달릴 수 있다.
            stamina = Mathf.MoveTowards(stamina, running ? 0f : 1f, deltaTime / SprintDuration);
            if (running && stamina < 0.00001f)
            {
                stamina = 0f;
                sprintExhausted = true;
                running = false;
            }

            UpdateMovement(input, running, deltaTime, sprintMultiplier);
            UpdateWalkingEffects(input, running, headBob, deltaTime);
        }

        private void UpdateLook(float sensitivity)
        {
            if (Mouse.current == null) return;

            // 마우스 이동량은 이미 프레임 단위의 값이므로 deltaTime을 곱하지 않는다.
            Vector2 delta = Mouse.current.delta.ReadValue() * sensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -PitchLimit, PitchLimit);
            View.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            if (keyboard == null) return Vector2.zero;

            float horizontal = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float forward = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            // 대각선으로 이동할 때 속도가 빨라지지 않도록 정규화한다.
            return new Vector2(horizontal, forward).normalized;
        }

        private void UpdateMovement(Vector2 input, bool running, float deltaTime, float sprintMultiplier)
        {
            verticalSpeed = character.isGrounded ? -2f : verticalSpeed - Gravity * deltaTime;
            float speed = running ? BaseRunSpeed * sprintMultiplier : WalkSpeed;
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            Vector3 velocity = direction * speed + Vector3.up * verticalSpeed;
            character.Move(velocity * deltaTime);
        }

        private void UpdateWalkingEffects(Vector2 input, bool running, bool headBob, float deltaTime)
        {
            bool moving = input.sqrMagnitude > 0f;
            if (moving && character.isGrounded)
            {
                walkCycle += deltaTime * (running ? 12f : 8f);
                stepTimer -= deltaTime;
                if (stepTimer <= 0f)
                {
                    audioPlayer.PlayFootstep(running);
                    stepTimer = running ? 0.32f : 0.49f;
                }
            }
            else
            {
                walkCycle = Mathf.Lerp(walkCycle, 0f, deltaTime * 8f);
            }

            float offset = headBob && moving ? Mathf.Sin(walkCycle) * 0.016f : 0f;
            View.transform.localPosition = Vector3.up * (ViewHeight + offset);
        }

        public void SetPose(Vector3 position, float yaw)
        {
            // CharacterController를 잠시 꺼서 이전 위치의 충돌 상태가 남지 않도록 한다.
            character.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            character.enabled = true;
            pitch = 0f;
            verticalSpeed = 0f;
            walkCycle = 0f;
            stepTimer = 0f;
            View.transform.localRotation = Quaternion.identity;
            View.transform.localPosition = Vector3.up * ViewHeight;
        }
    }
}
