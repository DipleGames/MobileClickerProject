// Normalized bone and light positions are measured from the top left of each portrait.
float4 _LayerCast;   // raise, guard, burst, impact afterglow
float4 _LayerPose;   // breath, trailing motion, long and short pendulums
float4 _LayerLight;  // pulse, second hand, recoil, break-up
half4 _LayerAccent;
float4 _LayerTarget;

float JointWeight(float2 p, float2 center, float2 radius)
{
    float2 d = (p - center) / radius;
    return 1.0 - smoothstep(0.25, 1.0, dot(d,d));
}

// Rotate around the joint. Convert from the sprite's downward Y to the canvas's upward Y.
float2 SwingJoint(float2 p, float2 joint, float angle)
{
    float2 r = p - joint;
    float s, c;
    sincos(angle, s, c);
    return (r * (c - 1.0) + float2(-r.y, r.x) * s) * float2(1,-1);
}

float2 LayerRigOffset(float2 uv)
{
    float2 p = float2(uv.x, 1.0 - uv.y);
    float raise = _LayerCast.x;
    float guard = _LayerCast.y;
    float burst = _LayerCast.z;
    float strike = _LayerCast.w;
    float breath = _LayerPose.x;
    float lag = _LayerPose.y;
    float recoil = _LayerLight.z;
    float fall = _LayerLight.w;
    float upper = 1.0 - smoothstep(0.46, 0.93, p.y);
    float2 move = float2(1.8 * lag, 7.0 * breath) * upper;
    #if defined(VOLKARN_PORTRAIT)
        // One rigid shaft, grip and head. The elbow takes the weight.
        float hammer = 1.0 - smoothstep(0.435, 0.52, p.x + smoothstep(0.31,0.42,p.y) * 0.142);
        float reach = JointWeight(p, float2(0.79,0.68), float2(0.31,0.28));
        // The grip, shaft and head travel together. Brace the chest or push the free palm out.
        float angle = lag * 0.019 - recoil * 0.07 + 0.038 * raise + 0.052 * guard;
        float2 lift = SwingJoint(p, float2(0.21,0.58), angle);
        float2 grip = float2(-6.0 * raise + 4.0 * guard, breath * 8.0 + 78.0 * raise);
        grip.y += guard * (32.0 - 52.0 * strike);
        move = lerp(move, lift * 950.0 + grip, hammer);
        move.y -= upper * (1.0 - hammer) * (17.0 * guard + 9.0 * raise);
        move += reach * burst * float2(-49.0, 57.0);
        move += (p - float2(0.79,0.68)) * float2(135.0,-135.0) * reach * burst;
        move += reach * float2(3.0 * lag, 10.0 * lag - 15.0 * recoil);
        move.x += 8.0 * _LayerPose.z * smoothstep(0.64,0.94,p.x) * (1.0 - smoothstep(0.2,0.31,p.y));
        move.y -= 27.0 * recoil * upper;
    #elif defined(NEREIA_PORTRAIT)
        // Lift the forearm about the elbow. The pearl drifts independently above the palm.
        float arm = 1.0 - smoothstep(0.25,0.36,p.x);
        float pearl = 1.0 - smoothstep(0.078, 0.24, length(p - float2(0.188,0.37)));
        move += arm * SwingJoint(p, float2(0.20,0.735), 0.029 * lag) * 990.0;
        // The palm rises first. The pearl clears the hand and settles back after release.
        float palm = arm * (1.0 - smoothstep(0.53,0.80,p.y));
        move.y += palm * (48.0 * raise + 19.0 * guard);
        move.y += pearl * (12.0 + 11.0 * _LayerPose.z + 36.0 * recoil + 64.0 * raise * raise);
        move.x += palm * (44.0 * guard + 16.0 * raise);
        float embrace = JointWeight(p, float2(0.60,0.69), float2(0.31,0.20));
        move += embrace * float2(-39.0 * guard + 51.0 * burst, 49.0 * guard + 24.0 * burst);
        move += pearl * float2(27.0 * burst, -32.0 * burst);
        move.y += 18.0 * upper * burst;
        move += SwingJoint(p, float2(0.884,0.545), _LayerPose.z * 0.041)
            * 990.0 * JointWeight(p, float2(0.63,0.72), float2(0.27,0.18));
        move.x += 11.0 * _LayerPose.w * smoothstep(0.72,0.98,p.x);
        move.y += 6.0 * lag + 54.0 * fall;
    #elif defined(ERDANOK_PORTRAIT)
        // The hoof folds at the knee while the hanging bells swing on their own cords.
        float hoof = 1.0 - smoothstep(0.25,0.39,p.x);
        move += SwingJoint(p, float2(0.25,0.52), lag * 0.075 + recoil * 0.12)
            * 935.0 * hoof * smoothstep(0.49,0.61,p.y);
        float leftBell = JointWeight(p, float2(0.14,0.37), float2(0.128,0.26));
        float rightBell = JointWeight(p, float2(0.80,0.35), float2(0.12,0.25));
        move += SwingJoint(p, float2(0.17,0.19), 0.091 * _LayerPose.z) * 935.0 * leftBell;
        move += SwingJoint(p, float2(0.82,0.15), -0.083 * _LayerPose.w) * 935.0 * rightBell;
        move += SwingJoint(p, float2(0.48,0.42), lag * 0.024 - recoil * 0.13)
            * 935.0 * JointWeight(p, float2(0.38,0.31), float2(0.26,0.27));
        // Lift the antlers with the head. The hanging bells swing outward during purification.
        float crown = (1.0 - smoothstep(0.38,0.65,p.y));
        move.y += crown * (53.0 * raise - 24.0 * guard);
        move += SwingJoint(p, float2(0.48,0.42), 0.115 * raise) * 935.0 * crown;
        move.x += (rightBell - leftBell) * (32.0 * guard - 12.0 * raise);
        float stepLift = hoof * smoothstep(0.44,0.64,p.y);
        move.y += stepLift * burst * (51.0 - 60.0 * strike);
        move += (p - float2(0.61,0.52)) * float2(58.0,-58.0) * burst * upper;
        move.x += 8.0 * lag * smoothstep(0.65,0.95,p.x);
    #elif defined(CHRONOS_PORTRAIT)
        // The wrist turns from the cuff; the throne stays fixed.
        float hand = smoothstep(0.685,0.79,p.x) * (1.0 - smoothstep(0.47,0.68,p.y));
        move += SwingJoint(p, float2(0.857,0.48), 0.043 * lag + 0.17 * recoil) * hand * 1032.0;
        // Raise the signet. Close the wrist for resistance and sweep it back for rewind.
        move += SwingJoint(p, float2(0.857,0.48), -0.18 * raise - 0.27 * guard + 0.22 * burst) * 1032.0 * hand;
        move.y += hand * (5.0 * _LayerPose.z - 21.0 * recoil + 65.0 * raise + 19.0 * burst);
        move.x -= hand * (30.0 * guard + 18.0 * burst);
        float nod = JointWeight(p, float2(0.42,0.27), float2(0.25,0.25));
        move.y -= nod * (24.0 * guard - 17.0 * burst);
        move *= 1.0 - smoothstep(0.57,0.75,p.y);
        move += SwingJoint(p, float2(0.428,0.39), 0.022 * lag)
            * 1032.0 * JointWeight(p, float2(0.425,0.255), float2(0.20,0.24));
    #endif
    move.y -= fall * fall * 108.0;
    return floor(move + 0.5);
}

float LayerGrain(float2 cell)
{
    float3 q = frac(cell.xyx * float3(0.1031,0.11369,0.13787));
    q += dot(q, q.yzx + 19.19);
    return frac((q.x + q.y) * q.z);
}

void ShadeLayerBoss(inout fixed4 col, float2 uv)
{
    float2 p = float2(uv.x, 1.0 - uv.y);
    half pulse = _LayerLight.x;
    float2 d = p - _LayerTarget.xy;
    half core = saturate(1.0 - dot(d,d) * 42.0);
    half gleam = core * pulse;
    #if defined(VOLKARN_PORTRAIT)
        gleam += pulse * col.r * (JointWeight(p,float2(0.244,0.235),float2(0.21,0.095))
            + JointWeight(p,float2(0.578,0.31),float2(0.09,0.03)));
    #elif defined(NEREIA_PORTRAIT)
        gleam += (0.42h + pulse) * JointWeight(p,float2(0.188,0.37),float2(0.098,0.098));
    #elif defined(ERDANOK_PORTRAIT)
        gleam += pulse * JointWeight(p,float2(0.374,0.314),float2(0.074,0.034));
    #else
        // A sharp glint ticks across the rim of the clock and the ring catches the light.
        float2 dial = p - float2(0.414,0.267);
        float ring = saturate(1.0 - abs(dot(dial,dial) - 0.064) * 80.0);
        gleam += col.r * ring * saturate(1.0 - abs(dial.x - (_LayerLight.y - 0.5) * 0.62) * 20.0);
        gleam += pulse * JointWeight(p,float2(0.856,0.32),float2(0.046,0.046));
    #endif
    // Charge the object that moves. Only its owner's branch is compiled into the variant.
    #if defined(VOLKARN_PORTRAIT)
        half focus = JointWeight(p, float2(0.24,0.24), float2(0.25,0.13));
        half release = JointWeight(p, float2(0.76,0.68), float2(0.28,0.22));
    #elif defined(NEREIA_PORTRAIT)
        half focus = JointWeight(p, float2(0.19,0.37), float2(0.115,0.115));
        half release = focus + core;
    #elif defined(ERDANOK_PORTRAIT)
        half focus = (1.0 - smoothstep(0.15,0.35,p.y)) * col.g;
        half release = core;
    #else
        half focus = JointWeight(p, float2(0.85,0.32), float2(0.11,0.11));
        float sweep = _LayerCast.w > 0.0 ? 0.0 : -6.2831853 * _LayerCast.z;
        float2 handDir = float2(sin(sweep), -cos(sweep));
        float handDistance = length(dial - handDir * clamp(dot(dial,handDir),0.10,0.24));
        half release = ring + saturate(1.0 - handDistance * 80.0);
    #endif
    gleam += _LayerCast.x * (2.6h * focus + 0.33h * core);
    gleam += _LayerCast.y * (0.55h * col.r + 1.8h * core);
    gleam += _LayerCast.z * (2.4h * release + 0.24h * col.g);
    gleam += _LayerCast.w * (0.46h + core);
    half flare = _LayerLight.z * (1.0 - smoothstep(0.0,0.29,_LayerLight.w));
    col.rgb += _LayerAccent.rgb * (gleam * 0.33h + flare * (0.15h + 1.8h * core));

    UNITY_BRANCH
    if (_LayerLight.w > 0.0)
    {
        float2 cell = floor(p * 165.0);
        float noise = LayerGrain(cell);
        #if defined(VOLKARN_PORTRAIT)
            float edge = length(d) * 0.89 + noise * 0.29;
        #elif defined(NEREIA_PORTRAIT)
            float edge = (1.0 - p.y) * 0.72 + noise * 0.24 + 0.04 * sin(20.0 * p.x + 9.0 * _LayerLight.w);
        #elif defined(ERDANOK_PORTRAIT)
            float edge = p.x * 0.43 + p.y * 0.29 + noise * 0.25;
        #else
            float edge = floor(length(d) * 15.0) * 0.052 + noise * 0.24;
        #endif
        float remain = edge - _LayerLight.w * 1.12;
        col.rgb = lerp(col.rgb, _LayerAccent.rgb + 0.34h, saturate(1.0 - abs(remain) * 11.0));
        col.a *= saturate(remain * 52.0);
    }
}
