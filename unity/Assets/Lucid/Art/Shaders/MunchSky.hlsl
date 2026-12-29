// How the sky of The Scream swings, for the dome and for the strokes that hang before it.
#ifndef LUCID_MUNCH_SKY
#define LUCID_MUNCH_SKY

float4 _MunchCry;        // x: how strongly the sky bends, y: where the bend has got to, z: how red

// How far the bands swing up or down there: the same after a whole turn, so they meet themselves.
float MunchEven(float mu) { return (0.55 + 0.45 * smoothstep(-0.05, 0.25, mu)) * (1 + 0.5 * mu); }

float MunchCalm(float az, float mu)
{
    float t = _ArtTime;
    return 0.060 * sin(3 * az + 0.6 + 2.6 * mu + 0.050 * t) + 0.036 * sin(5 * az - 2.0 + 5.5 * mu - 0.064 * t) + 0.016 * sin(11 * az + 9 * mu + 0.09 * t);
}

float MunchBent(float az, float mu)
{
    return _MunchCry.x * (0.085 * sin(4 * az + 7 * mu - 2.6 * _MunchCry.y) + 0.045 * sin(9 * az - 11 * mu + 3.9 * _MunchCry.y));
}

#endif
