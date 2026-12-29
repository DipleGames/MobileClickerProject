Shader "Custom/UIHitFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
        [HideInInspector] _VeinStage ("Mine Damage Stage", Float) = 0
        [HideInInspector] _SelenePhase ("Health Phase", Float) = 0
        [HideInInspector] _SelenePose ("Pose", Vector) = (0,0,0,0)
        [HideInInspector] _SeleneCast ("Cast", Vector) = (0,0,0,0)
        [HideInInspector] _SeleneFall ("Defeat", Vector) = (0,0,0,0)
        [HideInInspector] _LayerCast ("Layer Cast", Vector) = (0,0,0,0)
        [HideInInspector] _LayerPose ("Layer Pose", Vector) = (0,0,0,0)
        [HideInInspector] _LayerLight ("Layer Light", Vector) = (0,0,0,0)
        [HideInInspector] _LayerAccent ("Layer Accent", Color) = (1,1,1,1)
        [HideInInspector] _LayerTarget ("Layer Target", Vector) = (0.5,0.5,0,0)
        [NoScaleOffset] _EmberSheet ("Spirit Ember (PixelFX)", 2D) = "black" {}
        [NoScaleOffset] _MonsterDetailAtlas ("Monster Detail (PixelFX)", 2D) = "black" {}
        [HideInInspector] _MonsterDetailFrame ("Monster Detail Frame", Float) = 0
        [HideInInspector] _MonsterSrcBlend ("Monster Source Blend", Float) = 5
        [HideInInspector] _EmberBounds ("Burn Sprite UV Bounds", Vector) = (0,0,1,1)
        [HideInInspector] _Ember ("Burn Strength Pulse Ignition Time", Vector) = (0,0,0,0)
        [HideInInspector] _Curse ("Poison Bleed Mark Shock", Vector) = (0,0,0,0)
        [HideInInspector] _Seal ("Freeze Death Active MarkY", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend [_MonsterSrcBlend] OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ SELENE_PORTRAIT VOLKARN_PORTRAIT NEREIA_PORTRAIT ERDANOK_PORTRAIT CHRONOS_PORTRAIT MINE_VEIN MONSTER_DETAIL
            #pragma target 3.0 MINE_VEIN MONSTER_DETAIL
            #include "UnityCG.cginc"
            #if defined(MINE_VEIN)
            #include "MineVein.cginc"
            #elif defined(SELENE_PORTRAIT)
            #include "SeleneMotion.cginc"
            #elif defined(VOLKARN_PORTRAIT) || defined(NEREIA_PORTRAIT) || defined(ERDANOK_PORTRAIT) || defined(CHRONOS_PORTRAIT)
            #define LAYER_RIG
            #include "LayerBossMotion.cginc"
            #endif

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                half3 pulse : TEXCOORD1;
                #if defined(MONSTER_DETAIL)
                half2 detail : TEXCOORD2;
                #endif
            };

            sampler2D _MainTex;
            #if defined(MONSTER_DETAIL)
            sampler2D _MonsterDetailAtlas;
            float _MonsterDetailFrame;
            #endif
            fixed4 _Color;
            float _FlashAmount;
            half4 _Curse;
            half4 _Seal;
            float4 _Ember;
            float4 _EmberBounds;
            #include "SpiritEmber.cginc"

            v2f vert(appdata v)
            {
                v2f o;
                #if defined(LAYER_RIG)
                v.vertex.xy += LayerRigOffset(v.uv);
                #endif
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                #if defined(MONSTER_DETAIL)
                // MonsterDetailMotion encodes the slot and effect type outside the body's 0..1 UVs.
                o.detail = half2(step(1.5, v.uv.x), 0.0h);
                if (o.detail.x > 0.5h)
                {
                    float slot = floor(v.uv.x) - 2.0;
                    float index = fmod(_MonsterDetailFrame + 5.0 * slot, 24.0);
                    // Two UV units per effect. Types 1 and 2 share the same heat tiles.
                    float kind = floor(v.uv.y * 0.5);
                    float columns = kind < 0.5 ? 6.0 : (kind < 2.5 ? 9.0 : 12.0);
                    float size = 576.0 / columns;
                    float startY = kind < 0.5 ? 0.0 : (kind < 2.5 ? 384.0 : 576.0 + (kind - 3.0) * 96.0);
                    float2 cell = float2(fmod(index, columns), floor(index / columns));
                    float2 corner = float2(frac(v.uv.x) * 2.0, v.uv.y - kind * 2.0);
                    float2 pixel = cell * size + float2(0.0, startY) + 0.5 + corner * (size - 1.0);
                    o.uv = float2(pixel.x / 576.0, 1.0 - pixel.y / 960.0);
                    o.detail.y = kind == 1.0 ? 0.62h : (kind == 2.0 ? 1.45h : 0.0h);
                }
                #endif
                // Generate the slow pulse, heartbeat and short electric flicker per vertex.
                o.pulse = 0.5h + 0.5h * sin(_Time.y * float3(5.0, 8.0, 31.0));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                #if defined(MONSTER_DETAIL)
                UNITY_BRANCH
                if (i.detail.x > 0.5h)
                {
                    half4 fx = tex2Dlod(_MonsterDetailAtlas, float4(i.uv, 0, 0)) * i.color;
                    fx.rgb = lerp(fx.rgb, half3(0.32h, 0.77h, 1.0h), _Seal.x * 0.75h);
                    fx.rgb = lerp(fx.rgb, half3(1, 1, 1), _FlashAmount);
                    // Premultiplied detail and additive heat share the body's draw call.
                    fx.rgb *= fx.a * (i.detail.y > 0.0h ? i.detail.y : 1.0h);
                    fx.a *= 1.0h - step(0.1h, i.detail.y);
                    return fx;
                }
                #endif
                #if defined(SELENE_PORTRAIT)
                float2 sampleUV = SelenePortraitUV(i.uv);
                fixed4 col = tex2D(_MainTex, sampleUV) * i.color;
                ShadeSelene(col, sampleUV);
                #else
                fixed4 col = tex2D(_MainTex, i.uv) * i.color;
                #if defined(MINE_VEIN)
                ShadeMineVein(col, i.uv);
                #elif defined(LAYER_RIG)
                ShadeLayerBoss(col, i.uv);
                #endif
                #endif

                UNITY_BRANCH
                if (_Ember.x > 0.0)
                {
                    #if defined(SELENE_PORTRAIT)
                    ShadeSpiritEmber(col, sampleUV, i.color.a);
                    #else
                    ShadeSpiritEmber(col, i.uv, i.color.a);
                    #endif
                }

                // Keep the transparent padding and any chipped edges clear of curse effects.
                UNITY_BRANCH
                if (_Seal.z > 0.5h && col.a > 0.01h)
                {
                    half2 uv = floor(i.uv * 160.0h) / 160.0h;
                    half2 d = uv - half2(0.5h, 0.49h);
                    half light = dot(col.rgb, half3(0.28h, 0.58h, 0.14h));
                    half poison = _Curse.x * (0.33h + 0.19h * i.pulse.x) * saturate(1.4h - 1.6h * uv.y);
                    col.rgb = lerp(col.rgb, half3(0.32h, 0.93h, 0.08h) * (0.24h + light), poison);
                    half shadow = _Seal.y * (0.20h + 0.54h * saturate(dot(d,d) * 5.0h + i.pulse.x * 0.24h));
                    col.rgb = lerp(col.rgb, half3(0.52h, 0.15h, 0.78h) * (0.16h + light), shadow);
                    half frost = _Seal.x * saturate(0.83h - d.y * 0.55h);
                    col.rgb = lerp(col.rgb, half3(0.26h, 0.78h, 1.0h) * (0.19h + light * 1.21h), frost);

                    UNITY_BRANCH
                    if (_Curse.y > 0.5h)
                    {
                        // Three local cuts, tapered to different lengths across the torso.
                        half y = d.y + 0.065h;
                        half x = d.x - y * 0.68h + y * y * 0.51h;
                        half outer = min(abs(x + 0.067h) + abs(y - 0.035h) * 0.1h,
                                         abs(x - 0.073h) + abs(y + 0.038h) * 0.13h);
                        half wound = saturate(1.64h - 90.0h * min(outer, abs(x) + abs(y) * 0.068h));
                        half blood = 0.09h + wound * (0.61h + 0.28h * i.pulse.y);
                        col.rgb = lerp(col.rgb, half3(0.86h, 0.045h, 0.09h) * (0.53h + light), blood);
                    }
                    UNITY_BRANCH
                    if (_Curse.w > 0.5h)
                    {
                        // Narrow discharges alternate between shoulders, tapering out at the feet.
                        half bend = abs(frac(uv.y * 7.3h) - 0.5h) * 0.18h + abs(frac(uv.y * 17.7h) - 0.5h) * 0.064h;
                        half path = d.x - d.y * 0.38h + bend;
                        half bolt = min(abs(path - 0.18h), abs(path + 0.083h + d.y * 0.81h));
                        half pulse = saturate((i.pulse.z - 0.43h) * 1.75h);
                        col.rgb += half3(0.51h, 0.29h, 0.95h) * (0.055h + saturate(1.25h - 90.0h * bolt - abs(d.y) * 2.1h) * pulse);
                    }
                    UNITY_BRANCH
                    if (_Curse.z > 0.5h)
                    {
                        half2 q = abs(uv - half2(0.5h, 0.5h + _Seal.w));
                        half rune = abs(q.x + q.y - 0.09h);
                        half barb = min(q.x,q.y) + abs(max(q.x,q.y) - 0.096h) * 0.24h;
                        half mark = saturate(1.45h - 100.0h * min(rune,barb));
                        col.rgb = lerp(col.rgb, half3(1.0h, 0.26h + 0.38h * i.pulse.y, 0.05h), mark);
                    }
                }
                col.rgb = lerp(col.rgb, fixed3(1, 1, 1), _FlashAmount);

                #if defined(MONSTER_DETAIL)
                col.rgb *= col.a;
                #endif
                return col;
            }
            ENDCG
        }
    }
}
