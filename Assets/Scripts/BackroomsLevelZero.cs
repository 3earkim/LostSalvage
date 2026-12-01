using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LostSalvage
{
    // 게임 상태와 안전실 ↔ 탐험 씬 전환을 관리한다.
    public sealed class BackroomsLevelZero : MonoBehaviour
    {
        public enum Difficulty { Easy, Hard }
        public Difficulty SelectedDifficulty { get; private set; } = Difficulty.Hard;
        public int RequiredItemCount => SelectedDifficulty == Difficulty.Easy ? 20 : 30;
        private bool HasRepairMaterials => storage && storage.Count >= RequiredItemCount;
        private const string ExplorationSceneName = "Level0Exploration";
        private const float DoorReach = 2.6f;
        private const float DoorCooldown = 0.65f;
        private const float FadeDuration = 0.25f;
        private const float RestFadeDuration = 1f;
        private const float FacilityReach = 1.8f;
        // 씬에 저장된 필드 이름을 유지해 기존 설정과 연결이 끊어지지 않게 한다.
        [Header("렌더링")]
        public UniversalRenderPipelineAsset pipeline3D;
        [Header("화면 및 조작")]
        [Range(0.02f, 0.3f)]
        public float mouseSensitivity = 0.09f;
        [Range(60f, 90f)]
        public float fieldOfView = 72f;
        public bool headBob = true;
        public bool IsPlaying { get; private set; }
        public bool IsGuideOpen { get; private set; }
        public bool HasStarted { get; private set; }
        public bool HudVisible { get; private set; } = true;
        public bool InShelter { get; private set; } = true;
        public bool IsTransitioning { get; private set; }
        public bool IsResting { get; private set; }
        public bool IsStarting { get; private set; }
        public bool IsCleared { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool ShowGameOver { get; private set; }
        public string GameOverReason { get; private set; } = "";
        public int HitCount { get; private set; }
        public bool IsRepairingElevator => elevator && elevator.IsRepairing;
        public int Day { get; private set; } = 1;
        public float StaminaRatio => player ? player.StaminaRatio : 1f;
        public float BatteryRatio => flashlight ? flashlight.BatteryRatio : 1f;
        public bool FlashlightOn => flashlight && flashlight.IsOn;
        public float ExplorationTime { get; private set; }
        public float TransitionOpacity { get; private set; }
        public string DoorPrompt { get; private set; } = "";
        public string PickupPrompt { get; private set; } = "";
        public PlayerInventory Inventory { get; } = new PlayerInventory();
        public string TransitionLabel { get; private set; } = "";

        private FirstPersonController player;
        private PlayerFlashlight flashlight;
        private GameAudio audioPlayer;
        private GameAtmosphere atmosphere;
        private LootManager loot;
        private LootItem targetLoot;
        private LevelZeroInterface screen;
        private LevelZeroArea shelter;
        private LevelZeroArea exploration;
        private LevelZeroDoor targetDoor;
        private ShelterBed shelterBed;
        private FlashlightCharger charger;
        private StorageChest storage;
        private BrokenElevator elevator;
        private ShelterGuideBook guideBook;
        private Component targetFacility;
        private Component[] facilities;
        private Scene shelterScene;
        private Scene explorationScene;
        private float doorTimer;
        private float nextDamageTime;
        private float reinforcementTime;
        private float reinforcementRetry;
        private int reinforcementWaves;
        private MonsterNavigation monsterNavigation;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int nextDebugItemId = -1;
#endif
        private void Awake()
        {
            atmosphere = gameObject.AddComponent<GameAtmosphere>();
            atmosphere.Initialize(pipeline3D);
        }

        private void Start()
        {
            shelterScene = gameObject.scene;
            shelter = LevelZeroArea.Find(shelterScene, true);
            shelterBed = shelter.GetComponentInChildren<ShelterBed>();
            charger = shelter.GetComponentInChildren<FlashlightCharger>();
            storage = shelter.GetComponentInChildren<StorageChest>();
            elevator = shelter.GetComponentInChildren<BrokenElevator>();
            guideBook = shelter.GetComponentInChildren<ShelterGuideBook>();
            // 같은 거리라면 앞에 있는 시설을 우선한다.
            facilities = new Component[] { guideBook, elevator, storage, shelterBed, charger };
            audioPlayer = gameObject.AddComponent<GameAudio>();
            audioPlayer.Initialize();
            CreatePlayer();
            loot = gameObject.AddComponent<LootManager>();
            loot.Initialize(Inventory);
            atmosphere.ApplyArea(true, player.View);
            screen = gameObject.AddComponent<LevelZeroInterface>();
            screen.Initialize(this);
            SetPlaying(false);
        }

        private void CreatePlayer()
        {
            GameObject playerObject = new GameObject("Wanderer / First person");
            playerObject.transform.SetParent(transform);
            player = playerObject.AddComponent<FirstPersonController>();
            player.Initialize(Camera.main, shelter.initialSpawn, audioPlayer);
            fieldOfView = Mathf.Clamp(fieldOfView, 60f, 90f);
            player.View.fieldOfView = fieldOfView;
            flashlight = player.View.gameObject.AddComponent<PlayerFlashlight>();
            flashlight.Initialize(player.View.transform);
        }

        private void Update()
        {
            if (!player || IsCleared || IsGameOver) return;

            Keyboard keyboard = Keyboard.current;
            if (IsGuideOpen)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CloseGuide();
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && HasStarted && !IsTransitioning) SetPlaying(!IsPlaying);

            if (!IsPlaying || IsTransitioning) return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                SetPlaying(false);
                return;
            }

            float deltaTime = Time.deltaTime;
            if (IsRepairingElevator)
            {
                UpdateInteractionTarget();
                return;
            }
            ExplorationTime += deltaTime;
            HandleShortcuts(keyboard);
            player.Tick(deltaTime, mouseSensitivity, headBob, Inventory.SprintMultiplier);
            if (TryClearGame()) return;
            flashlight.TickBattery(deltaTime);
            flashlight.UpdateSway(player.WalkCycle);
            doorTimer = Mathf.Max(0f, doorTimer - deltaTime);
            UpdateInteractionTarget();
            UpdateLootTarget();
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                // 탐험 구역에서 줍기 안내가 뜨면 아이템을 우선하고, 같은 입력으로 문까지 사용하지 않는다.
                if (!InShelter && targetLoot) TryPickup();
                else if (!TryReadGuide() && !TryRepairElevator() && !TryRest() && !TryChargeFlashlight() && !TryStoreItems()) TryUseDoor();
            }

            if (!InShelter && !IsTransitioning)
            {
                atmosphere.UpdateFixtures(exploration, player.transform.position, deltaTime);
                reinforcementTime += deltaTime;
                reinforcementRetry -= deltaTime;
                if (reinforcementTime >= 420f && reinforcementRetry <= 0f && monsterNavigation)
                {
                    if (monsterNavigation.SpawnPair())
                    {
                        reinforcementTime -= 420f;
                        reinforcementWaves++;
                    }
                    else reinforcementRetry = 10f;
                }
            }
        }

        private void HandleShortcuts(Keyboard keyboard)
        {
            if (keyboard == null) return;

            if (keyboard.hKey.wasPressedThisFrame)
            {
                HudVisible = !HudVisible;
            }

            if (keyboard.fKey.wasPressedThisFrame) flashlight.Toggle();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (keyboard.slashKey.wasPressedThisFrame &&
                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
            {
                AddDebugItems();
            }
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // ?(Shift + /): 실제 파밍 아이템과 번호가 겹치지 않는 테스트 소지품을 지급한다.
        public int AddDebugItems()
        {
            if (!IsPlaying || IsTransitioning || IsCleared || IsRepairingElevator) return 0;
            int added = 0;
            while (added < 10 && !Inventory.IsFull)
            {
                if (Inventory.Add(nextDebugItemId--)) added++;
            }
            if (screen) screen.Refresh();
            return added;
        }
#endif

        private void UpdateLootTarget()
        {
            targetLoot = !InShelter && !IsTransitioning ? loot.FindNearest(player.transform, player.View) : null;
            PickupPrompt = targetLoot ? (Inventory.IsFull ? "소지품이 가득 찼습니다 (15/15)" : "E 줍기") : "";
        }

        public bool TryPickup()
        {
            if (!IsPlaying || InShelter || IsTransitioning) return false;
            UpdateLootTarget();
            if (!targetLoot || !loot.Collect(targetLoot)) return false;
            targetLoot = null;
            PickupPrompt = "";
            return true;
        }

        private void UpdateInteractionTarget()
        {
            targetDoor = null;
            targetFacility = null;
            DoorPrompt = "";
            if (doorTimer > 0f || IsTransitioning) return;

            Transform view = player.View.transform;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, DoorReach))
            {
                targetFacility = hit.collider.GetComponentInParent<BrokenElevator>();
                if (targetFacility)
                {
                    DoorPrompt = ElevatorPrompt();
                    return;
                }

                targetDoor = hit.collider.GetComponentInParent<LevelZeroDoor>();
            }

            if (targetDoor && targetDoor.leadsToExploration == InShelter)
            {
                DoorPrompt = InShelter ? "E   탐험 구역으로 나가기" : "E   안전실로 돌아가기";
                return;
            }
            targetDoor = null;
            if (!InShelter) return;

            // 정밀하게 조준하지 않아도 가장 가까운 안전실 시설을 사용할 수 있다.
            float nearest = float.PositiveInfinity;
            foreach (Component facility in facilities)
            {
                float distance = DistanceToFacility(facility);
                if (distance > FacilityReach || distance >= nearest) continue;
                nearest = distance;
                targetFacility = facility;
            }
            DoorPrompt = targetFacility switch
            {
                ShelterGuideBook _ => "E 가이드 읽기",
                BrokenElevator _ => ElevatorPrompt(),
                StorageChest _ => "E 아이템 보관\n현재 갯수 " + storage.Count + "/" + RequiredItemCount,
                ShelterBed _ => "E 휴식을 취하기",
                FlashlightCharger _ => "E 손전등 충전하기",
                _ => ""
            };
        }

        private bool CanUseFacility(Component facility)
        {
            if (!IsPlaying || !InShelter || IsTransitioning || IsRepairingElevator || doorTimer > 0f) return false;
            UpdateInteractionTarget();
            return facility && targetFacility == facility;
        }

        public bool TryReadGuide()
        {
            if (!CanUseFacility(guideBook)) return false;
            IsGuideOpen = true;
            DoorPrompt = "";
            SetPlaying(false);
            return true;
        }

        public void CloseGuide()
        {
            if (!IsGuideOpen) return;
            IsGuideOpen = false;
            doorTimer = .2f;
            SetPlaying(true);
        }

        private float DistanceToFacility(Component facility)
        {
            if (!facility) return float.PositiveInfinity;
            float nearest = float.PositiveInfinity;
            Vector3 position = player.transform.position + Vector3.up * 0.6f;
            foreach (Collider collider in facility.GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled || collider.isTrigger) continue;
                Vector3 point = collider.ClosestPoint(position);
                float distance = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(point.x, point.z));
                if (distance >= nearest || distance > FacilityReach) continue;
                // 시선 방향은 요구하지 않되, 벽이나 다른 가구 너머에서는 사용할 수 없다.
                if (!SightLine.Clear(player.View.transform.position, point, player.transform, facility.transform,
                    QueryTriggerInteraction.UseGlobal)) continue;
                nearest = distance;
            }
            return nearest;
        }

        private string ElevatorPrompt()
        {
            if (elevator.IsOpen) return "";
            if (elevator.IsRepairing) return "수리 중...";
            int count = storage ? storage.Count : 0;
            string action = HasRepairMaterials ? "E 수리 가능" : "고장남";
            return action + "\n수리 가능까지 " + count + "/" + RequiredItemCount;
        }

        public bool TryRepairElevator()
        {
            if (!CanUseFacility(elevator) || !HasRepairMaterials || !elevator.BeginRepair()) return false;
            StartCoroutine(RepairElevator());
            return true;
        }

        private IEnumerator RepairElevator()
        {
            float elapsed = 0f;
            while (elapsed < 2f)
            {
                if (IsPlaying) elapsed += Time.deltaTime;
                yield return null;
            }
            yield return elevator.OpenDoors(this);
            UpdateInteractionTarget();
        }

        public bool TryClearGame()
        {
            if (!IsPlaying || !InShelter || IsTransitioning || IsCleared || IsGameOver ||
                !elevator || !elevator.ContainsPlayer(player.transform.position)) return false;
            StartCoroutine(ClearGame());
            return true;
        }

        private IEnumerator ClearGame()
        {
            IsTransitioning = true;
            DoorPrompt = "";
            PickupPrompt = "";
            TransitionLabel = "";
            // 내부에 자리를 잡고 문 쪽으로 시선을 돌려 닫히는 문을 볼 수 있게 한다.
            float yaw = player.transform.eulerAngles.y;
            player.SetPose(elevator.transform.TransformPoint(new Vector3(0f, .05f, -1.2f)), yaw);
            Quaternion from = player.transform.rotation;
            Quaternion to = elevator.transform.rotation;
            float elapsed = 0f;
            while (elapsed < .55f)
            {
                elapsed += Time.unscaledDeltaTime;
                player.transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / .55f));
                yield return null;
            }
            audioPlayer.PlayElevatorRide();
            yield return elevator.CloseDoors();
            Transform view = player.View.transform;
            Vector3 originalPosition = view.localPosition;
            Quaternion originalRotation = view.localRotation;
            elapsed = 0f;
            while (elapsed < 2.7f)
            {
                elapsed += Time.unscaledDeltaTime;
                float strength = Mathf.SmoothStep(0f, 1f, elapsed / .25f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (elapsed - 1.9f) / .8f));
                view.localPosition = originalPosition + new Vector3(Mathf.Sin(elapsed * 23f) * .012f,
                    Mathf.Sin(elapsed * 17f) * .02f, 0f) * strength;
                view.localRotation = originalRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 19f) * .22f * strength);
                elevator.UpdateRideLighting(elapsed);
                TransitionOpacity = Mathf.SmoothStep(0f, 1f, (elapsed - 1.7f) / 1f);
                yield return null;
            }
            view.localPosition = originalPosition;
            view.localRotation = originalRotation;
            audioPlayer.StopElevatorRide();
            yield return new WaitForSecondsRealtime(3f);
            IsCleared = true;
            IsTransitioning = false;
            TransitionOpacity = 0f;
            SetPlaying(false);
        }

        public void ReturnToMainMenu()
        {
            if (IsCleared) SceneManager.LoadScene("BackroomsLevel0");
        }

        public bool TryReceiveHit()
        {
            if (!IsPlaying || InShelter || IsTransitioning || IsCleared || IsGameOver || Time.unscaledTime < nextDamageTime) return false;
            nextDamageTime = Time.unscaledTime + 1f;
            HitCount = Mathf.Min(3, HitCount + 1);
            if (HitCount == 3) StartCoroutine(Rest(true));
            return true;
        }

        private IEnumerator GameOverSequence(string reason = "")
        {
            GameOverReason = reason;
            IsGameOver = true;
            IsTransitioning = true;
            DoorPrompt = "";
            PickupPrompt = "";
            TransitionLabel = "";
            yield return FadeTo(1f, .75f);
            SetPlaying(false);
            yield return new WaitForSecondsRealtime(3f);
            ShowGameOver = true;
            IsTransitioning = false;
            TransitionOpacity = 0f;
            screen.Refresh();
            yield return new WaitForSecondsRealtime(2f);
            SceneManager.LoadScene("BackroomsLevel0");
        }

        public bool TryChargeFlashlight()
        {
            if (!CanUseFacility(charger)) return false;
            flashlight.Recharge();
            screen.ShowChargingFeedback();
            doorTimer = DoorCooldown;
            return true;
        }

        public bool TryStoreItems()
        {
            if (!CanUseFacility(storage)) return false;
            storage.DepositAll(Inventory);
            UpdateInteractionTarget();
            screen.Refresh();
            return true;
        }

        public bool TryUseDoor()
        {
            if (!IsPlaying || IsTransitioning || IsRepairingElevator || doorTimer > 0f) return false;

            UpdateInteractionTarget();
            if (!targetDoor) return false;

            if (InShelter && !Application.CanStreamedLevelBeLoaded(ExplorationSceneName))
            {
                Debug.LogError("Level0Exploration scene is missing from Build Settings.");
                return false;
            }

            StartCoroutine(ChangeArea());
            return true;
        }

        public bool TryRest()
        {
            if (!CanUseFacility(shelterBed)) return false;
            StartCoroutine(Rest());
            return true;
        }

        private IEnumerator Rest(bool afterDefeat = false)
        {
            IsTransitioning = true;
            IsResting = true;
            targetDoor = null;
            targetFacility = null;
            DoorPrompt = "";
            PickupPrompt = "";
            targetLoot = null;
            TransitionLabel = "";
            try
            {
                // 완전히 어두워진 뒤에만 날짜를 바꾸고 다음 날을 잠시 보여 준다.
                yield return FadeTo(1f, RestFadeDuration);
                if (afterDefeat)
                {
                    TransitionLabel = "당신은 의식을 잃었습니다";
                    yield return new WaitForSecondsRealtime(1.5f);
                    // 보관함은 유지하고 들고 있던 재료는 원래 탐험 위치로 돌려놓는다.
                    loot.ReturnCarriedItems();
                    yield return ReturnToShelter();
                    PlacePlayer(shelter.initialSpawn);
                }
                Day++;
                reinforcementTime = reinforcementRetry = 0f;
                reinforcementWaves = 0;
                // Day 8에는 잠에서 깨어나지 않고 피로로 게임이 끝난다.
                if (Day >= 8)
                {
                    IsResting = false;
                    yield return GameOverSequence("당신은 지쳐 쓰러졌습니다");
                    yield break;
                }
                HitCount = 0;
                nextDamageTime = 0f;
                flashlight.Recharge();
                TransitionLabel = "Day" + Day;
                yield return new WaitForSecondsRealtime(.8f);
                yield return FadeTo(0f, RestFadeDuration);
            }
            finally
            {
                IsResting = false;
                IsTransitioning = false;
                TransitionOpacity = 0f;
                TransitionLabel = "";
                doorTimer = DoorCooldown;
                if (screen) screen.Refresh();
            }
        }

        private IEnumerator ChangeArea()
        {
            targetLoot = null;
            PickupPrompt = "";
            TransitionLabel = InShelter ? "LEVEL 0  /  탐험 구역으로" : "SHELTER  /  안전실로";
            IsTransitioning = true;
            targetDoor = null;
            DoorPrompt = "";
            try
            {
                yield return FadeTo(1f);
                if (InShelter)
                {
                    yield return LoadExploration();
                }
                else
                {
                    yield return ReturnToShelter();
                }

                Physics.SyncTransforms();
                yield return null;
                yield return FadeTo(0f);
            }
            finally
            {
                IsTransitioning = false;
                TransitionOpacity = 0f;
                doorTimer = DoorCooldown;
                if (screen) screen.Refresh();
            }
        }

        private IEnumerator LoadExploration()
        {
            // 안전실 씬에 있는 플레이어와 UI를 유지한 채 탐험 씬만 추가한다.
            yield return SceneManager.LoadSceneAsync(ExplorationSceneName, LoadSceneMode.Additive);
            explorationScene = SceneManager.GetSceneByName(ExplorationSceneName);
            SceneManager.SetActiveScene(explorationScene);
            exploration = LevelZeroArea.Find(explorationScene, false);
            StaticBatchingUtility.Combine(exploration.Root.gameObject);
            shelter.Root.gameObject.SetActive(false);
            InShelter = false;
            atmosphere.ApplyArea(false, player.View);
            PlacePlayer(exploration.arrival);
            // 움직이거나 사라질 아이템은 맵의 정적 배칭이 끝난 뒤에 만든다.
            Physics.SyncTransforms();
            loot.Populate(exploration);
            foreach (GameObject root in explorationScene.GetRootGameObjects())
            {
                monsterNavigation = root.GetComponent<MonsterNavigation>();
                if (!monsterNavigation) continue;
                monsterNavigation.Initialize(this, player, flashlight);
                for (int i = 0; i < reinforcementWaves; i++)
                    if (!monsterNavigation.SpawnPair()) break;
                break;
            }
        }

        private IEnumerator ReturnToShelter()
        {
            SceneManager.SetActiveScene(shelterScene);
            exploration.Root.gameObject.SetActive(false);
            exploration = null;
            shelter.Root.gameObject.SetActive(true);
            InShelter = true;
            atmosphere.ApplyArea(true, player.View);
            PlacePlayer(shelter.arrival);
            yield return SceneManager.UnloadSceneAsync(explorationScene);
        }

        private IEnumerator FadeTo(float target, float duration = FadeDuration)
        {
            while (!Mathf.Approximately(TransitionOpacity, target))
            {
                TransitionOpacity = Mathf.MoveTowards(TransitionOpacity, target, Time.unscaledDeltaTime / duration);
                yield return null;
            }
        }

        private void PlacePlayer(Transform spawn)
        {
            player.SetPose(spawn.position, spawn.eulerAngles.y);
            ExplorationTime = 0f;
        }

        public void SelectDifficulty(Difficulty difficulty)
        {
            // 게임을 시작한 뒤에는 수리 목표가 바뀌지 않게 한다.
            if (HasStarted || IsStarting || IsTransitioning) return;
            if (difficulty != Difficulty.Easy && difficulty != Difficulty.Hard) return;
            SelectedDifficulty = difficulty;
            if (screen) screen.Refresh();
        }

        public void StartGame()
        {
            if (HasStarted || IsStarting || IsTransitioning || IsCleared) return;
            StartCoroutine(OpeningSequence());
        }

        private IEnumerator OpeningSequence()
        {
            const float revealStart = 4.1f;
            IsStarting = true;
            IsTransitioning = true;
            TransitionLabel = "";
            Transform view = player.View.transform;
            Vector3 originalPosition = view.localPosition;
            Quaternion originalRotation = view.localRotation;
            bool finished = false;
            float elapsed = 0f;
            float startedAt = Time.realtimeSinceStartup;
            try
            {
                while (elapsed < 6f)
                {
                    elapsed = Time.realtimeSinceStartup - startedAt;
                    if (elapsed < 1.75f)
                    {
                        // 메인 메뉴는 흔들림 없이 검은 화면으로 이어진다.
                        TransitionOpacity = Mathf.SmoothStep(0f, 1f, (elapsed - .9f) / .85f);
                    }
                    else
                    {
                        // 완전 암전에서 화면을 교체하므로 시작 위치가 갑자기 노출되지 않는다.
                        HasStarted = true;
                        flashlight.SetModelVisible(true);
                        float reveal = Mathf.Clamp01((elapsed - revealStart) / 1.35f);
                        TransitionOpacity = 1f - Mathf.SmoothStep(0f, 1f, reveal);
                        float strength = elapsed < revealStart ? 0f :
                            1f - Mathf.SmoothStep(0f, 1f, (elapsed - revealStart) / 1.9f);
                        view.localPosition = originalPosition + new Vector3(
                            Mathf.Sin(elapsed * 25f) * .018f, Mathf.Sin(elapsed * 19f) * .012f, 0f) * strength;
                        view.localRotation = originalRotation * Quaternion.Euler(
                            Mathf.Sin(elapsed * 21f) * .35f * strength, 0f,
                            Mathf.Sin(elapsed * 17f) * .5f * strength);
                    }
                    yield return null;
                }
                finished = true;
            }
            finally
            {
                if (view)
                {
                    view.localPosition = originalPosition;
                    view.localRotation = originalRotation;
                }
                TransitionOpacity = 0f;
                IsStarting = false;
                IsTransitioning = false;
                HasStarted = finished;
                SetPlaying(finished);
            }
        }

        public void Enter()
        {
            if (IsStarting || IsTransitioning || IsCleared) return;
            HasStarted = true;
            SetPlaying(true);
        }

        public void SetPlaying(bool playing)
        {
            playing = playing && !IsCleared && !IsGameOver && !IsGuideOpen;
            IsPlaying = playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            if (audioPlayer) audioPlayer.SetPaused(!playing);

            if (flashlight) flashlight.SetModelVisible(playing);

            if (screen) screen.Refresh();
        }


        private void OnApplicationFocus(bool focused)
        {
            if (!focused && IsPlaying) SetPlaying(false);
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
