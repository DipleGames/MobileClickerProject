Shader "MobileClicker/LayerBossAtmosphere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mist", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 portrait : TEXCOORD0;
                float3 drift : TEXCOORD1;
                half opacity : TEXCOORD2;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.portrait = float2(v.texcoord.x, 1.0 - v.texcoord.y);
                o.drift = sin(_Time.y * float3(0.29, 0.44, 0.68) + float3(0.0, 2.6, 1.2));
                o.opacity = v.color.a;
                return o;
            }

            // Elliptical areas in the square portrait. The eye line and palm remain in focus.
            half SoftSpot(float2 p, float2 center, float2 radii)
            {
                float2 delta = (p - center) / radii;
                half t = saturate(1.0h - dot(delta, delta));
                return t * t;
            }

            half4 AirLight(float2 p, float drift)
            {
                half face = SoftSpot(p, float2(0.502, 0.334), float2(0.28, 0.36));
                half palm = SoftSpot(p, float2(0.883, 0.465), float2(0.15, 0.18));
                half edge = smoothstep(0.15, 0.46, abs(p.x - 0.50));
                half crown = 1.0h - smoothstep(0.13, 0.34, p.y);
                half depth = saturate(0.31h + 0.38h * edge + 0.24h * crown - 0.26h * face - 0.56h * palm);
                half sun = SoftSpot(p, float2(1.04, 0.33), float2(0.49, 0.56));
                half west = SoftSpot(p, float2(-0.08, 0.57), float2(0.59, 0.5));
                half3 sky = lerp(half3(0.16h,0.092h,0.165h), half3(0.31h,0.12h,0.085h), crown);
                sky += sun * half3(0.72h,0.37h,0.14h) + west * half3(0.31h,0.17h,0.20h);
                float beam = abs(p.y + p.x * 0.59 - 0.89 + 0.018 * drift);
                sky += sun * half3(0.34h, 0.22h, 0.12h) * saturate(1.0 - beam * 21.0);
                depth *= smoothstep(0.0, 0.215, p.y);
                return half4(sky * depth, depth);
            }

            // Each cell carries a single rising point of light with a small pixel core.
            half Motes(float2 p, float drift)
            {
                float2 tile = p * float2(13.0, 10.0);
                tile.y += _Time.y * 0.24;
                float2 id = floor(tile);
                float2 seed = frac(float2(dot(id, float2(0.7549, 0.5698)), dot(id, float2(0.382, 0.618))));
                seed = frac((seed + 3.1) * (seed.yx + 7.7) * 3.17);
                float2 center = 0.22 + 0.56 * seed + float2(drift * (seed.y - 0.5) * 0.28, 0.0);
                float2 d = (frac(tile) - center) * float2(0.8, 1.0);
                float r2 = dot(d,d);
                half hot = step(r2, lerp(0.00019, 0.00078, seed.x));
                half halo = saturate(1.0 - r2 * 110.0);
                half twinkle = saturate(1.4 - 3.0 * abs(frac(seed.y + _Time.y * 0.36) - 0.5));
                return (hot + 0.25h * halo * halo) * twinkle * saturate(seed.x * 2.0 - 0.5);
            }

            // Different wind directions, heights and scales separate the three cloud banks.
            half4 MistBanks(float2 p, float3 drift)
            {
                float2 q = (floor(p * 360.0) + 0.5) / 360.0;
                float side = abs(q.x - 0.57);
                float y = q.y + side * 0.13;
                half4 farBank = tex2D(_MainTex, float2(0.09 + 0.8*q.x + drift.x*0.08,
                    saturate(1.0 - (y - 0.443 + drift.z*0.006) * 2.2)));
                half4 midBank = tex2D(_MainTex, float2(0.81 - 0.63*q.x + drift.y*0.15,
                    saturate(1.0 - (y - 0.535 + drift.x*0.012) * 3.2)));
                half4 nearBank = tex2D(_MainTex, float2(0.12 + 0.76*q.x + drift.z*0.095,
                    saturate(1.0 - (q.y - 0.670 + drift.y*0.017) * 3.75)));

                half star = SoftSpot(p, float2(0.607,0.727), float2(0.145,0.12));
                half light = SoftSpot(p, float2(1.03,0.67), float2(0.43,0.28));
                half valley = smoothstep(0.52,0.87,y);
                half density = saturate(farBank.a*0.32h + midBank.a*0.36h + nearBank.a*0.35h + valley*0.06h);
                half hand = SoftSpot(p, float2(0.881,0.615), float2(0.156,0.127));
                density *= 1.0h - star * 0.73h - hand * 0.34h;

                // The brighter ochre ridges of Veil.png catch light before the shadowed troughs.
                half crest = dot(half3(farBank.r, midBank.r, nearBank.r),
                                 half3(farBank.a, midBank.a, nearBank.a) * half3(0.55h,0.80h,1.1h));
                half3 fog = lerp(half3(0.29h,0.173h,0.33h), half3(0.66h,0.48h,0.48h), midBank.a);
                fog = lerp(fog, half3(0.38h,0.275h,0.48h), nearBank.a);
                fog += crest * half3(0.75h,0.66h,0.58h);
                fog += light * half3(0.52h,0.32h,0.12h) + star * half3(0.38h,0.21h,0.09h);
                fog *= 1.0h - 0.52h * smoothstep(0.787,0.842,p.y);

                half flecks = Motes(q, drift.z) * smoothstep(0.4,0.62,p.y) * (1.0h - smoothstep(0.70,0.84,p.y));
                return half4(fog * density + half3(1.4h,0.83h,0.29h) * flecks, density);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 air = AirLight(i.portrait, i.drift.x);
                UNITY_BRANCH
                if (i.portrait.y > 0.37)
                {
                    half4 mist = MistBanks(i.portrait, i.drift);
                    air = mist + air * (1.0h - mist.a);
                }
                return air * i.opacity;
            }
            ENDCG
        }
    }
}
