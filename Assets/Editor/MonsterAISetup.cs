using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace LostSalvage
{
    public static class MonsterAISetup
    {
        [MenuItem("Lost Salvage/Configure Monster Chase")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level0Exploration.unity");
            var area = LevelZeroArea.Find(scene, false);
            Transform group = null;
            foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == "Monsters") group = root.transform;
            if (!group) throw new System.InvalidOperationException("Monsters root missing");
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(area.Root, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = .65f;
            settings.agentHeight = 2.3f;
            settings.agentClimb = .25f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .12f;
            var bounds = new Bounds(new Vector3(133f, 1f, 100f), new Vector3(280f, 8f, 210f));
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (!data) throw new System.InvalidOperationException("NavMesh build failed");
            const string path = "Assets/Art/LevelZeroGenerated/Exploration/MonsterNavigation.asset";
            var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (saved) { EditorUtility.CopySerialized(data, saved); Object.DestroyImmediate(data); }
            else { AssetDatabase.CreateAsset(data, path); saved = data; }
            var navigation = group.GetComponent<MonsterNavigation>();
            if (!navigation) navigation = group.gameObject.AddComponent<MonsterNavigation>();
            navigation.navigationData = saved;
            foreach (Transform monster in group)
            {
                var box = monster.GetComponent<BoxCollider>();
                if (box) Object.DestroyImmediate(box);
                var body = monster.GetComponent<CapsuleCollider>();
                if (!body) body = monster.gameObject.AddComponent<CapsuleCollider>();
                body.height = monster.name.StartsWith("HOWLER") ? 2.25f : 1.9f;
                body.radius = .35f;
                body.center = Vector3.up * body.height / 2f;
                var agent = monster.GetComponent<NavMeshAgent>();
                if (!agent) agent = monster.gameObject.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.agentTypeID = settings.agentTypeID;
                agent.radius = monster.name.StartsWith("HOWLER") ? .35f : .55f;
                agent.height = body.height;
                agent.stoppingDistance = .3f;
                agent.acceleration = 14f;
                agent.angularSpeed = monster.name.StartsWith("HOWLER") ? 240f : 540f;
                var chase = monster.GetComponent<MonsterChase>();
                if (!chase) chase = monster.gameObject.AddComponent<MonsterChase>();
                chase.kind = monster.name.StartsWith("HOWLER") ? MonsterChase.Kind.Howler : MonsterChase.Kind.Smiler;
                chase.chaseRoar = chase.kind == MonsterChase.Kind.Howler ? AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/monster/3/mixkit-big-dragon-in-the-wild-roar-16.wav") : null;
            }
            EditorUtility.SetDirty(navigation);
            EditorUtility.SetDirty(saved);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }
}
