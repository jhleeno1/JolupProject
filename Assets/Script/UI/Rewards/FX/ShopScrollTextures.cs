using UnityEngine;

/// <summary>
/// 상점 두루마리 연출에 쓰는 텍스처를 코드로 생성합니다. (별도 이미지 에셋 없이 동작)
///
/// Parchment : 펼쳐진 양피지 면. 얼룩과 섬유 결, 가장자리 그을림, 좌우 찢긴 테두리.
/// Roll      : 말린 두루마리 원통 + 양 끝 나무 손잡이. 위/아래 막대로 함께 씁니다.
/// Seal      : 닫힌 두루마리를 묶는 밀랍 봉인.
/// Ribbon    : 봉인 아래로 지나가는 끈(세로 띠).
///
/// 더 좋은 그림이 생기면 ShopSlotScrollFx의 Optional Sprites 칸에 넣어 교체할 수 있습니다.
/// </summary>
public static class ShopScrollTextures
{
    private static Sprite parchment;
    private static Sprite roll;
    private static Sprite seal;
    private static Sprite ribbon;

    private static readonly Color PaperLight = new Color(0.97f, 0.91f, 0.76f, 1f);
    private static readonly Color PaperDark = new Color(0.80f, 0.67f, 0.46f, 1f);
    private static readonly Color Stain = new Color(0.55f, 0.38f, 0.20f, 1f);
    private static readonly Color WoodLight = new Color(0.52f, 0.32f, 0.16f, 1f);
    private static readonly Color WoodDark = new Color(0.20f, 0.11f, 0.05f, 1f);

    public static Sprite Parchment => parchment != null ? parchment : (parchment = CreateParchment(256, 384));
    public static Sprite Roll => roll != null ? roll : (roll = CreateRoll(512, 96));
    public static Sprite Seal => seal != null ? seal : (seal = CreateSeal(128));
    public static Sprite Ribbon => ribbon != null ? ribbon : (ribbon = CreateRibbon(32, 8));

    private static Sprite CreateParchment(int width, int height)
    {
        Texture2D tex = NewTexture(width, height, "ShopScroll_Parchment");
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;

                // 종이 결: 큰 얼룩 + 가는 섬유
                float tone = Fbm(u * 3.5f, v * 5f, 4);
                Color c = Color.Lerp(PaperDark, PaperLight, 0.35f + tone * 0.65f);

                float fiber = Fbm(u * 40f + 7.3f, v * 9f, 2) - 0.5f;
                c *= 1f + fiber * 0.08f;

                float stain = Fbm(u * 1.6f + 11f, v * 1.4f + 3f, 3);
                if (stain > 0.6f)
                    c = Color.Lerp(c, Stain, Mathf.Clamp01((stain - 0.6f) * 1.6f) * 0.35f);

                // 가장자리 그을림 (좌우가 더 짙고, 위아래는 막대 그림자 정도만)
                float edgeX = Mathf.Min(u, 1f - u);
                float edgeY = Mathf.Min(v, 1f - v);
                c *= Mathf.Lerp(0.62f, 1f, SmoothStep(0f, 0.16f, edgeX));
                c *= Mathf.Lerp(0.78f, 1f, SmoothStep(0f, 0.07f, edgeY));

                // 좌우 찢긴 테두리
                float tear = 0.012f + Fbm(v * 22f, u < 0.5f ? 1.7f : 8.9f, 2) * 0.03f;
                float alpha = SmoothStep(tear, tear + 0.008f, edgeX);

                c.a = alpha;
                pixels[y * width + x] = c;
            }
        }

        return Finish(tex, pixels);
    }

    private static Sprite CreateRoll(int width, int height)
    {
        Texture2D tex = NewTexture(width, height, "ShopScroll_Roll");
        var pixels = new Color[width * height];
        float aspect = (float)width / height;

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                Color c = Color.clear;

                // 1) 가운데를 관통하는 나무 막대
                float rodHalf = 0.17f;
                float rodT = (v - 0.5f) / rodHalf;
                if (Mathf.Abs(rodT) < 1f)
                    c = Over(c, Wood(rodT, u, 0.85f), EdgeAlpha(Mathf.Abs(rodT), height * rodHalf));

                // 2) 말린 종이 원통
                float paperStart = 0.085f;
                float paperHalf = 0.36f;
                float paperT = (v - 0.5f) / paperHalf;
                float paperX = Mathf.Min(u - paperStart, 1f - paperStart - u);
                if (paperX > -0.01f && Mathf.Abs(paperT) < 1f)
                {
                    float cyl = Mathf.Sqrt(1f - paperT * paperT);
                    // 위쪽에서 빛이 오도록 (UV v는 아래가 0)
                    float light = 0.5f + 0.42f * cyl + 0.12f * Mathf.Clamp01(paperT * 1.4f);
                    float grain = Fbm(u * 30f, v * 3f, 2);
                    Color paper = Color.Lerp(PaperDark, PaperLight, 0.4f + grain * 0.5f) * light;

                    // 감긴 결: 가로로 지나가는 옅은 줄
                    float wrap = Mathf.Abs(Mathf.Sin((paperT + u * 0.15f) * 10f));
                    paper *= Mathf.Lerp(0.9f, 1f, SmoothStep(0.05f, 0.35f, wrap));

                    // 양 끝 단면(소용돌이) 쪽은 어둡게
                    paper *= Mathf.Lerp(0.6f, 1f, SmoothStep(0f, 0.025f, paperX));
                    paper.a = 1f;

                    float a = EdgeAlpha(Mathf.Abs(paperT), height * paperHalf) * SmoothStep(-0.01f, 0.0f, paperX);
                    c = Over(c, paper, a);
                }

                // 3) 양 끝 나무 손잡이 (타원)
                for (int side = 0; side < 2; side++)
                {
                    float cx = side == 0 ? 0.045f : 0.955f;
                    float dx = (u - cx) * aspect / 0.42f / 0.55f;
                    float dy = (v - 0.5f) / 0.42f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 1.02f)
                    {
                        Color knob = Wood(dy, u, 1f);
                        knob *= 0.75f + 0.35f * Mathf.Clamp01(1f - r) + 0.15f * Mathf.Clamp01(dy);
                        knob.a = 1f;
                        c = Over(c, knob, EdgeAlpha(r, height * 0.42f));
                    }
                }

                pixels[y * width + x] = c;
            }
        }

        return Finish(tex, pixels);
    }

    private static Sprite CreateSeal(int size)
    {
        Texture2D tex = NewTexture(size, size, "ShopScroll_Seal");
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f;
                float dy = (y + 0.5f) / size - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                // 밀랍이 눌려 퍼진 울퉁불퉁한 테두리
                float rim = 0.42f + 0.025f * Mathf.Sin(angle * 7f) + 0.015f * Mathf.Sin(angle * 13f + 1.3f);
                float alpha = 1f - SmoothStep(rim - 0.012f, rim, r);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // 왼쪽 위에서 비추는 볼록한 음영
                float bulge = Mathf.Clamp01(r / rim);
                float lit = 0.8f + 0.35f * (-dx + dy) / Mathf.Max(0.001f, rim) * bulge;

                // 안쪽 도장 테두리(눌린 홈)와 가운데 문양
                float ring = Mathf.Abs(r - rim * 0.66f);
                float groove = 1f - 0.35f * (1f - SmoothStep(0.006f, 0.02f, ring));
                float star = Mathf.Abs(Mathf.Cos(angle * 2.5f)) * 0.12f + 0.08f;
                float emblem = r < star ? 1.25f : 1f;

                float shade = Mathf.Clamp(lit * groove * emblem, 0.35f, 1.35f);
                pixels[y * size + x] = new Color(shade, shade, shade, alpha);
            }
        }

        return Finish(tex, pixels);
    }

    private static Sprite CreateRibbon(int width, int height)
    {
        Texture2D tex = NewTexture(width, height, "ShopScroll_Ribbon");
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float t = ((x + 0.5f) / width) * 2f - 1f;
                float shade = 0.7f + 0.3f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                float edge = Mathf.Abs(t) > 0.8f ? 0.75f : 1f;
                pixels[y * width + x] = new Color(shade * edge, shade * edge, shade * edge, 1f);
            }
        }

        return Finish(tex, pixels);
    }

    private static Color Wood(float t, float u, float brightness)
    {
        float cyl = Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
        float grain = 0.85f + 0.15f * Mathf.Sin(u * 160f + Mathf.Sin(u * 23f) * 3f + t * 2f);
        Color c = Color.Lerp(WoodDark, WoodLight, cyl * 0.85f + Mathf.Clamp01(t) * 0.25f) * grain * brightness;
        c.a = 1f;
        return c;
    }

    /// <summary>모양 경계(정규화 거리 1)에서 약 1.5px 폭으로 부드럽게 끊기는 알파입니다.</summary>
    private static float EdgeAlpha(float normalizedDistance, float radiusPixels)
    {
        float feather = 1.5f / Mathf.Max(1f, radiusPixels);
        return 1f - SmoothStep(1f - feather, 1f, normalizedDistance);
    }

    private static Color Over(Color dst, Color src, float srcAlpha)
    {
        srcAlpha = Mathf.Clamp01(srcAlpha);
        if (srcAlpha <= 0f)
            return dst;

        float outA = srcAlpha + dst.a * (1f - srcAlpha);
        if (outA <= 0f)
            return Color.clear;

        Color c = (src * srcAlpha + dst * dst.a * (1f - srcAlpha)) / outA;
        c.a = outA;
        return c;
    }

    private static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f;
        float amp = 0.5f;
        float norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x, y) * amp;
            norm += amp;
            x = x * 2.03f + 17.1f;
            y = y * 2.03f + 5.7f;
            amp *= 0.5f;
        }
        return sum / norm;
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.00001f, edge1 - edge0));
        return t * t * (3f - 2f * t);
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

    private static Sprite Finish(Texture2D tex, Color[] pixels)
    {
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = tex.name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
