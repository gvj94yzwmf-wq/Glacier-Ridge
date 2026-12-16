using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>
    /// Plays the procedural resort soundscape: wind ambience, lift hum, ski carve and
    /// short interface ticks. Every clip is generated at startup from sample buffers.
    /// </summary>
    public sealed class ResortAudio : MonoBehaviour
    {
        public bool Enabled = true;

        private AudioSource _wind;
        private AudioSource _lift;
        private AudioSource _carve;
        private AudioSource _ui;
        private bool _ready;

        public void Initialize()
        {
            if (_wind != null)
                Destroy(_wind.gameObject);
            if (_lift != null)
                Destroy(_lift.gameObject);
            if (_carve != null)
                Destroy(_carve.gameObject);
            if (_ui != null)
                Destroy(_ui.gameObject);
            _wind = CreateLoop("Wind ambience", ProceduralAudio.WindLoop(8f, 11, 380.0));
            _lift = CreateLoop("Lift hum", ProceduralAudio.LiftHum(4f, 55.0));
            _carve = CreateLoop("Ski carve", ProceduralAudio.SkiCarve(1.5f, 29, 0.55));
            _ui = CreateSource("UI tick", ProceduralAudio.UiTick(), false);
            _ready = true;
        }

        private AudioSource CreateLoop(string sourceName, float[] samples)
        {
            AudioSource source = CreateSource(sourceName, samples, true);
            source.loop = true;
            source.Play();
            return source;
        }

        private AudioSource CreateSource(string sourceName, float[] samples, bool loop)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            AudioClip clip = AudioClip.Create(sourceName,
                Mathf.Max(1, samples != null ? samples.Length : 1), 1, ProceduralAudio.DefaultSampleRate, false);
            if (samples != null && samples.Length > 0)
                clip.SetData(samples, 0);
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        /// <summary>Follows weather wind, open lifts and player ski speed.</summary>
        public void UpdateState(ResortSim sim, SkiPlayer skier)
        {
            if (!_ready || _wind == null || _lift == null || _carve == null)
                return;
            float delta = Time.unscaledDeltaTime;
            bool active = Enabled && sim != null;

            float windTarget = 0f;
            if (active && sim.Weather != null)
            {
                float windKph = Mathf.Clamp((float)sim.Weather.WindSpeedKph, 0f, 90f);
                windTarget = Mathf.Lerp(0.10f, 0.32f, windKph / 90f);
            }
            _wind.volume = Mathf.MoveTowards(_wind.volume, windTarget, delta * 0.4f);

            float liftTarget = 0f;
            float liftPitch = 0.85f;
            if (active)
            {
                int running = 0;
                for (int i = 0; i < sim.Lifts.Count; i++)
                    if (sim.Lifts[i] != null && sim.Lifts[i].IsOpen)
                        running++;
                liftTarget = Mathf.Clamp(running * 0.045f, 0f, 0.26f);
                liftPitch = 0.82f + 0.25f * Mathf.Clamp01((float)sim.StaffingRatio);
            }
            _lift.volume = Mathf.MoveTowards(_lift.volume, liftTarget, delta * 0.5f);
            _lift.pitch = Mathf.Lerp(_lift.pitch, liftPitch, 1f - Mathf.Exp(-3f * delta));

            bool skiing = active && skier != null && skier.Active && !skier.Finished;
            float speedFactor = skiing ? Mathf.Clamp01(skier.SpeedKmh / 70f) : 0f;
            float carveTarget = speedFactor * 0.34f;
            _carve.volume = Mathf.MoveTowards(_carve.volume, carveTarget, delta * 1.6f);
            if (_carve.volume > 0.001f)
                _carve.pitch = Mathf.Lerp(0.85f, 1.28f, speedFactor);
        }

        public void PlayUiTick()
        {
            if (!_ready || !Enabled || _ui == null || _ui.clip == null)
                return;
            _ui.PlayOneShot(_ui.clip, 0.28f);
        }
    }
}
