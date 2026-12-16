using System;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Deterministic sample-buffer synthesis for the resort soundscape. The buffers are
    /// plain float arrays in the -1..1 range, so tests can check them without Unity audio.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int DefaultSampleRate = 22050;

        /// <summary>Soft looping wind: low-passed noise with slow gusts.</summary>
        public static float[] WindLoop(float seconds, int seed, double cutoffHz = 380.0, int sampleRate = DefaultSampleRate)
        {
            int rate = Math.Max(8000, sampleRate);
            int count = Math.Max(1, (int)Math.Round(Math.Max(0.05f, seconds) * rate));
            float[] samples = new float[count];
            uint state = (uint)seed * 1664525u + 1013904223u;
            double filtered = 0.0;
            double alpha = MathUtil.Clamp(cutoffHz / (rate * 0.5), 0.005, 0.95);
            double phase = 0.0;
            double cycleCount = Math.Max(1.0, Math.Round(Math.Max(0.05f, seconds) * 0.25));
            double phaseStep = cycleCount * 2.0 * Math.PI / count;
            for (int i = 0; i < count; i++)
            {
                state = state * 1664525u + 1013904223u;
                double white = ((state >> 8) & 0xFFFF) / 32767.5 - 1.0;
                filtered += alpha * (white - filtered);
                phase += phaseStep;
                double gust = 0.55 + 0.45 * Math.Sin(phase);
                samples[i] = (float)(filtered * gust * 1.6);
            }
            Normalize(samples, 0.55f);
            FadeEdges(samples, 0.08f, rate);
            return samples;
        }

        /// <summary>Looping lift hum from a few harmonics with slow wobble.</summary>
        public static float[] LiftHum(float seconds, double fundamentalHz = 55.0, int sampleRate = DefaultSampleRate)
        {
            int rate = Math.Max(8000, sampleRate);
            int count = Math.Max(1, (int)Math.Round(Math.Max(0.05f, seconds) * rate));
            float[] samples = new float[count];
            double baseFreq = Math.Max(20.0, fundamentalHz);
            // Quantise to whole cycles so the loop point is phase-continuous.
            double cycles = Math.Max(1.0, Math.Round(baseFreq * Math.Max(0.05f, seconds)));
            double freq = cycles / Math.Max(0.05f, seconds);
            double wobbleCycles = Math.Max(1.0, Math.Round(Math.Max(0.05f, seconds) * 0.25));
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate;
                double wobble = Math.Sin(2.0 * Math.PI * wobbleCycles * t / Math.Max(0.05f, seconds));
                double phase = 2.0 * Math.PI * freq * t + wobble * 0.35;
                double value = Math.Sin(phase) * 0.55 + Math.Sin(phase * 2.0) * 0.25 + Math.Sin(phase * 3.0) * 0.12;
                samples[i] = (float)value;
            }
            Normalize(samples, 0.5f);
            FadeEdges(samples, 0.04f, rate);
            return samples;
        }

        /// <summary>Looping ski-edge carve swish: brighted noise with a slow pulse.</summary>
        public static float[] SkiCarve(float seconds, int seed, double brightness = 0.55, int sampleRate = DefaultSampleRate)
        {
            int rate = Math.Max(8000, sampleRate);
            int count = Math.Max(1, (int)Math.Round(Math.Max(0.05f, seconds) * rate));
            float[] samples = new float[count];
            uint state = (uint)seed * 1103515245u + 12345u;
            double low = 0.0;
            double high = 0.0;
            double cut = MathUtil.Clamp(brightness, 0.05, 0.95);
            double alphaLow = 0.02 + cut * 0.10;
            double alphaHigh = 0.25 + cut * 0.55;
            double pulseCycles = Math.Max(1.0, Math.Round(Math.Max(0.05f, seconds) * 2.0));
            for (int i = 0; i < count; i++)
            {
                state = state * 1103515245u + 12345u;
                double white = ((state >> 9) & 0xFFFF) / 32767.5 - 1.0;
                low += alphaLow * (white - low);
                high += alphaHigh * (white - high);
                double t = i / (double)rate;
                double pulse = 0.72 + 0.28 * Math.Sin(2.0 * Math.PI * pulseCycles * t / Math.Max(0.05f, seconds));
                samples[i] = (float)((high - low) * pulse * 1.5);
            }
            Normalize(samples, 0.55f);
            FadeEdges(samples, 0.04f, rate);
            return samples;
        }

        /// <summary>Short two-tone interface tick.</summary>
        public static float[] UiTick(int sampleRate = DefaultSampleRate)
        {
            int rate = Math.Max(8000, sampleRate);
            int count = Math.Max(1, (int)(0.075 * rate));
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate;
                double envelope = Math.Exp(-t * 46.0);
                double tone = Math.Sin(2.0 * Math.PI * 880.0 * t) * 0.65 + Math.Sin(2.0 * Math.PI * 1320.0 * t) * 0.25;
                samples[i] = (float)(tone * envelope);
            }
            Normalize(samples, 0.5f);
            FadeEdges(samples, 0.004f, rate);
            return samples;
        }

        /// <summary>Mixes two buffers sample by sample; the result is as long as the longer buffer.</summary>
        public static float[] Mix(float[] a, float[] b, float gainA = 1f, float gainB = 1f)
        {
            int length = Math.Max(a != null ? a.Length : 0, b != null ? b.Length : 0);
            float[] mixed = new float[length];
            for (int i = 0; i < length; i++)
            {
                float value = 0f;
                if (a != null && i < a.Length) value += a[i] * gainA;
                if (b != null && i < b.Length) value += b[i] * gainB;
                mixed[i] = Math.Max(-1f, Math.Min(1f, value));
            }
            return mixed;
        }

        public static float Rms(float[] samples)
        {
            if (samples == null || samples.Length == 0)
                return 0f;
            double sum = 0.0;
            for (int i = 0; i < samples.Length; i++)
                sum += samples[i] * (double)samples[i];
            return (float)Math.Sqrt(sum / samples.Length);
        }

        public static float Peak(float[] samples)
        {
            if (samples == null || samples.Length == 0)
                return 0f;
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float value = Math.Abs(samples[i]);
                if (value > peak) peak = value;
            }
            return peak;
        }

        /// <summary>Scales a buffer in place so its loudest sample sits at targetPeak.</summary>
        public static void Normalize(float[] samples, float targetPeak = 0.8f)
        {
            if (samples == null || samples.Length == 0)
                return;
            float peak = Peak(samples);
            if (peak <= 0.00001f)
                return;
            float gain = Math.Max(0f, targetPeak) / peak;
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Math.Max(-1f, Math.Min(1f, samples[i] * gain));
        }

        /// <summary>Linear fades at both ends so a loop has no click at the seam.</summary>
        public static void FadeEdges(float[] samples, float seconds = 0.02f, int sampleRate = DefaultSampleRate)
        {
            if (samples == null || samples.Length == 0)
                return;
            int fade = Math.Min(samples.Length / 2, Math.Max(1, (int)(Math.Max(0f, seconds) * Math.Max(8000, sampleRate))));
            if (fade <= 0)
                return;
            for (int i = 0; i < fade; i++)
            {
                float weight = i / (float)fade;
                samples[i] *= weight;
                samples[samples.Length - 1 - i] *= weight;
            }
        }
    }
}
