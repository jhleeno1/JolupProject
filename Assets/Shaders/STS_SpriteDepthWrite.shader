// 유닛 스프라이트용 셰이더: 기존 Sprite-Unlit과 똑같이 그리면서, 불투명한 부분(알파 > _DepthCutoff)의 깊이를 씁니다.
// 깊이를 써 두면 이펙트 카메라의 VFX가 깊이 판정으로 스프라이트 뒤를 지나는 부분만 자연스럽게 가려집니다.
// 스프라이트끼리의 앞뒤는 기존처럼 정렬 순서로 정해지도록 두 패스 모두 ZTest Always를 씁니다.
Shader "STS/Sprite Depth Write"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _DepthCutoff ("Depth Alpha Cutoff", Range(0, 1)) = 0.5

        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        struct Attributes
        {
            COMMON_2D_INPUTS
            half4 color : COLOR;
            UNITY_SKINNED_VERTEX_INPUTS
        };

        struct Varyings
        {
            COMMON_2D_OUTPUTS
            half4 color : COLOR;
        };

        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _DepthCutoff;
        CBUFFER_END

        Varyings SpriteVertex(Attributes input)
        {
            UNITY_SKINNED_VERTEX_COMPUTE(input);
            SetUpSpriteInstanceProperties();
            input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

            Varyings o = CommonUnlitVertex(input);
            o.color = input.color * _Color * unity_SpriteColor;
            return o;
        }
        ENDHLSL

        // 1) 색: 기존 Sprite-Unlit-Default와 동일
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex SpriteVertex
            #pragma fragment ColorFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            half4 ColorFragment(Varyings input) : SV_Target
            {
                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }

        // 2) 깊이만: 불투명한 픽셀만 깊이를 씀 (색은 그리지 않음)
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite On
            ZTest Always

            HLSLPROGRAM
            #pragma vertex SpriteVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            half4 DepthFragment(Varyings input) : SV_Target
            {
                half4 c = CommonUnlitFragment(input, input.color);
                clip(c.a - _DepthCutoff);
                return 0;
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
