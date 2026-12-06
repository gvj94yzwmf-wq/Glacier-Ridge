using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>
    /// Wind, lift hum and crowd murmur, synthesised at load time so the project still ships no audio assets.
    /// Volumes follow the weather, the open lifts and the crowd size.
    /// </summary>
    public sealed class ResortAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private AudioSource _wind;
        private AudioSource _lift;
        private AudioSource _crowd;
        private float _windTarget = 0.28f;

        public void Initialize()
        {
            _wind = AddSource("Wind", BuildWind(4f), 0.28f);
            _lift = AddSource("Lift hum", BuildLiftHum(2f), 0.12f);
            _crowd = AddSource("Crowd", BuildCrowd(4f), 0.08f);
        }

        private AudioSource AddSource(string name, AudioClip clip, float volume)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.name = name;
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.Play();
            return source;
        }

        public void UpdateMix(ResortSim sim, float hour, bool paused)
        {
            if (sim == null || _wind == null)
                return;

            float windTarget;
            switch (sim.CurrentWeather)
            {
                case WeatherKind.Storm:
                    windTarget = 0.78f;
                    break;
                case WeatherKind.PowderDump:
                    windTarget = 0.5f;
                    break;
                case WeatherKind.Flurries:
                    windTarget = 0.36f;
                    break;
                case WeatherKind.Clear:
                    windTarget = 0.22f;
                    break;
                default:
                    windTarget = 0.3f;
                    break;
            }
            _windTarget = Mathf.Lerp(_windTarget, windTarget, Time.unscaledDeltaTime * 0.35f);
            _wind.volume = _windTarget * (paused ? 0.55f : 1f);

            int openLifts = 0;
            for (int i = 0; i < sim.Lifts.Count; i++)
                if (sim.Lifts[i].IsOpen)
                    openLifts++;
            float liftTarget = Mathf.Clamp(0.04f + openLifts * 0.04f * (float)sim.StaffingRatio, 0.04f, 0.32f);
            _lift.volume = Mathf.Lerp(_lift.volume, liftTarget * (paused ? 0.4f : 1f), Time.unscaledDeltaTime * 0.8f);

            float crowdTarget = Mathf.Clamp((float)(sim.Last.Guests / 1400.0) * 0.42f, 0f, 0.34f);
            if (paused)
                crowdTarget *= 0.4f;
            _crowd.volume = Mathf.Lerp(_crowd.volume, crowdTarget, Time.unscaledDeltaTime * 0.6f);
        }

        private static AudioClip BuildWind(float seconds)
        {
            int samples = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[samples];
            System.Random random = new System.Random(9127);
            float low = 0f;
            float lower = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += (white - low) * 0.035f;
                lower += (low - lower) * 0.012f;
                float gust = 0.65f + 0.35f * Mathf.Sin(i * 0.00037f) * Mathf.Sin(i * 0.00011f + 1.7f);
                data[i] = (low * 0.65f + lower * 0.9f) * gust;
            }
            return Clip("Wind loop", data);
        }

        private static AudioClip BuildLiftHum(float seconds)
        {
            int samples = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[samples];
            System.Random random = new System.Random(451);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float vibrato = 1f + 0.004f * Mathf.Sin(t * 2f * Mathf.PI * 0.8f);
                float hum = Mathf.Sin(2f * Mathf.PI * 54f * t * vibrato) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 108f * t) * 0.2f
                    + Mathf.Sin(2f * Mathf.PI * 162f * t) * 0.08f;
                float grit = ((float)random.NextDouble() * 2f - 1f) * 0.05f;
                data[i] = (hum + grit) * 0.6f;
            }
            return Clip("Lift hum loop", data);
        }

        private static AudioClip BuildCrowd(float seconds)
        {
            int samples = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[samples];
            System.Random random = new System.Random(778);
            float smoothed = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                smoothed += (white - smoothed) * 0.09f;
                float chatter = 0.55f + 0.45f * Mathf.Sin(i * 0.0031f + Mathf.Sin(i * 0.0007f) * 3f);
                data[i] = smoothed * chatter * 0.7f;
            }
            return Clip("Crowd loop", data);
        }

        private static AudioClip Clip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
