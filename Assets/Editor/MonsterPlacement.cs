using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostSalvage
{
    // 몬스터 모델과 고정 포즈를 배치한다. AI 연결은 MonsterAISetup에서 처리한다.
    public static class MonsterPlacement
    {
        [MenuItem("Lost Salvage/Place Exploration Monsters")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var current = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (current.isDirty) EditorSceneManager.SaveScene(current);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level0Exploration.unity");
            LevelZeroArea area = LevelZeroArea.Find(scene, false);
            Transform group = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "Monsters") group = root.transform;
            if (!group) group = new GameObject("Monsters").transform;
            // 맵 정적 배칭에 몬스터가 포함되지 않도록 별도 씬 루트 아래에 둔다.
            PlaceModel(group, area, "HOWLER", "Assets/monster/3/backrooms lifeform animations.fbx",
                "stalkingpose", 2.25f, new Vector3(29 * 2.8f, 0f, 50 * 2.8f));
            PlaceModel(group, area, "Smiler", "Assets/monster/smiler/Mutant Run.fbx",
                "mixamo.com", 1.9f, new Vector3(77 * 2.8f, 0f, 22 * 2.8f));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = group.gameObject;
        }

        private static void PlaceModel(Transform group, LevelZeroArea area, string name, string assetPath,
            string poseName, float height, Vector3 preferredPosition)
        {
            if (group.Find(name)) return;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (!source) throw new System.InvalidOperationException("Missing monster: " + assetPath);
            Transform anchor = new GameObject(name).transform;
            anchor.SetParent(group, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, anchor);
            DisableImportedEquipment(model.transform);
            foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
            {
                animator.applyRootMotion = false;
                animator.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            }
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__") && clip.name.Contains(poseName))
                {
                    clip.SampleAnimation(model, Mathf.Min(.12f, clip.length));
                    break;
                }
            }
            Bounds bounds = VisibleBounds(model.transform);
            if (bounds.size.y < .01f) throw new System.InvalidOperationException("Empty model bounds: " + name);
            model.transform.localScale *= height / bounds.size.y;
            bounds = VisibleBounds(model.transform);
            model.transform.localPosition += new Vector3(-bounds.center.x, .02f - bounds.min.y, -bounds.center.z);

            var floors = new List<Collider>();
            foreach (Collider collider in area.GetComponentsInChildren<Collider>())
                if (collider.name == "Carpet") floors.Add(collider);
            floors.Sort((a, b) => (a.bounds.center - preferredPosition).sqrMagnitude.CompareTo((b.bounds.center - preferredPosition).sqrMagnitude));
            bool placed = false;
            foreach (Collider floor in floors)
            {
                Vector3 position = floor.bounds.center;
                position.y = floor.bounds.max.y;
                if (Vector3.Distance(position, area.arrival.position) < 40f) continue;
                bool separated = true;
                foreach (Transform other in group)
                    if (other != anchor && Vector3.Distance(position, other.position) < 50f) separated = false;
                if (!separated) continue;
                anchor.position = position;
                Vector3 facing = area.arrival.position - position;
                facing.y = 0f;
                anchor.rotation = Quaternion.LookRotation(facing);
                bounds = VisibleBounds(model.transform);
                Physics.SyncTransforms();
                bool clear = true;
                foreach (Collider obstacle in Physics.OverlapBox(bounds.center,
                    bounds.extents + new Vector3(.18f, .01f, .18f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (obstacle != floor && !obstacle.transform.IsChildOf(anchor)) { clear = false; break; }
                }
                if (!clear) continue;
                placed = true;
                break;
            }
            if (!placed)
            {
                Object.DestroyImmediate(anchor.gameObject);
                throw new System.InvalidOperationException("No clear monster location: " + name);
            }
            bounds = VisibleBounds(model.transform);
            // 현재는 정지 모델이므로 전신을 감싸는 단순한 충돌 범위를 사용한다.
            BoxCollider body = anchor.gameObject.AddComponent<BoxCollider>();
            Quaternion rotation = anchor.rotation;
            anchor.rotation = Quaternion.identity;
            Bounds local = VisibleBounds(model.transform);
            body.center = local.center - anchor.position;
            body.size = local.size;
            anchor.rotation = rotation;
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        public static Bounds VisibleBounds(Transform model)
        {
            Bounds bounds = new Bounds();
            bool hasBounds = false;
            void Include(Vector3 point)
            {
                if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                else bounds.Encapsulate(point);
            }
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is SkinnedMeshRenderer skin)
                {
                    var mesh = new Mesh();
                    // FBX 뼈대의 배율이 중복 적용되지 않도록 로컬 좌표로 굽는다.
                    skin.BakeMesh(mesh, true);
                    foreach (Vector3 point in mesh.vertices) Include(skin.transform.TransformPoint(point));
                    skin.localBounds = mesh.bounds;
                    skin.updateWhenOffscreen = true;
                    Object.DestroyImmediate(mesh);
                }
                else
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh) continue;
                    Bounds local = filter.sharedMesh.bounds;
                    foreach (float x in new[] { -1f, 1f })
                        foreach (float y in new[] { -1f, 1f })
                            foreach (float z in new[] { -1f, 1f })
                                Include(renderer.transform.TransformPoint(local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))));
                }
            }
            return bounds;
        }

        public static void DisableImportedEquipment(Transform model)
        {
            // FBX에 딸려온 촬영용 카메라와 조명은 실제 게임 화면에 개입하지 않게 한다.
            foreach (Camera camera in model.GetComponentsInChildren<Camera>(true))
            {
                camera.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
            }
            foreach (Light light in model.GetComponentsInChildren<Light>(true))
            {
                light.enabled = false;
                light.lightmapBakeType = LightmapBakeType.Baked;
                PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            }
        }
    }
}
