Shader "MobileClicker/LayerGate"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sun", 2D) = "white" {}
        _Open ("Opening", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ GATE_RAYS
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half _Open;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                half pulse : TEXCOORD1;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                o.pulse = 0.5h + 0.5h * sin(_Time.y * 2.4);
                return o;
            }

            // Coordinates follow the 160-pixel sun. The outer crown stays intact.
            half3 Doorway(float2 p, half pulse)
            {
                float x = abs(p.x);
                float y = p.y + 12.0;
                float arch = length(float2(x + 20.0, max(0.0, y - 22.0))) - 38.0;
                half3 stone = half3(0.065h, 0.025h, 0.105h);
                half3 bronze = half3(0.53h, 0.22h, 0.08h);
                half3 gold = half3(1.0h, 0.68h, 0.22h);
                half3 light = half3(1.0h, 0.96h, 0.73h);
                half3 sky = stone + bronze * saturate(1.0 - abs(arch) / 16.0) * 0.52h;

                if (y < 0.0)
                {
                    // Lower treads widen towards the player and catch the light from the threshold.
                    float stair = floor(-y / 4.0);
                    float edge = 19.0 + stair * 3.0 - x;
                    half rim = step(frac(-y / 4.0), 0.25);
                    half beam = saturate((_Open * (18.0 + stair) - x) / 6.0);
                    half3 tread = lerp(bronze, gold, beam) * (0.18h + 0.25h * beam);
                    half3 litEdge = lerp(bronze, light, beam);
                    return edge < 0.0 ? stone : lerp(tread, litEdge, rim) * (1.0 - stair * 0.08);
                }

                if (arch > 0.0)
                {
                    half trim = step(abs(arch - 1.0), 0.85) + step(abs(arch - 6.0), 0.55) * 0.55h;
                    half band = step(abs(arch - 3.5), 4.5) * step(min(abs(y - 22.0), abs(y - 3.0)), 1.0);
                    return sky + gold * (trim + band * 0.7h) * (0.55h + 0.35h * _Open);
                }

                float seam = x - 19.0 * _Open;
                if (seam > 0.0)
                {
                    return sky + gold * saturate(1.5 - seam);
                }

                half shaft = saturate(1.0 - x / 18.0);
                half dawn = saturate(1.0 - y / 48.0);
                half3 glow = lerp(half3(0.76h, 0.19h, 0.055h), gold, dawn);
                glow = lerp(glow, light, saturate(dawn * dawn + shaft * (0.52h + pulse * 0.22h)));
                return glow + light * step(arch, -0.5) * step(x, 1.0) * 0.28h;
            }

            // Small embers rise in staggered columns beside the arch.
            half Embers(float2 p)
            {
                float2 cell = (p - float2(0.0, floor(_Time.y * 8.0))) / 14.0;
                float2 seed = frac(floor(cell) * float2(0.77, 0.43) + floor(cell.yx) * float2(0.38, 0.63));
                float2 delta = abs(frac(cell) - 0.14 - 0.72 * seed);
                return step(max(delta.x, delta.y), 0.055) * saturate(seed.y * 2.0 - 0.35);
            }

            half4 frag(Varyings i) : SV_Target
            {
                #ifdef GATE_RAYS
                half4 rays = tex2D(_MainTex, i.uv + float2(0.0, 0.12));
                float2 d = (i.uv - 0.5) * float2(1.0, 1.42);
                rays.a *= 1.0 - smoothstep(0.018, 0.235, dot(d, d));
                return rays * i.color;
                #else
                half4 sun = tex2D(_MainTex, i.uv);
                float2 p = floor(i.uv * 160.0) - 79.5;
                if (dot(p, p) < 44.0 * 44.0)
                {
                    sun.rgb = Doorway(p, i.pulse);
                }
                half sparks = Embers(p) * _Open;
                sun.rgb = lerp(sun.rgb, half3(1.0h, 0.85h, 0.42h), sparks);
                sun.a = max(sun.a, sparks);
                return sun * i.color;
                #endif
            }
            ENDCG
        }
    }
}
