using UnityEngine;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// A small piecewise-linear curve, used for the values that were animation curves in the old Unity prefabs.
    /// Keys are (time, value) pairs and must be sorted by time. Evaluating outside the keys clamps to the end values.
    /// </summary>
    public sealed class EffectCurve
    {
        public static readonly EffectCurve One = new EffectCurve(0f, 1f);

        private readonly float[] times;
        private readonly float[] values;

        public EffectCurve(params float[] timeValuePairs)
        {
            int count = timeValuePairs.Length / 2;
            times = new float[count];
            values = new float[count];
            for (int i = 0; i < count; i++)
            {
                times[i] = timeValuePairs[i * 2];
                values[i] = timeValuePairs[i * 2 + 1];
            }
        }

        public float Evaluate(float t)
        {
            if (t <= times[0])
                return values[0];

            int last = times.Length - 1;
            if (t >= times[last])
                return values[last];

            for (int i = 1; i <= last; i++)
            {
                if (t <= times[i])
                {
                    float p = (t - times[i - 1]) / (times[i] - times[i - 1]);
                    return Mathf.Lerp(values[i - 1], values[i], p);
                }
            }
            return values[last];
        }
    }
}
