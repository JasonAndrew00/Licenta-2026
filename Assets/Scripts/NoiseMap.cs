using UnityEngine;
using System.Threading.Tasks;

public enum NoiseType
{
    Standard, // smooth rolling hills
    Ridged    // h=1-|h|
}

public static class NoiseMap
{
    public static float[,] Generate(int width, int height, int seed,
                                    float scale, int octaves,
                                    float persistence, float lacunarity,
                                    NoiseType noiseType = NoiseType.Standard)
    {
        float[,] map = new float[height, width];

        var rng = new System.Random(seed);
        var octaveOffsets = new Vector2[octaves];
        for (int i = 0; i < octaves; i++)
            octaveOffsets[i] = new Vector2(rng.Next(-100000, 100000), rng.Next(-100000, 100000));

        if (scale <= 0f) scale = 0.0001f;

        float halfW = width  * 0.5f;
        float halfH = height * 0.5f;

        // each row tracks its own min/max so the parallel loop never writes shared state;
        // reduced to a global range afterwards
        var rowMax = new float[height];
        var rowMin = new float[height];
        for (int i = 0; i < height; i++) { rowMax[i] = float.MinValue; rowMin[i] = float.MaxValue; }

        bool ridged = noiseType == NoiseType.Ridged;

        Parallel.For(0, height, y =>
        {
            float localMax = float.MinValue;
            float localMin = float.MaxValue;

            for (int x = 0; x < width; x++)
            {
                float amplitude  = 1f;
                float frequency  = 1f;
                float noiseValue = 0f;

                for (int o = 0; o < octaves; o++)
                {
                    float sx  = (x - halfW) / scale * frequency + octaveOffsets[o].x;
                    float sy  = (y - halfH) / scale * frequency + octaveOffsets[o].y;
                    float raw = Mathf.PerlinNoise(sx, sy) * 2f - 1f;

                    if (ridged) raw = 1f - Mathf.Abs(raw);

                    noiseValue += raw * amplitude;
                    amplitude  *= persistence;
                    frequency  *= lacunarity;
                }

                map[y, x] = noiseValue;
                if (noiseValue > localMax) localMax = noiseValue;
                if (noiseValue < localMin) localMin = noiseValue;
            }

            rowMax[y] = localMax;
            rowMin[y] = localMin;
        });

        float maxNoise = float.MinValue, minNoise = float.MaxValue;
        for (int y = 0; y < height; y++)
        {
            if (rowMax[y] > maxNoise) maxNoise = rowMax[y];
            if (rowMin[y] < minNoise) minNoise = rowMin[y];
        }

        float range = maxNoise - minNoise;
        if (range < 1e-6f) range = 1e-6f;

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
                map[y, x] = (map[y, x] - minNoise) / range;
        });

        return map;
    }
}
