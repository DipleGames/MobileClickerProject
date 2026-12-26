#ifndef MINE_VEIN_INCLUDED
#define MINE_VEIN_INCLUDED

float _VeinStage;

// 세 결정의 꼭대기가 깨지는 높이를 원화의 왼쪽 위 기준 픽셀로 계산한다.
float VeinCutHeight(float x, float stage)
{
    float center = 83.0;
    float left = 184.0;
    float right = 76.0;
    if (stage >= 3.0)
    {
        center = 113.0;
        left = 203.0;
        right = 169.0;
    }
    if (stage >= 4.0)
    {
        center = 144.0;
        left = 223.0;
        right = 215.0;
    }

    // 사선 단면에 V자 홈과 비대칭 모서리를 남긴다.
    float crest = center + abs(x - 165.0) * 0.53
        + max(0.0, 23.0 - abs(x - 143.0) * 1.62)
        + max(0.0, 12.0 - abs(x - 183.0) * 1.1);
    float west = left + abs(x - 66.0) * 0.47 + max(0.0, 12.0 - abs(x - 78.0));
    float east = right + abs(x - 214.0) * 0.62 + max(0.0, 18.0 - abs(x - 206.0));
    float height = min(crest + max(0.0, abs(x - 153.0) - 34.0) * 4.0, min(west, east));
    if (stage >= 5.0)
    {
        height = 237.0 + abs(frac(x / 36.0) - 0.5) * 25.0 + abs(x - 155.0) * 0.035;
    }
    return height;
}

// 원화의 중심 문양과 기존 균열을 따라 꺾이는 주 균열 및 두 갈래의 거리다.
float VeinFissure(float2 p, float stage)
{
    float x = 143.0 + 12.0 * saturate((p.y - 116.0) / 29.0)
        - 14.0 * saturate((p.y - 145.0) / 13.0)
        + 13.0 * saturate((p.y - 158.0) / 17.0)
        - 24.0 * saturate((p.y - 175.0) / 24.0)
        + 14.0 * saturate((p.y - 199.0) / 12.0)
        - 23.0 * saturate((p.y - 211.0) / 29.0);
    float spine = abs(p.x - x) + max(0.0, abs(p.y - 166.0) - 31.0 - 14.0 * stage) * 0.45;
    float y = 176.0 - 8.0 * saturate((p.x - 154.0) / 17.0)
        + 17.0 * saturate((p.x - 171.0) / 20.0)
        - 10.0 * saturate((p.x - 191.0) / 28.0);
    float arm = abs(p.y - y) + max(0.0, abs(p.x - 177.0) - 17.0 - stage * 6.0);
    float fork = abs(p.y - 200.0 + abs(p.x - 109.0) * 0.47 - max(0.0, p.x - 109.0) * 0.47)
        + max(0.0, abs(p.x - 110.0) - stage * 8.0);
    return min(spine, min(arm + 0.8, fork + 1.3));
}

// 투명 여백은 그대로 두고 남은 단면에 밝은 테두리와 짙은 벽면을 그린다.
void ShadeMineVein(inout fixed4 col, float2 uv)
{
    float stage = _VeinStage;
    if (stage < 1.0 || col.a < 0.01)
    {
        return;
    }

    float2 p = floor(float2(uv.x, 1.0 - uv.y) * 300.0);
    if (stage >= 2.0)
    {
        float edge = p.y - VeinCutHeight(p.x, stage);
        if (edge < 0.0)
        {
            col.a = 0.0;
            return;
        }
        float bevel = 6.0 + abs(frac(p.x / 27.0) - 0.5) * 17.0;
        if (edge < bevel)
        {
            col.rgb = edge < 2.0 ? half3(0.78, 1.0, 1.0)
                : edge < bevel * 0.65 ? half3(0.08, 0.75, 0.96) : half3(0.04, 0.19, 0.48);
        }
    }

    if (stage < 5.0)
    {
        float d = VeinFissure(p, stage);
        float width = 1.0 + stage * 1.15;
        if (d < width + 1.5)
        {
            col.rgb = d < width ? half3(0.04, 0.035, 0.19) : half3(0.60, 1.0, 1.0);
            if (stage >= 3.0 && d < width * 0.39)
            {
                col.rgb = half3(1.0, 0.85, 0.42);
            }
        }
    }
}
#endif
