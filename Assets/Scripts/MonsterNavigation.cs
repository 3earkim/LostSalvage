using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace LostSalvage
{
    // 탐험 씬에 저장한 이동 경로를 등록하고 몬스터를 플레이어와 연결한다.
    public sealed class MonsterNavigation : MonoBehaviour
    {
        public NavMeshData navigationData;
        private NavMeshDataInstance instance;
        private BackroomsLevelZero game;
        private FirstPersonController player;
        private PlayerFlashlight flashlight;
        private readonly List<Vector3> floors = new List<Vector3>();

        private void OnEnable()
        {
            if (navigationData) instance = NavMesh.AddNavMeshData(navigationData);
        }

        public void Initialize(BackroomsLevelZero game, FirstPersonController player, PlayerFlashlight flashlight)
        {
            this.game = game;
            this.player = player;
            this.flashlight = flashlight;
            var area = LevelZeroArea.Find(gameObject.scene, false);
            foreach (Collider floor in area.GetComponentsInChildren<Collider>())
                if (floor.name == "Carpet") floors.Add(floor.bounds.center);
            var monsters = GetComponentsInChildren<MonsterChase>();
            game.GetComponent<GameAudio>().SetMonsters(monsters);
            foreach (MonsterChase monster in monsters)
                monster.Initialize(game, player, flashlight);
        }

        public bool SpawnPair()
        {
            var monsters = GetComponentsInChildren<MonsterChase>();
            var howler = System.Array.Find(monsters, m => m.kind == MonsterChase.Kind.Howler);
            var smiler = System.Array.Find(monsters, m => m.kind == MonsterChase.Kind.Smiler);
            if (!howler || !smiler || !FindSpawn(monsters, out Vector3 first) ||
                !FindSpawn(monsters, out Vector3 second, first)) return false;
            Spawn(howler, first);
            Spawn(smiler, second);
            game.GetComponent<GameAudio>().SetMonsters(GetComponentsInChildren<MonsterChase>());
            return true;
        }

        private bool FindSpawn(MonsterChase[] monsters, out Vector3 point, Vector3? other = null)
        {
            for (int attempt = 0; attempt < 150 && floors.Count > 0; attempt++)
            {
                Vector3 candidate = floors[Random.Range(0, floors.Count)];
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, NavMesh.AllAreas)) continue;
                point = hit.position;
                if (Vector3.Distance(point, player.transform.position) < 24f ||
                    (other.HasValue && Vector3.Distance(point, other.Value) < 8f)) continue;
                bool crowded = false;
                foreach (MonsterChase monster in monsters)
                    if (Vector3.Distance(point, monster.transform.position) < 8f) { crowded = true; break; }
                if (crowded || Physics.CheckBox(point + Vector3.up * 1.3f, new Vector3(1.25f, 1.2f, 1.75f),
                    Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(point, player.transform.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                return true;
            }
            point = Vector3.zero;
            return false;
        }

        private void Spawn(MonsterChase source, Vector3 position)
        {
            var monster = Instantiate(source, position, Quaternion.identity, transform);
            monster.name = source.kind + " Reinforcement";
            monster.Initialize(game, player, flashlight);
        }

        private void OnDisable()
        {
            foreach (NavMeshAgent agent in GetComponentsInChildren<NavMeshAgent>()) agent.enabled = false;
            if (instance.valid) instance.Remove();
        }
    }
}
