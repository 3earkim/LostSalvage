using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LostSalvage
{
    // 안전실과 탐험 구역의 조명, 안개, 화면 효과를 담당한다.
    public sealed class GameAtmosphere : MonoBehaviour
    {
        private RenderPipelineAsset previousPipeline;
        private VolumeProfile profile;
        private bool originalFog;
        private Color originalFogColor;
        private Color originalAmbientColor;
        private float originalFogDensity;
        private float originalAmbientIntensity;
        private float originalReflectionIntensity;
        private FogMode originalFogMode;
        private AmbientMode originalAmbientMode;
        private float lightTime;
        private bool initialized;
        public void Initialize(UniversalRenderPipelineAsset pipeline)
        {
            previousPipeline = QualitySettings.renderPipeline;
            if (pipeline)
            {
                QualitySettings.renderPipeline = pipeline;
            }

            SaveOriginalSettings();
            CreateScreenEffects();
            initialized = true;
        }

        private void SaveOriginalSettings()
        {
            originalFog = RenderSettings.fog;
            originalFogColor = RenderSettings.fogColor;
            originalFogDensity = RenderSettings.fogDensity;
            originalFogMode = RenderSettings.fogMode;
            originalAmbientColor = RenderSettings.ambientLight;
            originalAmbientMode = RenderSettings.ambientMode;
            originalAmbientIntensity = RenderSettings.ambientIntensity;
            originalReflectionIntensity = RenderSettings.reflectionIntensity;
        }

        private void CreateScreenEffects()
        {
            Volume volume = new GameObject("Atmosphere / subtle film response").AddComponent<Volume>();
            volume.transform.SetParent(transform);
            volume.isGlobal = true;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;
            ColorAdjustments color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0f);
            color.contrast.Override(8f);
            color.saturation.Override(-12f);
            Bloom bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.16f);
            bloom.threshold.Override(1.3f);
            FilmGrain grain = profile.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.1f);
            grain.response.Override(0.8f);
            Vignette vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
        }

        public void ApplyArea(bool inShelter, Camera camera)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = inShelter ? new Color(0.27f, 0.3f, 0.275f) : new Color(0.1275f, 0.12f, 0.095f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = !inShelter;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.0165f, 0.016f, 0.0115f);
            RenderSettings.fogDensity = 0.0415f;
            RenderSettings.reflectionIntensity = inShelter ? 0.4f : 0.04f;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        public void UpdateFixtures(LevelZeroArea area, Vector3 playerPosition, float deltaTime)
        {
            lightTime += deltaTime;
            for (int i = 0; i < area.fixtures.Count; i++)
            {
                Light light = area.fixtures[i];
                if (!light) continue;

                // 멀리 있는 조명을 꺼서 넓은 맵의 렌더링 부담을 줄인다.
                float baseIntensity = area.GetBaseIntensity(i);
                light.enabled = Vector3.Distance(light.transform.position, playerPosition) < 13f;
                bool flickering = i % 5 == 0 && Mathf.Sin(lightTime * 1.4f + i * 3f) > 0.985f;
                float variation = flickering ? 0.3f : 0.96f + 0.04f * Mathf.Sin(lightTime * 22f + i);
                light.intensity = baseIntensity * variation;
            }
        }

        private void OnDestroy()
        {
            if (!initialized) return;

            QualitySettings.renderPipeline = previousPipeline;
            RenderSettings.fog = originalFog;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogDensity = originalFogDensity;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.ambientLight = originalAmbientColor;
            RenderSettings.ambientMode = originalAmbientMode;
            RenderSettings.ambientIntensity = originalAmbientIntensity;
            RenderSettings.reflectionIntensity = originalReflectionIntensity;
            if (profile)
            {
                foreach (VolumeComponent effect in profile.components)
                {
                    Destroy(effect);
                }

                Destroy(profile);
            }
        }
    }
}
