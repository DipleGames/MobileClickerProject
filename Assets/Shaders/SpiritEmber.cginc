#ifndef SPIRIT_EMBER_INCLUDED
#define SPIRIT_EMBER_INCLUDED

sampler2D _EmberSheet; // PixelFX로 그린 128px 불티 16프레임이다.

/// <summary>전투 시간에 맞춰 위에서 아래로 배치한 4×4 시트에서 해당 프레임을 읽는다.</summary>
half4 SampleEmberFrame(float2 uv)
{
    float frame = floor(_Ember.w * 20.0 + 0.5);
    float2 cell = float2(frac(frame * 0.25) * 4.0, 3.0 - floor(frac(frame / 16.0) * 4.0));
    float2 frameUV = clamp(uv, 0.5 / 128.0, 127.5 / 128.0);
    return tex2D(_EmberSheet, (cell + frameUV) * 0.25);
}

/// <summary>원화 색을 유지하면서 중첩에 맞춰 떠오르는 작은 불티만 합성한다.</summary>
void ShadeSpiritEmber(inout fixed4 col, float2 uv, half opacity)
{
    // 보스의 후경과 광맥의 파손부는 기존 투명도를 유지한다.
    #if defined(SELENE_PORTRAIT) || defined(LAYER_RIG) || defined(MINE_VEIN)
    if (col.a < 0.01h)
    {
        return;
    }
    #endif

    half4 spark = SampleEmberFrame(uv);
    half visibility = saturate((spark.a + 0.52h * _Ember.x - 0.85h) * 4.0h);
    half intensity = visibility * (0.80h + 0.06h * _Ember.y + 0.14h * _Ember.z);
    #if !defined(SELENE_PORTRAIT) && !defined(LAYER_RIG) && !defined(MINE_VEIN)
    if (col.a < 0.01h)
    {
        float margin = min(min(uv.x - _EmberBounds.x, _EmberBounds.z - uv.x), _EmberBounds.w - uv.y);
        col.a = intensity * smoothstep(0.0, 0.05, margin) * opacity;
        col.rgb = spark.rgb;
        return;
    }
    #endif
    col.rgb = lerp(col.rgb, spark.rgb, intensity);
}
#endif
