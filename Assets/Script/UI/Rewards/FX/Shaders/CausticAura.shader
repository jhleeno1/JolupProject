// 물속에서 빛이 일렁이는 코스틱(caustic) 무늬를 UI Image 위에 그리는 셰이더입니다.
// - 두 겹의 코스틱 무늬가 서로 다른 속도/크기로 흐르며 겹쳐 물결 느낌을 냅니다.
// - 가장자리는 부드럽게 사라지고, 경계선 자체도 천천히 출렁입니다.
// - 가산(Additive) 블렌딩이라 어두운 배경 위에서 빛처럼 보입니다.
// - Image.color 의 RGB = 빛 색, A = 전체 세기.
Shader "STS/UI/CausticAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Scale ("Pattern Scale", Float) = 7
        _Speed ("Flow Speed", Float) = 0.45
        _Brightness ("Line Brightness", Float) = 2.4
        _Sharpness ("Line Sharpness", Range(1, 16)) = 11
        _BaseGlow ("Base Glow", Range(0, 1)) = 0.22
        _Sparkle ("Sparkle", Range(0, 3)) = 1.2
        _Warp ("Water Warp", Range(0, 1)) = 0.35
        _EdgeSoftness ("Edge Softness", Range(0.05, 1)) = 0.6
        _EdgeWobble ("Edge Wobble", Range(0, 0.4)) = 0.12
        _Seed ("Seed", Float) = 0
        _Boost ("Boost (runtime)", Float) = 1
        _Open ("Open (runtime, 0~1)", Range(0, 1)) = 0
        _OpenHoleRadius ("Open Hole Radius", Range(0, 1)) = 0.5
        _OpenBrightness ("Open Ring Brightness", Range(0, 2)) = 0.8

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float4 _ClipRect;
            float _Scale;
            float _Speed;
            float _Brightness;
            float _Sharpness;
            float _BaseGlow;
            float _Sparkle;
            float _Warp;
            float _EdgeSoftness;
            float _EdgeWobble;
            float _Seed;
            float _Boost;
            float _Open;
            float _OpenHoleRadius;
            float _OpenBrightness;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // 반복 도메인 워프로 물 코스틱 특유의 밝은 그물무늬를 만듭니다.
            float Caustic(float2 p, float t)
            {
                float2 i = p;
                float c = 1.0;
                const float inten = 0.005;

                [unroll]
                for (int n = 0; n < 5; n++)
                {
                    float tt = t * (1.0 - (3.5 / (float)(n + 1)));
                    i = p + float2(cos(tt - i.x) + sin(tt + i.y), sin(tt - i.y) + cos(tt + i.x));
                    c += 1.0 / length(float2(p.x / (sin(i.x + tt) / inten), p.y / (cos(i.y + tt) / inten)));
                }

                c /= 5.0;
                c = 1.17 - pow(c, 1.4);
                return pow(abs(c), _Sharpness);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv0 = IN.texcoord * 2.0 - 1.0;   // -1 ~ 1 (마스크용)
                float t = _Time.y * _Speed + _Seed;

                // 열림(호버): 무늬를 확대해 빛이 바깥으로 밀려나는 것처럼 보이게 합니다.
                float2 uv = uv0 * lerp(1.0, 0.72, _Open);

                // 물결 굴절: 좌표 자체를 천천히 흔들어 무늬가 유동적으로 휘어지게 합니다.
                float2 warp = float2(
                    sin(uv.y * 3.1 + t * 1.3) + sin(uv.y * 5.7 - t * 0.9) * 0.5,
                    cos(uv.x * 2.7 - t * 1.1) + cos(uv.x * 6.3 + t * 0.7) * 0.5);
                float2 wuv = uv + warp * _Warp * 0.08;

                // 두 겹의 코스틱 (크기/속도/방향이 다름)
                // 코스틱 공식은 좌표 크기에 민감합니다(-250 부근에서 선명한 그물무늬).
                float2 p1 = wuv * _Scale + float2(-250.0 + _Seed * 1.3, -250.0 + _Seed * 0.7);
                float2 p2 = (wuv.yx * float2(-1.0, 1.0)) * (_Scale * 0.62) + float2(-250.0 + _Seed * 0.9, -250.0 - _Seed);
                float c1 = Caustic(p1, t);
                float c2 = Caustic(p2, t * 0.73 + 11.0);
                float caustic = saturate(c1 * 0.75 + c2 * 0.55);

                // 무늬가 겹치는 지점에서 반짝임 (수면 하이라이트)
                float sparkle = pow(saturate(c1 * c2 * 1.6), 2.0) * _Sparkle;

                // 출렁이는 둥근 마스크
                float r = length(uv0);
                float ang = atan2(uv0.y, uv0.x);
                float wobble = 1.0 + _EdgeWobble * (
                    sin(ang * 3.0 + t * 1.7) * 0.5 +
                    sin(ang * 5.0 - t * 1.3) * 0.3 +
                    sin(ang * 2.0 + t * 0.9 + _Seed) * 0.2);
                // 출렁임/확장을 모두 포함한 최대 반경이 사각형 안(반지름 1)에 들어오도록 정규화합니다.
                // (모서리에서 잘려 보이는 문제 방지 — 크기 보정은 컨트롤러가 이미지 크기로 합니다)
                // 빛이 이미지 경계의 88% 안에서 끝나도록 해 사각형에 잘려 보이지 않게 합니다.
                float maxReach = (1.0 + _EdgeWobble) * 1.1 / 0.88;
                float rr = r * maxReach / (wobble * (1.0 + 0.1 * _Open));
                float softness = lerp(_EdgeSoftness, _EdgeSoftness * 0.63, _Open);
                float mask = 1.0 - smoothstep(1.0 - softness, 1.0, rr);
                mask *= mask;

                // 열림: 중심이 비워지며 빛이 고리 모양으로 바깥에 남습니다. (상세 텍스트가 놓일 자리)
                float holeR = _Open * _OpenHoleRadius;
                float hole = smoothstep(holeR - 0.12, holeR + 0.22, rr);
                mask *= lerp(1.0, hole, _Open);

                // 안전장치: 사각형 가장자리 근처는 무조건 0으로 수렴
                float2 edge = abs(uv0);
                mask *= 1.0 - smoothstep(0.93, 0.995, max(edge.x, edge.y));

                // 중심이 살짝 밝게 차오르는 바탕 빛
                float baseGlow = _BaseGlow * (1.0 - smoothstep(0.0, 1.0, rr)) * (0.85 + 0.15 * sin(t * 2.0 + _Seed)) * (1.0 - 0.8 * _Open);

                float light = (caustic * _Brightness + sparkle + baseGlow) * _Boost * (1.0 + _OpenBrightness * _Open);

                fixed4 col;
                // 밝은 선일수록 흰색 쪽으로
                col.rgb = lerp(IN.color.rgb, float3(1.0, 1.0, 1.0), saturate(sparkle * 0.6 + caustic * 0.25)) * light;
                col.a = IN.color.a * mask;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
