// 공간 가르기: 궤적(스트립/쿼드)의 가운데 선을 기준으로 양쪽 화면을 궤적 방향을 따라 서로 반대로 밀어냅니다.
// _STSGrabTexture 는 SceneGrabHook 이 이펙트 카메라가 반투명을 그리기 직전에 복사해 둔 화면(배경 + 캐릭터)입니다.
#ifndef STS_SPACE_SPLIT_INCLUDED
#define STS_SPACE_SPLIT_INCLUDED

TEXTURE2D(_STSGrabTexture);
SAMPLER(sampler_STSGrabTexture);

float3 STS_SampleGrab(float2 uv)
{
    return SAMPLE_TEXTURE2D_LOD(_STSGrabTexture, sampler_STSGrabTexture, saturate(uv), 0).rgb;
}

// ScreenPos : Screen Position(Default, 0~1)
// UV        : x = 궤적 방향, y = 폭 방향 (0.5 = 갈라지는 선)
// Params    : x = 최대 밀림(화면 높이 비율), y = 폭 가장자리 감쇠 지수, z = 색수차 비율, w = 열리는 데 걸리는 나이(0~1)
// Gap       : rgb = 갈라진 틈 색, w = 틈 두께(폭 대비 0~1)
void SpaceSplit_float(float4 ScreenPos, float2 UV, float4 Params, float4 Gap, float Age, float Taper,
                      out float3 Color, out float Alpha)
{
    float2 suv = ScreenPos.xy;
    float side = UV.y - 0.5;
    float s = side >= 0.0 ? 1.0 : -1.0;
    float a = saturate(abs(side) * 2.0);           // 0 = 갈라지는 선, 1 = 가장자리

    // 궤적 방향(폭 좌표 v 가 일정한 방향)을 픽셀 공간에서 구한 뒤 화면 UV 변화량으로 바꿉니다.
    float2 gv = float2(ddx(UV.y), ddy(UV.y));
    float2 t = float2(-gv.y, gv.x);
    float tl = length(t);
    t = tl > 1e-9 ? t / tl : float2(1.0, 0.0);
    float2 dPerPixel = t.x * ddx(suv) + t.y * ddy(suv);

    float age = saturate(Age);
    float open = smoothstep(0.0, max(Params.w, 1e-3), age) * (1.0 - smoothstep(0.5, 1.0, age));
    float taperU = lerp(1.0, smoothstep(0.0, 0.15, UV.x) * smoothstep(1.0, 0.85, UV.x), Taper);
    float prof = pow(saturate(1.0 - a), max(Params.y, 0.01));

    float pixels = Params.x * _ScreenParams.y * open * taperU * prof;
    float2 offset = s * dPerPixel * pixels;

    float3 col;
    col.r = STS_SampleGrab(suv + offset * (1.0 + Params.z)).r;
    col.g = STS_SampleGrab(suv + offset).g;
    col.b = STS_SampleGrab(suv + offset * (1.0 - Params.z)).b;
    float nearCut = pow(saturate(1.0 - a), 6.0);
    col *= 1.0 + 0.2 * nearCut * open * taperU;    // 갈라진 선 바로 옆만 살짝 밝게

    float gapMask = (1.0 - smoothstep(Gap.w * 0.5, Gap.w, a)) * open * taperU;
    Color = lerp(col, Gap.rgb, gapMask);
    // 가장자리에서는 밀림이 0이 되어 원래 화면과 같아지므로 알파는 1로 덮어 이중상이 생기지 않게 합니다.
    Alpha = saturate(open * 4.0) * saturate(taperU * 3.0);
}

#endif
