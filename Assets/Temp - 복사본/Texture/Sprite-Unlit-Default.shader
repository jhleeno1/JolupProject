Shader "Universal Render Pipeline/2D/Sprite-Opaque-Cutout"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _ZWrite("ZWrite", Float) = 1
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5  // ⬅️ 외곽선 선명도를 조절하는 옵션 추가

        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        // ⬅️ Queue를 AlphaTest(불투명과 함께 렌더링)로 변경
        Tags {"Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" }

        // ⬅️ Blend를 끕니다 (Opaque처럼 동작하게 함)
        Blend Off 
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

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
          
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Cutoff; // ⬅️ 변수 선언
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 color = CommonUnlitFragment(input, input.color);
                
                // ⬅️ 핵심 로직: 알파값이 Cutoff보다 낮으면 픽셀을 아예 그리지 않음 (Opaque 효과)
                clip(color.a - _Cutoff); 
                
                return color;
            }
            ENDHLSL
        }
    }
}