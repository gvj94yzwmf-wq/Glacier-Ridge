using System;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Fixed-rate clock for the day cycle. Real frame time is accumulated and spent in
    /// equal simulation steps, so the same elapsed time gives the same day progress
    /// whatever the frame rate is. Leftover time stays in the accumulator for the next
    /// frame, and the day catch-up limit keeps a long hitch from ticking many days at once.
    /// </summary>
    public sealed class SimClock
    {
        public const float DefaultStepSeconds = 0.05f;

        public float DaySeconds;
        public float StepSeconds;

        /// <summary>Fixed steps the clock may spend in one Advance call.</summary>
        public int MaxStepsPerCall;

        /// <summary>Unspent real time, in simulated seconds (already multiplied by speed).</summary>
        public float Accumulator { get; private set; }

        /// <summary>Progress through the current day, 0..1. Values above 1 wait for a later day tick.</summary>
        public float DayProgress { get; private set; }

        public SimClock(float daySeconds = 16f, float stepSeconds = DefaultStepSeconds)
        {
            DaySeconds = Math.Max(1f, daySeconds);
            StepSeconds = Math.Max(0.001f, stepSeconds);
            MaxStepsPerCall = 640;
        }

        /// <summary>Clears the accumulator and sets the progress shown at the start of a day.</summary>
        public void Reset()
        {
            Reset(0f);
        }

        public void Reset(float progress)
        {
            Accumulator = 0f;
            DayProgress = Math.Max(0f, progress);
        }

        /// <summary>
        /// Spends up to <paramref name="maxDays"/> completed days and returns how many
        /// finished. A paused clock keeps its progress and accumulator unchanged.
        /// </summary>
        public int Advance(float deltaSeconds, float speed, bool paused, int maxDays)
        {
            if (paused || maxDays <= 0 || speed <= 0f)
                return 0;

            float dayLength = Math.Max(StepSeconds, DaySeconds);
            float incoming = deltaSeconds > 0f ? deltaSeconds * speed : 0f;
            Accumulator += incoming;

            // Keep at most the catch-up budget in the accumulator; anything older is dropped
            // so a long stall cannot turn into an unbounded backlog.
            float budgetSeconds = Math.Max(dayLength * maxDays, StepSeconds);
            if (Accumulator > budgetSeconds)
                Accumulator = budgetSeconds;

            int completedDays = 0;
            int steps = 0;
            int maxSteps = Math.Max(1, MaxStepsPerCall);
            while (Accumulator >= StepSeconds && steps < maxSteps)
            {
                // A day boundary waits until there is room under the catch-up cap; the
                // progress stays above 1 for the next call.
                if (DayProgress >= 1f)
                {
                    if (completedDays >= maxDays)
                        break;
                    DayProgress -= 1f;
                    completedDays++;
                    if (completedDays >= maxDays)
                        break;
                }

                Accumulator -= StepSeconds;
                steps++;
                DayProgress += StepSeconds / dayLength;
            }

            // The last step may just have filled the day without another loop pass.
            while (DayProgress >= 1f && completedDays < maxDays)
            {
                DayProgress -= 1f;
                completedDays++;
            }

            if (Accumulator < 0f)
                Accumulator = 0f;
            return completedDays;
        }
    }
}
