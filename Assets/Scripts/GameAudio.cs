using UnityEngine;

namespace LostSalvage
{
    // 외부 음원 없이 형광등 환경음, 발소리와 엘리베이터 이동음을 만든다.
    public sealed class GameAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private AudioSource ambience;
        private AudioSource footsteps;
        private AudioClip humClip;
        private AudioClip stepClip;
        private AudioSource elevatorSound;
        private AudioClip elevatorClip;
        private BackroomsLevelZero game;
        private MonsterChase[] monsters;
        public void Initialize()
        {
            game = GetComponent<BackroomsLevelZero>();
            System.Random random = new System.Random(12);
            humClip = CreateHum(random);
            stepClip = CreateFootstep(random);
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = humClip;
            ambience.loop = true;
            ambience.volume = 0.045f;
            ambience.Play();
            footsteps = gameObject.AddComponent<AudioSource>();
            footsteps.spatialBlend = 0f;
            elevatorClip = CreateElevatorRide(random);
            elevatorSound = gameObject.AddComponent<AudioSource>();
            elevatorSound.clip = elevatorClip;
            elevatorSound.volume = .3f;
        }

        public void SetMonsters(MonsterChase[] values) => monsters = values;

        private void Update()
        {
            // 컷신의 음량과 일시정지 처리는 기존 흐름을 유지한다.
            if (!game || !game.IsPlaying || game.IsTransitioning) return;
            float volume = .13f;
            if (!game.InShelter && monsters != null)
                foreach (MonsterChase monster in monsters)
                    if (monster && monster.isActiveAndEnabled && monster.kind == MonsterChase.Kind.Smiler &&
                        monster.State == MonsterChase.Behaviour.Chasing)
                    {
                        volume = .22f;
                        break;
                    }
            ambience.volume = Mathf.MoveTowards(ambience.volume, volume, Time.unscaledDeltaTime * .18f);
        }

        private static AudioClip CreateHum(System.Random random)
        {
            float[] samples = new float[SampleRate * 3];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                float lowTone = 0.15f * Mathf.Sin(time * 60f * Mathf.PI * 2f);
                float highTone = 0.035f * Mathf.Sin(time * 120f * Mathf.PI * 2f);
                float noise = ((float)random.NextDouble() - 0.5f) * 0.08f;
                samples[i] = lowTone + highTone + noise;
            }

            AudioClip clip = AudioClip.Create("Fluorescent ballast and ventilation", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateFootstep(System.Random random)
        {
            float[] samples = new float[SampleRate / 5];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                float noise = ((float)random.NextDouble() - 0.5f) * 0.3f;
                float impact = Mathf.Sin(time * 95f * Mathf.PI * 2f) * 0.3f;
                samples[i] = (noise + impact) * Mathf.Exp(-time * 32f);
            }

            AudioClip clip = AudioClip.Create("Damp carpet footfall", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void PlayFootstep(bool running)
        {
            footsteps.pitch = Random.Range(0.88f, 1.12f);
            footsteps.PlayOneShot(stepClip, running ? 0.32f : 0.19f);
        }

        public void SetPaused(bool paused)
        {
            ambience.volume = paused ? 0.045f : 0.13f;
        }

        private static AudioClip CreateElevatorRide(System.Random random)
        {
            float[] samples = new float[(int)(SampleRate * 3.5f)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                float noise = (float)random.NextDouble() - .5f;
                float motor = Mathf.SmoothStep(0f, 1f, time / .3f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (time - 2.3f) / .5f));
                float value = motor * (.18f * Mathf.Sin(time * 52f * Mathf.PI * 2f) + noise * .035f);
                value += Mathf.Exp(-time * 28f) * (noise * .22f + Mathf.Sin(time * 140f * Mathf.PI * 2f) * .2f);
                float arrival = time - 2.7f;
                if (arrival > 0f)
                    value += Mathf.Sin(arrival * 880f * Mathf.PI * 2f) * Mathf.Exp(-arrival * 5f) * Mathf.Min(1f, arrival * 80f) * .24f;
                samples[i] = value;
            }
            AudioClip clip = AudioClip.Create("Elevator motor and arrival bell", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void PlayElevatorRide()
        {
            footsteps.Stop();
            ambience.volume = .035f;
            elevatorSound.Play();
        }

        public void StopElevatorRide()
        {
            if (elevatorSound) elevatorSound.Stop();
        }

        private void OnDestroy()
        {
            if (elevatorClip) Destroy(elevatorClip);
            if (humClip) Destroy(humClip);

            if (stepClip) Destroy(stepClip);
        }
    }
}
