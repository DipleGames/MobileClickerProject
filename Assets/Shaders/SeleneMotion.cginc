// Pixel coordinates use the 1254px square Selene portrait, measured from its top left.
half _SelenePhase;    // 0: intact, 1: awakened, 2: eclipse, 3: broken seal
float4 _SelenePose;    // breath, trailing hair, floating hand, closed eyelids
float4 _SeleneCast;    // palm lift, bowed head, lightning charge, gaze release
float4 _SeleneFall;    // bowed head, exposed core, disintegration, sinking

// Keep the crown, face and neck together. The long curls and the hand lag behind the shoulders.
float2 SelenePortraitUV(float2 uv)
{
    float2 p = float2(uv.x, 1.0 - uv.y);
    float2 d = p - float2(0.49, 0.36);
    float head = 1.0 - smoothstep(0.17, 0.34, length(d * float2(1.15, 1.0)));
    float hand = 1.0 - smoothstep(0.108, 0.209, length((p - float2(0.884, 0.541)) * float2(1.03, 0.72)));
    float shoulders = smoothstep(0.38, 0.62, p.y) * (1.0 - smoothstep(0.62, 0.81, p.y));
    float locks = smoothstep(0.14, 0.29, abs(d.x)) * smoothstep(0.24, 0.50, p.y) * (1.0 - hand);
    float2 motion = float2(0.0, -_SelenePose.x * (7.0 * head + 9.0 * shoulders));
    motion += hand * float2(_SelenePose.y * 4.0, -_SelenePose.z * 15.0);
    motion += locks * float2(18.0 * _SelenePose.y + (p.y - 0.54) * 36.0 * _SelenePose.z, -11.0 * _SelenePose.z);
    // Short arcs of the two dangling earrings.
    float chain = 1.0 - smoothstep(0.007, 0.028, min(abs(p.x - 0.442), abs(p.x - 0.641)));
    motion.x += chain * smoothstep(0.454, 0.56, p.y) * (1.0 - smoothstep(0.57, 0.618, p.y)) * _SelenePose.z * 6.0;
    motion += head * _SeleneFall.x * float2(-20.0 - 104.0 * d.y, 50.0 + 104.0 * d.x);
    motion.y += _SeleneFall.w * (61.0 + 64.0 * hand);
    motion *= saturate(min(min(p.x, 1.0 - p.x), min(p.y, 1.0 - p.y)) * 22.0);
    // Lift the orb and fingers together. Ease the raised wrist into the anchored cuff.
    UNITY_BRANCH
    if (_SeleneCast.x > 0.0 && p.x > 0.65)
    {
        float arm = smoothstep(0.65, 0.786, p.x) * smoothstep(0.10, 0.30, p.y);
        float wrist = 1.0 - smoothstep(0.56, 0.94, p.y);
        float angle = (p.x - 0.84) * 68.0;
        motion.y -= _SeleneCast.x * arm * wrist * (122.0 + angle);
        motion.x += _SeleneCast.x * arm * wrist * (p.y - 0.52) * 65.0;
    }
    UNITY_BRANCH
    if (_SeleneCast.y > 0.0)
    {
        // Lower the chin into shadow, then throw the curls out as the eyes open.
        float bow = _SeleneCast.y;
        float release = _SeleneCast.w;
        motion += head * bow * float2(-21.0 - 98.0 * d.y, 61.0 + 105.0 * d.x);
        motion += locks * float2(d.x * (114.0 * release - 36.0 * bow), 20.0 * bow - 58.0 * release);
        motion.y += shoulders * (13.0 * bow - 20.0 * release);
    }
    return uv - floor(motion + 0.5) * float2(1.0, -1.0) / 1254.0;
}

// Lower the dark lashes over each tilted eye, keeping the brow and outside corners fixed.
void CloseSeleneEye(inout fixed3 rgb, float2 eye, float slope, float width, float amount)
{
    float x = eye.x / width;
    float y = eye.y + slope * eye.x;
    float arch = saturate(1.0 - x * x);
    float lid = (amount * 26.0 - 18.0) * arch;
    float mask = saturate((1.0 - abs(x)) * 9.0) * saturate((y + 21.0 * arch + 3.0) * 0.5);
    half3 skin = lerp(half3(0.32,0.15,0.22), half3(0.61,0.34,0.40), saturate((y + 22.0) * 0.036));
    half3 lash = lerp(skin, half3(0.072,0.025,0.083), step(lid - 5.0 * arch, y));
    rgb = lerp(rgb, lash, mask * step(y, lid + 3.0) * saturate(amount * 4.0));
}

// Stable irregular clusters keep the dissolve from forming diagonal bands.
float SeleneNoise(float2 cell)
{
    float3 seed = frac(cell.xyx * float3(0.1031, 0.11369, 0.13787));
    seed += dot(seed, seed.yzx + 19.19);
    return frac((seed.x + seed.y) * seed.z);
}

// Work in the portrait's own pixel grid so the light follows the animated face.
half SeleneEyeLight(float2 delta, float slope)
{
    float2 d = abs(float2(delta.x, delta.y + delta.x * slope));
    float glint = saturate(1.2 - d.x / 108.0 - d.y / 5.0);
    float glow = saturate(1.0 - dot(d, d * float2(0.00015, 0.00078)));
    return glint * 1.6 + glow * glow;
}

// Gold trim turns to hot iron. Breaks interrupt the bright rim without touching the hair.
half3 SeleneEclipse(half3 rgb, float2 p)
{
    float2 ring = p - float2(651.0, 448.0);
    float radius = length(ring);
    if (p.y < 464.0 && radius > 290.0 && radius < 456.0)
    {
        half gold = saturate((rgb.r - rgb.b) * 5.0h) + step(0.89h, min(rgb.g, rgb.r));
        half rim = saturate(gold) * smoothstep(330.0, 365.0, radius);
        half3 metal = half3(rgb.r, rgb.g * rgb.g * 0.29h, rgb.b * 0.19h);
        rgb = lerp(rgb, metal, rim);

        // Two crooked seams on each side of the crown, with dark gaps in the metal.
        float depth = radius - 375.0;
        float bend = 16.0 * abs(frac(depth / 43.0) - 0.5) + 11.0 * step(12.0, depth);
        float side = abs(ring.x);
        float path = min(abs(side + ring.y * 0.5 - 115.0 + bend),
                         abs(side * 0.38 + ring.y + 34.0 - bend));
        half crack = saturate(1.0 - abs(depth) / 85.0) * saturate(1.0 - path / 9.0);
        rgb += half3(1.0h, 0.19h, 0.02h) * crack;
        rgb = lerp(rgb, half3(0.06h, 0.015h, 0.09h), rim * step(path, 4.0));
    }

    // The eclipse in her palm keeps a narrow incandescent crescent.
    float orb = length(p - float2(1106.0, 584.0));
    if (orb < 108.0)
    {
        half3 red = half3(rgb.r, rgb.g * 0.12h, rgb.b * 0.26h);
        red *= 0.19h + 0.81h * smoothstep(54.0, 73.0, orb);
        red += half3(1.0h, 0.19h, 0.035h) * saturate(1.0 - abs(orb - 76.0) / 9.0);
        rgb = lerp(rgb, red, 1.0 - smoothstep(90.0, 108.0, orb));
    }
    return rgb;
}

// Fissures follow the collar above the star, remaining visible above the mist.
half3 SeleneBrokenSeal(half3 rgb, float2 p)
{
    float2 d = p - float2(761.0, 918.0);
    float distanceToStar = length(d);
    half light = saturate(1.0 - distanceToStar / 170.0);
    float glint = min(abs(d.x), abs(d.y + 0.12 * d.x));
    half flare = saturate(1.0 - glint / 8.0 - distanceToStar / 186.0);
    rgb += half3(1.0h, 0.46h, 0.08h) * light * light * 1.8h + half3(1.0h, 0.96h, 0.66h) * flare;

    float rise = -d.y;
    if (rise > 0.0 && rise < 232.0)
    {
        float seam = d.x + 0.21 * rise + 28.0 * (abs(frac(rise / 78.0) - 0.5) - 0.5);
        float fork = abs(seam) - max(0.0, rise - 56.0) * 1.14;
        float gap = min(abs(seam), abs(fork));
        half taper = 1.0 - smoothstep(134.0, 232.0, rise);
        half heat = saturate(1.0 - gap / 16.0) * taper;
        rgb += half3(1.0h, 0.24h, 0.035h) * heat;
        rgb = lerp(rgb, half3(1.0h, 1.0h, 0.82h), step(gap, 3.6 * taper));
    }
    return rgb;
}

half3 SeleneHealthColors(half3 rgb, float2 p)
{
    p = floor(p / 3.0) * 3.0 + 1.5;
    if (p.y > 275.0 && p.y < 490.0 && p.x > 410.0 && p.x < 815.0)
    {
        half eyes = max(SeleneEyeLight(p - float2(547.0, 432.0), 0.40),
                        SeleneEyeLight(p - float2(679.0, 384.0), 0.20));
        half jewel = saturate(1.0 - length(p - float2(587.0, 334.0)) / 46.0);
        half3 fire = _SelenePhase >= 2.0h ? half3(1.0h, 0.19h, 0.025h) : half3(1.0h, 0.63h, 0.10h);
        rgb += fire * (eyes * (1.0h - _SelenePose.w) + jewel * jewel * 1.85h);
    }
    UNITY_BRANCH
    if (_SelenePhase >= 2.0h && (p.y < 464.0 || p.x > 995.0))
    {
        rgb = SeleneEclipse(rgb, p);
    }
    UNITY_BRANCH
    if (_SelenePhase >= 3.0h && p.y > 680.0 && p.x > 506.0 && p.x < 1008.0)
    {
        rgb = SeleneBrokenSeal(rgb, p);
    }
    return rgb;
}

// Keep the palm light and the gaze attached to the animated portrait.
void ShadeSeleneCast(inout fixed4 col, float2 p)
{
    float2 pixel = floor(p / 3.0) * 3.0 + 1.5;
    if (_SeleneCast.x > 0.0 && pixel.x > 905.0)
    {
        float2 orb = pixel - float2(1106.0, 584.0);
        float r = length(orb);
        float rim = saturate(1.0 - abs(r - 78.0) / 44.0);
        float ray = saturate(1.0 - abs(orb.y + orb.x * 0.12) / 7.0 - r / 185.0);
        half3 light = lerp(half3(0.70,0.91,1.0), half3(0.36,0.44,1.0), _SeleneCast.z);
        col.rgb += light * _SeleneCast.x * (0.68 * rim + 2.0 * ray + saturate(1.0 - r / 100.0));
    }
    if (_SeleneCast.y > 0.0)
    {
        // Eclipse the crown while the forehead jewel gathers light.
        half charge = _SeleneCast.y;
        half flash = _SeleneCast.w;
        half shade = charge * (1.0h - 0.48h * flash);
        col.rgb *= lerp(half3(1.0,1.0,1.0), half3(0.52,0.39,0.68), shade);

        if (pixel.y > 180.0 && pixel.y < 545.0 && pixel.x > 180.0 && pixel.x < 1050.0)
        {
            float2 gem = pixel - float2(587.0, 334.0);
            float r = length(gem);
            float halo = saturate(1.0 - r / 102.0);
            float crossRay = saturate(1.0 - min(abs(gem.x), abs(gem.y)) / 7.0 - r / 124.0);
            col.rgb += half3(0.93,0.29,0.72) * (halo * halo + crossRay) * charge * charge;

            if (flash > 0.0)
            {
                // The streaks taper out from the outer corners, leaving the bridge of the nose dark.
                bool leftEye = pixel.x < 605.0;
                float2 eye = pixel - (leftEye ? float2(547.0, 432.0) : float2(679.0, 384.0));
                float outward = leftEye ? -eye.x : eye.x;
                float iris = SeleneEyeLight(eye, leftEye ? 0.40 : 0.20);
                float ray = saturate(1.0 - abs(eye.y + eye.x * 0.14) / 5.0 - abs(eye.x) / 200.0);
                ray *= smoothstep(-19.0, 12.0, outward);
                col.rgb += half3(1.0,0.12,0.54) * (iris * 0.76 + ray * 1.35) * flash;
                col.rgb += half3(1.0,0.84,0.62) * saturate(iris - 1.05) * flash;
            }
        }
    }
}

// Return to the original palette as the star ignites during the finishing shot.
void ShadeSelene(inout fixed4 col, float2 uv)
{
    float2 p = float2(uv.x, 1.0 - uv.y) * 1254.0;
    UNITY_BRANCH
    if (_SelenePhase > 0.0h && col.a > 0.01h && _SeleneFall.x < 1.0)
    {
        col.rgb = lerp(SeleneHealthColors(col.rgb, p), col.rgb, _SeleneFall.x);
    }
    UNITY_BRANCH
    if (_SelenePose.w > 0.0 && p.y > 345.0 && p.y < 464.0)
    {
        CloseSeleneEye(col.rgb, p - float2(547.0, 432.0), 0.40, 34.0, _SelenePose.w);
        CloseSeleneEye(col.rgb, p - float2(679.0, 384.0), 0.20, 49.0, _SelenePose.w);
    }
    UNITY_BRANCH
    if (_SeleneCast.x + _SeleneCast.y > 0.0)
    {
        ShadeSeleneCast(col, p);
    }
    UNITY_BRANCH
    if (_SeleneFall.y > 0.0 || _SeleneFall.z > 0.0)
    {
        float2 d = (p - float2(761.0, 918.0)) / 1254.0;
        float dist = length(d);
        float2 ray = abs(d);
        float star = saturate(1.0 - min(ray.x, ray.y) * 245.0 - dist * 1.95);
        float bloom = saturate(1.0 - dist * 3.5);
        col.rgb += half3(1.0, 0.72, 0.28) * (star + bloom * bloom) * _SeleneFall.y * 2.4;
        float2 cell = floor(p / 6.0);
        float noise = SeleneNoise(cell) + SeleneNoise(floor(cell * 0.25));
        float edge = dist + noise * 0.069 - _SeleneFall.z * 1.27;
        half rim = saturate(1.0 - abs(edge) * 11.0);
        col.rgb = lerp(col.rgb, lerp(half3(1.0,0.36,0.015),half3(1.0,1.0,0.79),rim),saturate(rim * 2.0));
        col.a *= step(0.0, edge);

        // Gold flecks drift up from the receding edge, then fade into the night sky.
        float2 wind = float2(52.0, 294.0) * _SeleneFall.z;
        float2 drift = floor((p + wind) / 5.0);
        float spark = SeleneNoise(drift);
        float trail = saturate(-edge * 8.0) * saturate(1.0 + edge * 2.7);
        float ember = step(0.981, spark) * trail * saturate((1.0 - _SeleneFall.z) * 6.0);
        col.rgb = lerp(col.rgb, half3(1.0, 0.76, 0.29), step(0.01, ember));
        col.a = max(col.a, ember);
    }
}
