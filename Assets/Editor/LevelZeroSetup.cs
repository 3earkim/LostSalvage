using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LostSalvage.Editor
{
    public static class LevelZeroSetup
    {
        [MenuItem("Lost Salvage/Create 3D Level 0")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/BackroomsLevel0.unity"))
            {
                LevelZeroSceneAuthoring.SaveEditableScenes();
                return;
            }

            const string rendererPath = "Assets/Settings/LevelZeroRenderer.asset", pipelinePath = "Assets/Settings/LevelZeroPipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (!pipeline)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "LevelZeroPipeline";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
                var serialized = new SerializedObject(pipeline);
                var list = serialized.FindProperty("m_RendererDataList");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                serialized.FindProperty("m_DefaultRendererIndex").intValue = 0;
                serialized.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
                serialized.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                serialized.FindProperty("m_MSAA").intValue = 4;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Level 0 Prototype", typeof(BackroomsLevelZero)).GetComponent<BackroomsLevelZero>();
            game.pipeline3D = pipeline;
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(5.6f, 1.66f, 5.6f);
            camera.GetComponent<Camera>().fieldOfView = 72;
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/BackroomsLevel0.unity");
            PrepareExplorationScene();
            AssetDatabase.SaveAssets();
            LevelZeroSceneAuthoring.SaveEditableScenes();
        }

        public static void PrepareExplorationScene()
        {
            const string path = "Assets/Scenes/Level0Exploration.unity";
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, path);
                EditorSceneManager.CloseScene(scene, true);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/BackroomsLevel0.unity", true),
                new EditorBuildSettingsScene(path, true)
            };
            AssetDatabase.SaveAssets();
        }
    }
}
