using System;

/// <summary>
/// Exact unsigned Mulberry32/FNV-1a port of source-snapshot src/core/rng.js.
/// Hash iterates UTF-16 code units, matching JavaScript charCodeAt.
/// </summary>
public sealed class EmberGardenRng
{
    uint state;

    public EmberGardenRng(uint seed) { state = seed == 0 ? 1u : seed; }

    public double Next()
    {
        unchecked
        {
            state += 0x6d2b79f5u;
            uint t = state;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }

    public int Int(int min, int max)
    {
        if (max < min) throw new ArgumentOutOfRangeException(nameof(max));
        return (int)Math.Floor(min + Next() * ((double)max - min + 1));
    }

    public T Pick<T>(T[] list)
    {
        if (list == null || list.Length == 0) throw new ArgumentException("Empty random pool", nameof(list));
        return list[(int)Math.Floor(Next() * list.Length)];
    }

    public static uint HashString(string text)
    {
        if (text == null) throw new ArgumentNullException(nameof(text));
        unchecked
        {
            uint hash = 2166136261u;
            foreach (char codeUnit in text) hash = (hash ^ codeUnit) * 16777619u;
            return hash;
        }
    }
}
