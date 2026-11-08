using UnityEngine;

/// <summary>
/// 보상/상점 연출에 쓰는 부드러운 빛 스프라이트를 코드로 생성하고 캐시합니다.
/// 별도 이미지 에셋 없이도 동작하도록 하기 위한 기본값이며, 컨트롤러에 스프라이트를 직접 지정하면 그것을 우선 사용합니다.
/// </summary>
public static class RewardFxTextures
{
    private static Sprite radialGlowSprite;
    private static Sprite beamSprite;

    /// <summary>
    /// 중심이 밝고 가장자리로 갈수록 부드럽게 사라지는 원형 빛 스프라이트입니다.
    /// </summary>
    public static Sprite RadialGlow
    {
        get
        {
            if (radialGlowSprite == null)
                radialGlowSprite = CreateRadialGlow(256);
            return radialGlowSprite;
        }
    }

    /// <summary>
    /// 아래(광원)는 좁고 위(목적지)로 갈수록 넓어지는 빛줄기 스프라이트입니다. 피벗은 아래 중앙입니다.
    /// </summary>
    public static Sprite Beam
    {
        get
        {
            if (beamSprite == null)
                beamSprite = CreateBeam(128, 512, 0.18f);
            return beamSprite;
        }
    }

    /// <summary>
    /// VFX 입자용 부드러운 점 텍스처를 생성합니다. (에디터 설정 도구가 PNG로 저장할 때 사용)
    /// </summary>
    public static Texture2D CreateSoftDotTexture(int size)
    {
        Texture2D texture = NewTexture(size, size, "RewardFx_SoftDot");
        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Exp(-r * r * 9f);
                float halo = Mathf.Exp(-r * r * 3.2f) * 0.45f;
                float edge = 1f - Mathf.SmoothStep(0.82f, 1f, r);
                float a = Mathf.Clamp01((core + halo) * edge);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }

    private static Sprite CreateRadialGlow(int size)
    {
        Texture2D texture = NewTexture(size, size, "RewardFx_RadialGlow");
        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                // 넓고 완만한 감쇠 + 가장자리 0 보장
                float a = Mathf.Exp(-r * r * 4.5f) * 0.85f + Mathf.Exp(-r * r * 18f) * 0.15f;
                a *= 1f - Mathf.SmoothStep(0.7f, 1f, r);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    private static Sprite CreateBeam(int width, int height, float baseWidthRatio)
    {
        Texture2D texture = NewTexture(width, height, "RewardFx_Beam");
        Color32[] pixels = new Color32[width * height];
        float halfW = (width - 1) * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            // 광원 쪽은 좁고, 목적지 쪽으로 갈수록 넓어짐
            float spread = Mathf.Lerp(baseWidthRatio, 1f, Mathf.Pow(v, 0.8f));
            // 시작/끝을 부드럽게
            float lengthFade = Mathf.SmoothStep(0f, 1f, v / 0.06f) * (1f - Mathf.SmoothStep(0.8f, 1f, v));
            // 광원 근처가 살짝 더 밝음
            float intensity = Mathf.Lerp(1f, 0.6f, v);

            for (int x = 0; x < width; x++)
            {
                float u = Mathf.Abs((x - halfW) / halfW) / Mathf.Max(0.001f, spread);
                float body = Mathf.Exp(-u * u * 2.6f) * 0.55f;
                float core = Mathf.Exp(-u * u * 40f) * 0.6f;
                float a = Mathf.Clamp01((body + core) * lengthFade * intensity);
                if (u >= 1f)
                    a *= Mathf.Clamp01(1f - (u - 1f) * 4f);
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
    }

    private static Texture2D NewTexture(int width, int height, string name)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
    }
}
