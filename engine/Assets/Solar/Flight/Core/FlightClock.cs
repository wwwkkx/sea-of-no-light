namespace Wspace.Flight
{
    /// <summary>
    /// Foreground motion clock for held controls and continuous camera travel.
    /// Feed unscaled seconds once per live frame. Pointer impulses, deterministic
    /// replay, film, benchmark sampling and performance counters bypass this clock.
    /// </summary>
    public sealed class FlightClock
    {
        const float MaxStep = .25f; // Same upper bound as FlightController.Step.
        float previous;
        double remainder;
        bool discardNext;

        /// <summary>
        /// Clear the filter when the time source changes. On resume discard one
        /// positive interval, which may include the time spent in the background.
        /// </summary>
        public void Reset(bool resuming = false)
        {
            previous = 0;
            remainder = 0;
            discardNext = resuming;
        }

        public float Advance(float rawDelta)
        {
            if (rawDelta <= 0 || float.IsNaN(rawDelta) || float.IsInfinity(rawDelta))
            {
                Reset(discardNext);
                return 0;
            }
            if (discardNext)
            {
                discardNext = false;
                return 0;
            }

            float current = rawDelta > MaxStep ? MaxStep : rawDelta;
            // Use two raw samples. Across an uninterrupted run the difference
            // from their elapsed sum is just (first - last) / 2.
            double step = previous == 0 ? current : .5 * ((double)previous + current);
            previous = current;

            // Carry only the float conversion error so repeated uneven steps
            // cannot accumulate a systematic rounding bias over a long flight.
            step += remainder;
            float result = step <= 0 ? 0 : step >= MaxStep ? MaxStep : (float)step;
            remainder = step - result;
            return result;
        }
    }
}
