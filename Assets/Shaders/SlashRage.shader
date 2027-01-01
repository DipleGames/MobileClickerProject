Shader "Custom/SlashRage"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [Toggle(_HERO_TRAIL)] _HeroTrail ("Hero Trail", Float) = 0
        _TrailMask ("Attack 1-4 Mask (RGBA)", 2D) = "black" {}
        [HideInInspector] _TrailChannel ("Trail Channel", Vector) = (0,0,0,0)
        [HideInInspector] _TrailRage ("Trail Rage", Float) = 0
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            // 에디터에서 첫 검기와 첫 분노 잔상에 하늘색 임시 셰이더가 표시되지 않게 한다.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _HERO_TRAIL
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            #ifdef _HERO_TRAIL
            sampler2D _TrailMask; // 공격 1~4의 잔상 알파를 RGBA 순서로 보관한다.
            half4 _TrailChannel; // 이번 공격에 해당하는 채널만 선택한다.
            half _TrailRage; // 검기 발사 시점에 결정한 색상 변화량이다.
            #endif
            float4 _ClipRect;
            int _UIVertexColorAlwaysGammaSpace;

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                half4 weights : TEXCOORD2; // 푸른 백색, 주황, 빨강의 혼합 비율과 원래 알파다.
            };

            /// <summary>용사의 잔상과 검기, 적중 효과에 쓸 색상 혼합 비율을 발사 시점의 분노로 계산한다.</summary>
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, fixed4 color : COLOR)
            {
                v2f o;
                o.position = UnityObjectToClipPos(vertex);
                o.localPosition = vertex.xy;
                o.uv = uv;

                #ifdef _HERO_TRAIL
                half rage = _TrailRage;
                #else
                // 검기와 적중 효과는 Image의 녹색 채널로 같은 발사 시점의 분노 값을 전달한다.
                half green = color.g;
                #ifndef UNITY_COLORSPACE_GAMMA
                if (!_UIVertexColorAlwaysGammaSpace)
                {
                    green = LinearToGammaSpaceExact(green);
                }
                #endif
                half rage = 1.0h - green;
                #endif

                // 게이지 50~100%가 0~1로 전달된다. 70%에 푸른 백색, 80%에 주황에 도달한다.
                o.weights.x = smoothstep(0.0h, 0.4h, rage);
                o.weights.y = smoothstep(0.4h, 0.6h, rage);

                // 85%부터 붉은 기운이 뚜렷하도록 마지막 구간 초반에 빨강을 빠르게 섞는다.
                half orangeRemaining = saturate((1.0h - rage) / 0.4h);
                o.weights.z = 1.0h - orangeRemaining * orangeRemaining * orangeRemaining;
                o.weights.w = color.a;
                return o;
            }

            /// <summary>청색을 분노색으로 바꾸되 용사 원화에서는 해당 공격의 잔상 영역만 바꾼다.</summary>
            half4 frag(v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                #ifdef _HERO_TRAIL
                half coverage = dot(tex2D(_TrailMask, i.uv), _TrailChannel);
                half3 original = c.rgb;
                #endif
                // 흰 섬광과 금색 파편을 보존하고 청색 계열만 바꾼다.
                if (c.b > c.r)
                {
                    // 청백색 원화에서 파란 채널은 날의 윤곽, 빨간 채널은 밝은 심지다.
                    half3 ice = half3(lerp(c.r, c.g, 0.9h), lerp(c.g, c.b, 0.55h), c.b);
                    half3 orange = half3(c.b, lerp(c.r, c.g, 0.7h), lerp(c.r, c.g, 0.14h));
                    half3 red = half3(c.b, lerp(c.r, c.g, 0.035h), lerp(c.r * c.r, c.b, 0.01h));
                    c.rgb = lerp(c.rgb, ice, i.weights.x);
                    c.rgb = lerp(c.rgb, orange, i.weights.y);
                    c.rgb = lerp(c.rgb, red, i.weights.z);
                    #ifdef _HERO_TRAIL
                    c.rgb = lerp(original, c.rgb, coverage);
                    #endif
                }
                c.a *= i.weights.w;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.localPosition, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
