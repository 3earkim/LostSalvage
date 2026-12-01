using UnityEngine;
using UnityEngine.AI;

namespace LostSalvage
{
    public sealed class MonsterChase : MonoBehaviour
    {
        public enum Kind { Howler, Smiler }
        public enum Behaviour { Idle, Chasing, Fleeing, Cooldown }
        public Kind kind;
        public AudioClip chaseRoar;
        public Behaviour State { get; private set; }
        public float ChaseTime { get; private set; }
        public float LightExposure { get; private set; }
        private const float DetectionRange = 20f;
        private BackroomsLevelZero game;
        private FirstPersonController player;
        private PlayerFlashlight flashlight;
        private NavMeshAgent agent;
        private CapsuleCollider body;
        private CharacterController playerBody;
        private float destinationTimer;
        private float stateTime;
        private Vector3 patrolCenter;
        private Vector3 entrancePosition;
        private float patrolTimer;
        private AudioSource voice;
        private float roarTimer;
        private bool voicePaused;
        private Vector3 progressPosition;
        private float progressTime;
        private float detourTime;

        public void Initialize(BackroomsLevelZero owner, FirstPersonController controller, PlayerFlashlight torch)
        {
            game = owner;
            player = controller;
            flashlight = torch;
            agent = GetComponent<NavMeshAgent>();
            agent.autoRepath = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.avoidancePriority = Random.Range(30, 70);
            if (kind == Kind.Smiler) { agent.radius = .55f; agent.angularSpeed = 540f; }
            body = GetComponent<CapsuleCollider>();
            playerBody = player.GetComponent<CharacterController>();
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                Debug.LogError("몬스터 주변에 이동 경로가 없습니다: " + name);
                enabled = false;
                return;
            }
            transform.position = hit.position;
            agent.enabled = true;
            agent.Warp(hit.position);
            agent.isStopped = true;
            patrolCenter = hit.position;
            entrancePosition = player.transform.position;
            if (kind == Kind.Howler && chaseRoar)
            {
                // 증원 개체를 복제할 때 이미 복사된 음원을 재사용한다.
                Transform existingVoice = transform.Find("HOWLER chase voice");
                voice = existingVoice ? existingVoice.GetComponent<AudioSource>() :
                    new GameObject("HOWLER chase voice").AddComponent<AudioSource>();
                voice.Stop();
                voice.transform.SetParent(transform, false);
                voice.transform.localPosition = Vector3.up * 1.2f;
                voice.clip = chaseRoar;
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = 3f;
                voice.maxDistance = 32f;
                voice.volume = .32f;
                voice.dopplerLevel = 0f;
            }
        }

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (!agent || !agent.enabled || !agent.isOnNavMesh || !game) return;
            if (!game.IsPlaying || game.InShelter || game.IsTransitioning)
            {
                agent.isStopped = true;
                if (voice && voice.isPlaying) { voice.Pause(); voicePaused = true; }
                return;
            }
            if (voicePaused) { voice.UnPause(); voicePaused = false; }
            float distance = Vector3.Distance(transform.position, player.transform.position);
            stateTime += deltaTime;
            destinationTimer -= deltaTime;
            if (State == Behaviour.Idle)
            {
                if (distance <= DetectionRange && CanSeePlayer()) BeginChase();
                else Patrol(deltaTime);
            }
            else if (State == Behaviour.Chasing)
            {
                ChaseTime += deltaTime;
                LightExposure = kind == Kind.Smiler && flashlight.IsIlluminating(body) ? LightExposure + deltaTime : 0f;
                if (kind == Kind.Howler && ChaseTime >= 10f) StopChase();
                else if (kind == Kind.Smiler && LightExposure >= 1f) BeginFlee();
                else
                {
                    agent.isStopped = false;
                    agent.speed = kind == Kind.Howler ?
                        FirstPersonController.BaseRunSpeed * PlayerInventory.LightSprintMultiplier * .8f : 3.5f;
                    detourTime = Mathf.Max(0f, detourTime - deltaTime);
                    if (destinationTimer <= 0f && detourTime <= 0f && !agent.pathPending)
                    {
                        if (NavMesh.SamplePosition(player.transform.position, out NavMeshHit goal, 1.5f, NavMesh.AllAreas) &&
                            (!agent.hasPath || agent.isPathStale || (agent.destination - goal.position).sqrMagnitude > .36f))
                            agent.SetDestination(goal.position);
                        destinationTimer = .35f;
                    }
                }
            }
            else if (State == Behaviour.Fleeing)
            {
                agent.isStopped = false;
                if (stateTime >= 3.5f || (!agent.pathPending && agent.remainingDistance < .5f)) StopChase();
            }
            else
            {
                agent.isStopped = true;
                // 두 몬스터 모두 짧게 쉰 뒤 배회하거나 가까운 플레이어를 다시 감지한다.
                if (stateTime >= 3f)
                {
                    State = Behaviour.Idle;
                    patrolTimer = 0f;
                }
            }

            if (State == Behaviour.Chasing && voice)
            {
                roarTimer -= deltaTime;
                if (roarTimer <= 0f && !voice.isPlaying)
                {
                    voice.pitch = Random.Range(.94f, 1.03f);
                    voice.Play();
                    roarTimer = Mathf.Max(6.5f, chaseRoar.length / voice.pitch + 1f);
                }
            }
            RecoverSmilerMovement(deltaTime, distance);
            CheckContactDamage();
        }

        private void RecoverSmilerMovement(float deltaTime, float playerDistance)
        {
            if (kind != Kind.Smiler || State != Behaviour.Chasing || agent.pathPending || playerDistance < 1f)
            {
                progressPosition = transform.position;
                progressTime = 0f;
                return;
            }
            progressTime += deltaTime;
            if (progressTime < 1.25f) return;
            bool stuck = (transform.position - progressPosition).sqrMagnitude < .0225f;
            progressPosition = transform.position;
            progressTime = 0f;
            if (!stuck || !agent.hasPath || agent.remainingDistance < .7f) return;
            Vector3 forward = agent.steeringTarget - transform.position;
            forward.y = 0f;
            if (forward.sqrMagnitude < .01f) forward = transform.forward;
            // 옆이나 뒤로 잠시 빠진다. 직선 이동이 막힌 벽 반대편은 선택하지 않는다.
            foreach (float angle in new[] { 90f, -90f, 135f, -135f, 180f, 45f, -45f })
            {
                Vector3 point = transform.position + Quaternion.Euler(0f, angle, 0f) * forward.normalized * 1.2f;
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, .4f, NavMesh.AllAreas) ||
                    Vector3.Distance(transform.position, hit.position) < .5f ||
                    NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas)) continue;
                if (!agent.SetDestination(hit.position)) continue;
                detourTime = 1.5f;
                return;
            }
            // 우회 자리가 없으면 기존 경로를 버리고 플레이어 경로를 다시 요청한다.
            agent.ResetPath();
            destinationTimer = 0f;
        }

        private void CheckContactDamage()
        {
            // CharacterController는 충돌체 안으로 들어가기 전에 멈추므로 겹침만 검사하면 피해가 누락된다.
            Bounds monsterBounds = body.bounds;
            Bounds playerBounds = playerBody.bounds;
            if (monsterBounds.max.y < playerBounds.min.y || playerBounds.max.y < monsterBounds.min.y) return;
            Vector3 offset = monsterBounds.center - playerBounds.center;
            offset.y = 0f;
            float contactRange = body.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z)
                + playerBody.radius * Mathf.Max(player.transform.lossyScale.x, player.transform.lossyScale.z) + .1f;
            if (offset.sqrMagnitude <= contactRange * contactRange && CanSeePlayer()) game.TryReceiveHit();
        }

        private bool CanSeePlayer()
        {
            return SightLine.Clear(transform.position + Vector3.up * 1.2f, player.View.transform.position,
                transform, player.transform);
        }

        private void Patrol(float deltaTime)
        {
            agent.isStopped = false;
            agent.speed = 1.3f;
            patrolTimer -= deltaTime;
            if (patrolTimer > 0f || agent.pathPending) return;
            if (agent.hasPath && agent.remainingDistance > .6f) return;
            patrolTimer = 2f;
            // 처음 배치된 구역 주변을 배회하며, 연결된 바닥만 목적지로 고른다.
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 18f;
                Vector3 point = patrolCenter + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
                if (Vector3.Distance(hit.position, entrancePosition) < 18f) continue;
                if (Vector3.Distance(hit.position, transform.position) < 3f) continue;
                var path = new NavMeshPath();
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                agent.SetPath(path);
                return;
            }
        }

        private void BeginChase()
        {
            State = Behaviour.Chasing;
            ChaseTime = 0f;
            LightExposure = 0f;
            stateTime = 0f;
            destinationTimer = 0f;
            roarTimer = 0f;
            progressPosition = transform.position;
            progressTime = detourTime = 0f;
        }

        private void StopChase()
        {
            State = Behaviour.Cooldown;
            stateTime = 0f;
            LightExposure = 0f;
            agent.ResetPath();
            agent.isStopped = true;
            if (voice) voice.Stop();
            voicePaused = false;
        }

        private void BeginFlee()
        {
            Vector3 away = transform.position - player.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < .01f) away = transform.forward;
            away.Normalize();
            var path = new NavMeshPath();
            // 벽 너머의 점을 고르지 않도록 연결된 도주 경로를 찾는다.
            foreach (float angle in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * away;
                if (!NavMesh.SamplePosition(transform.position + direction * 10f, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
                if (Vector3.Distance(hit.position, player.transform.position) < Vector3.Distance(transform.position, player.transform.position) + 2f) continue;
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                State = Behaviour.Fleeing;
                stateTime = 0f;
                agent.speed = 4.8f;
                agent.isStopped = false;
                agent.SetPath(path);
                return;
            }
            // 막다른 곳에서는 추격부터 멈춘다.
            StopChase();
        }

        private void OnDisable()
        {
            if (voice) voice.Stop();
            voicePaused = false;
            if (agent && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }
    }
}
