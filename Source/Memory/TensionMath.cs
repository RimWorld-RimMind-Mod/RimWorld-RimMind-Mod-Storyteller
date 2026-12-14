using System;

namespace RimMind.Storyteller.Memory
{
    public static class TensionMath
    {
        public const int TicksPerDay = RimMind.Domain.Common.RimMindTime.TicksPerDay;

        public static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= 0f) return 0f;
            if (value >= 1f) return 1f;
            return value;
        }

        /// <summary>
        /// Converts a game tick to a 1-based colony day number.
        /// </summary>
        public static int TicksToDay(int tick)
        {
            return RimMind.Domain.Common.RimMindTime.TicksToDay(tick);
        }

        public static float ComputeDecay(float currentTension, float decayPerDay, int ticksElapsed)
        {
            float clampedTension = Clamp01(currentTension);
            if (ticksElapsed <= 0 || float.IsNaN(decayPerDay) || float.IsInfinity(decayPerDay) || decayPerDay <= 0f)
                return clampedTension;
            double daysElapsed = ticksElapsed / (double)TicksPerDay;
            return Clamp01((float)(clampedTension - decayPerDay * daysElapsed));
        }

        /// <summary>
        /// Computes adaptive decay via exact closed-form piecewise analytical integration:
        /// above <paramref name="highTensionThreshold"/> the instantaneous decay rate scales
        /// linearly from <c>baseDecayPerDay</c> up to <c>baseDecayPerDay * maxMultiplier</c>
        /// (<c>dT/dt = -b * [1 + (M - 1) * (T - theta) / max(0.01, 1 - theta)]</c>),
        /// and below <paramref name="highTensionThreshold"/> decays linearly at <c>baseDecayPerDay</c>.
        /// Step-size invariant regardless of tick interval chunking.
        /// </summary>
        public static float ComputeAdaptiveDecay(
            float currentTension,
            float baseDecayPerDay,
            int ticksElapsed,
            float highTensionThreshold = 0.75f,
            float maxMultiplier = 3.0f)
        {
            float clampedTension = Clamp01(currentTension);
            if (ticksElapsed <= 0
                || float.IsNaN(baseDecayPerDay)
                || float.IsInfinity(baseDecayPerDay)
                || baseDecayPerDay <= 0f)
            {
                return clampedTension;
            }

            double t = ticksElapsed / (double)TicksPerDay;
            double b = baseDecayPerDay;
            double theta = float.IsNaN(highTensionThreshold) ? 0.75 : Clamp01(highTensionThreshold);
            double m = (float.IsNaN(maxMultiplier) || float.IsInfinity(maxMultiplier) || maxMultiplier <= 1f)
                ? 1.0
                : maxMultiplier;

            if (clampedTension <= theta || m <= 1.0 || theta >= 1.0)
                return Clamp01((float)(clampedTension - b * t));

            double span = Math.Max(0.01, 1.0 - theta);
            double k0 = b;
            double k1 = b * (m - 1.0) / span;
            double u0 = clampedTension - theta;
            double ratio = k0 / k1;
            double tCross = Math.Log(1.0 + u0 / ratio) / k1;

            double result;
            if (t <= tCross)
            {
                double u = (u0 + ratio) * Math.Exp(-k1 * t) - ratio;
                result = theta + Math.Max(0.0, u);
            }
            else
            {
                double tRem = t - tCross;
                result = theta - b * tRem;
            }

            return Clamp01((float)result);
        }

        public static float ApplyDelta(float currentTension, float delta)
        {
            if (float.IsNaN(delta)) return Clamp01(currentTension);
            return Clamp01(Clamp01(currentTension) + delta);
        }
    }
}
