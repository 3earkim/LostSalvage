using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LostSalvage.Editor
{
    [InitializeOnLoad]
    public static class LevelZeroSceneAuthoring
    {
        const string Home = "Assets/Scenes/BackroomsLevel0.unity";
        const string Map = "Assets/Scenes/Level0Exploration.unity";
        static LevelZeroSceneAuthoring()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Home);
                }
            };
        }

        [MenuItem("Lost Salvage/Save Editable Level 0 Scenes")]
        public static void SaveEditableScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new System.InvalidOperationException("Stop Play before saving editable scenes.");
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            LevelZeroSetup.PrepareExplorationScene();
            SaveArea(Home, true);
            SaveArea(Map, false);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/LevelZeroPipeline.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(current, false);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Home);
            AssetDatabase.SaveAssets();
            OpenExploration();
        }

        static void SaveArea(string path, bool safe)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            SceneManager.SetActiveScene(scene);
            // Subsequent calls keep every hand-edited object and transform.
            foreach (var root in scene.GetRootGameObjects())
            {
                var existing = root.GetComponent<LevelZeroArea>();
                if (!existing) continue;

                if (!existing.organizedForEditing)
                {
                    Organize(existing.transform);
                    existing.organizedForEditing = true;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                return;
            }

            var env = new LevelZeroEnvironment();
            if (safe) env.BuildSafeRoom();
            else
            {
                env.Build();
            }

            SceneManager.MoveGameObjectToScene(env.Root.gameObject, scene);
            var area = env.Root.gameObject.AddComponent<LevelZeroArea>();
            area.isShelter = safe;
            area.fixtures.AddRange(env.Fixtures);
            area.arrival = Marker(env.Root, safe ? "Arrival / Return from exploration" : "Arrival / Enter from shelter", safe ? new Vector3(0, .05f, LevelZeroEnvironment.ShelterSize / 2f - 1.75f) : env.ExplorationArrival, safe ? 180 : 0);
            area.initialSpawn = safe ? Marker(env.Root, "Initial player position", new Vector3(0, .05f, -LevelZeroEnvironment.ShelterSize / 6f), 0) : area.arrival;
            Organize(env.Root);
            area.organizedForEditing = true;
            string folder = "Assets/Art/LevelZeroGenerated/" + (safe ? "Shelter" : "Exploration");
            EnsureFolder(folder);
            for (int i = 0; i < env.Resources.Count; i++)
            {
                var resource = env.Resources[i];
                if (!resource || AssetDatabase.Contains(resource)) continue;

                string name = System.Text.RegularExpressions.Regex.Replace(resource.name, "[^a-zA-Z0-9_-]", "_");
                string extension = resource is Material ? ".mat" : ".asset";
                AssetDatabase.CreateAsset(resource, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + i.ToString("D2") + "_" + name + extension));
            }

            foreach (var renderer in env.Root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.GetComponentInParent<LevelZeroDoor>())
                {
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = safe ? new Color(.27f, .3f, .275f) : new Color(.1275f, .12f, .095f);
            RenderSettings.fog = !safe;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.0165f, .016f, .0115f);
            RenderSettings.fogDensity = .0415f;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static Transform Marker(Transform parent, string name, Vector3 position, float yaw)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent);
            g.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return g.transform;
        }

        static void Organize(Transform root)
        {
            var children = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in root)
            {
                children.Add(child);
            }

            var folders = new System.Collections.Generic.Dictionary<string, Transform>();
            foreach (var child in children)
            {
                string category = GetCategory(child);
                if (!folders.TryGetValue(category, out var folder))
                {
                    folder = new GameObject(category).transform;
                    folder.SetParent(root, false);
                    folders.Add(category, folder);
                }

                child.SetParent(folder, true);
            }
        }

        private static string GetCategory(Transform child)
        {
            string name = child.name.ToLowerInvariant();
            if (name.Contains("arrival") || name.Contains("initial player")) return "Spawn Points";

            if (child.GetComponent<LevelZeroDoor>()) return "Doors";

            if (name.Contains("fluorescent") || name.Contains("lamp") || name.Contains("illumination")) return "Lighting";

            if (name.Contains("column")) return "Columns";

            if (name.Contains("ceiling") || name.Contains("t-grid")) return "Ceiling";

            if (name == "carpet" || name.Contains("floor")) return "Floor";

            if (name.Contains("wall") || name.Contains("skirting") || name.Contains("partition")) return "Walls";

            return "Details";
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }

        [MenuItem("Lost Salvage/Open Exploration Map")]
        public static void OpenExploration() => Open(Map);
        [MenuItem("Lost Salvage/Open Shelter")]
        public static void OpenShelter() => Open(Home);
        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (mode != OpenSceneMode.Single || (scene.path != Home && scene.path != Map)) return;
            // 씬을 바꾼 뒤 이전 맵의 먼 카메라 위치가 남지 않게 한다.
            FocusArea(scene);
        }

        static void Open(string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            FocusCurrentArea();
        }

        [MenuItem("Lost Salvage/Focus Current Area")]
        public static void FocusCurrentArea()
        {
            FocusArea(SceneManager.GetActiveScene());
        }

        static void FocusArea(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (scene.path != Home && scene.path != Map) return;
            LevelZeroArea area = null;
            foreach (var g in scene.GetRootGameObjects())
            {
                area = g.GetComponent<LevelZeroArea>();
                if (area)
                {
                    Selection.activeGameObject = g;
                    break;
                }
            }
            if (!area) return;

            var view = SceneView.lastActiveSceneView;
            if (!view)
            {
                view = EditorWindow.GetWindow<SceneView>();
            }

            view.sceneLighting = false;
            bool safe = area.isShelter;
            view.in2DMode = false;
            view.orthographic = false;
            Vector3 pivot = safe ? area.Root.TransformPoint(new Vector3(0, 1.4f, -1.2f)) :
                area.arrival.position + Vector3.up * 1.4f + area.arrival.forward * 3f;
            view.LookAtDirect(pivot, Quaternion.Euler(5, safe ? 180 : area.arrival.eulerAngles.y, 0), safe ? 2f : 1.5f);
            view.Repaint();
            view.Focus();
        }
    }
}
