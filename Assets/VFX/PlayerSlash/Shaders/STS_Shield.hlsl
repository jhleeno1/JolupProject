// 가드 보호막: 반투명 굴절 + 육각 무늬 + 출렁이는 테두리 + 바깥으로 퍼지는 물결
// _STSGrabTexture 는 SceneGrabHook 이 복사해 둔 이펙트 직전 화면입니다.
#ifndef STS_SHIELD_INCLUDED
#define STS_SHIELD_INCLUDED

TEXTURE2D(_STSGrabTexture);
SAMPLER(sampler_STSGrabTexture);

// UV     : 쿼드 UV (가운데 0.5)
// Tint   : rgb = 보호막 색(HDR), w = 발광 세기
// Params : x = 출렁임 세기, y = 물결 촘촘함, z = 굴절(픽셀), w = 육각 무늬 크기
void Shield_float(float4 ScreenPos, float2 UV, float4 Tint, float4 Params, float Age, float Seed,
                  out float3 Color, out float Alpha)
{
    float2 p = UV * 2.0 - 1.0;
    float r = length(p);
    float ang = atan2(p.y, p.x);
    float age = saturate(Age);

    // 테두리가 크게 출렁이다가 잦아듦
    float decay = exp(-age * 3.5);
    float wob = Params.x * decay * (0.6 * sin(ang * 3.0 + age * 42.0 + Seed * 6.28)
                                  + 0.4 * sin(ang * 5.0 - age * 57.0 + Seed * 3.1));
    float rr = r * (1.0 + wob);

    float inside = 1.0 - smoothstep(0.9, 1.0, rr);
    float rim = smoothstep(0.45, 0.96, rr) * inside;
    float edge = pow(saturate(1.0 - abs(rr - 0.94) / 0.06), 2.0);

    // 가운데서 바깥으로 퍼지는 물결
    float wave = pow(saturate(sin(rr * Params.y - age * 30.0) * 0.5 + 0.5), 8.0) * exp(-age * 2.2);

    // 육각 무늬 (출렁임에 같이 일그러짐)
    float2 h = p * (1.0 + wob) * Params.w;
    const float2 s = float2(1.0, 1.7320508);
    float4 hc = floor(float4(h, h - float2(0.5, 1.0)) / s.xyxy) + 0.5;
    float4 hx = float4(h - hc.xy * s, h - (hc.zw + 0.5) * s);
    float2 g = dot(hx.xy, hx.xy) < dot(hx.zw, hx.zw) ? hx.xy : hx.zw;
    float2 q = abs(g);
    float hd = max(dot(q, s * 0.5), q.x);
    float hexLine = smoothstep(0.41, 0.49, hd);

    float fade = smoothstep(0.0, 0.05, age) * (1.0 - smoothstep(0.65, 1.0, age));

    // 굴절: 테두리와 물결에서 배경이 휘어 보이도록
    float2 dir = r > 1e-4 ? p / r : float2(0.0, 0.0);
    float bend = (rim * 0.9 + wave * 0.7 + wob * 2.0) * fade;
    float2 offset = dir * bend * Params.z / _ScreenParams.xy;
    float3 bg = SAMPLE_TEXTURE2D_LOD(_STSGrabTexture, sampler_STSGrabTexture, saturate(ScreenPos.xy - offset), 0).rgb;

    float glow = rim * 0.55 + edge * 1.6 + wave * 0.6 + hexLine * (0.15 + 0.6 * rim) + 0.06;
    Color = bg * (1.0 + 0.25 * rim) + Tint.rgb * Tint.w * glow * fade;
    Alpha = inside * fade;
}

#endif
