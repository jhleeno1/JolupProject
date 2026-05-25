using UnityEngine;
using UnityEngine.VFX;

/// <summary>
/// 예정 행동 대응선 생성 VFX를 재생하고 VFX Graph에 대응선 크기와 색상 값을 전달합니다.
/// </summary>
public class DividerAppearVfxPlayer : MonoBehaviour
{
    [Header("VFX")]
    /// <summary>
    /// 재생 대상 VisualEffect 컴포넌트입니다.
    /// </summary>
    [SerializeField] private VisualEffect visualEffect;

    /// <summary>
    /// 오브젝트 활성화 시 VFX를 자동 재생할지 결정합니다.
    /// </summary>
    [SerializeField] private bool playOnEnable = true;

    /// <summary>
    /// VFX 재생 후 인스턴스를 정리하기까지의 시간입니다.
    /// </summary>
    [SerializeField] private float destroyAfterSeconds = 0.75f;

    [Header("Divider Shape")]
    /// <summary>
    /// VFX Graph에 전달되는 대응선 주변 연출 폭입니다.
    /// </summary>
    [SerializeField] private float effectWidth = 0.42f;

    /// <summary>
    /// VFX Graph에 전달되는 대응선 주변 연출 높이입니다.
    /// </summary>
    [SerializeField] private float effectHeight = 0.34f;

    /// <summary>
    /// VFX Graph에 전달되는 연출 밝기 배율입니다.
    /// </summary>
    [SerializeField] private float effectIntensity = 1.6f;

    /// <summary>
    /// 생성 VFX의 중심 색상입니다.
    /// </summary>
    [SerializeField] private Color mainColor = new Color(1f, 0.92f, 0.58f, 1f);

    /// <summary>
    /// 생성 VFX의 보조 색상입니다.
    /// </summary>
    [SerializeField] private Color accentColor = new Color(0.55f, 0.75f, 1f, 1f);

    /// <summary>
    /// VFX Graph의 Width 프로퍼티 식별자입니다.
    /// </summary>
    private static readonly int WidthId = Shader.PropertyToID("Width");

    /// <summary>
    /// VFX Graph의 Height 프로퍼티 식별자입니다.
    /// </summary>
    private static readonly int HeightId = Shader.PropertyToID("Height");

    /// <summary>
    /// VFX Graph의 Intensity 프로퍼티 식별자입니다.
    /// </summary>
    private static readonly int IntensityId = Shader.PropertyToID("Intensity");

    /// <summary>
    /// VFX Graph의 MainColor 프로퍼티 식별자입니다.
    /// </summary>
    private static readonly int MainColorId = Shader.PropertyToID("MainColor");

    /// <summary>
    /// VFX Graph의 AccentColor 프로퍼티 식별자입니다.
    /// </summary>
    private static readonly int AccentColorId = Shader.PropertyToID("AccentColor");

    /// <summary>
    /// 컴포넌트 초기화 시 VisualEffect 참조를 확보합니다.
    /// </summary>
    private void Awake()
    {
        if (visualEffect == null)
            visualEffect = GetComponent<VisualEffect>();
    }

    /// <summary>
    /// 오브젝트 활성화 시 설정에 따라 VFX를 재생합니다.
    /// </summary>
    private void OnEnable()
    {
        if (playOnEnable)
            Play();
    }

    /// <summary>
    /// 대응선 RectTransform을 기준으로 VFX 위치와 크기 값을 계산합니다.
    /// </summary>
    public void ConfigureFromDivider(RectTransform dividerRect, Camera worldCamera)
    {
        if (dividerRect == null)
            return;

        Vector3 worldCenter = dividerRect.TransformPoint(dividerRect.rect.center);
        transform.position = worldCenter;
        transform.rotation = worldCamera != null ? worldCamera.transform.rotation : Quaternion.identity;

        Vector3 worldTop = dividerRect.TransformPoint(new Vector2(0f, dividerRect.rect.yMax));
        Vector3 worldBottom = dividerRect.TransformPoint(new Vector2(0f, dividerRect.rect.yMin));
        float worldHeight = Vector3.Distance(worldTop, worldBottom);

        if (worldHeight > 0.001f)
        {
            effectHeight = worldHeight * 0.34f;
            effectWidth = worldHeight * 0.42f;
        }

        ApplyProperties();
    }

    /// <summary>
    /// 현재 설정 값을 적용한 뒤 VFX Graph 재생을 시작합니다.
    /// </summary>
    public void Play()
    {
        if (visualEffect == null)
            return;

        ApplyProperties();
        visualEffect.Reinit();
        visualEffect.Play();

        if (destroyAfterSeconds > 0f)
            Destroy(gameObject, destroyAfterSeconds);
    }

    /// <summary>
    /// VFX Graph에 노출된 프로퍼티가 존재할 때 현재 설정 값을 전달합니다.
    /// </summary>
    private void ApplyProperties()
    {
        if (visualEffect == null)
            return;

        SetFloatIfPresent(WidthId, effectWidth);
        SetFloatIfPresent(HeightId, effectHeight);
        SetFloatIfPresent(IntensityId, effectIntensity);
        SetVector4IfPresent(MainColorId, mainColor);
        SetVector4IfPresent(AccentColorId, accentColor);
    }

    /// <summary>
    /// VFX Graph에 float 프로퍼티가 존재할 때 값을 전달합니다.
    /// </summary>
    private void SetFloatIfPresent(int propertyId, float value)
    {
        if (visualEffect.HasFloat(propertyId))
            visualEffect.SetFloat(propertyId, value);
    }

    /// <summary>
    /// VFX Graph에 Vector4 프로퍼티가 존재할 때 색상 값을 전달합니다.
    /// </summary>
    private void SetVector4IfPresent(int propertyId, Color value)
    {
        if (visualEffect.HasVector4(propertyId))
            visualEffect.SetVector4(propertyId, value);
    }
}
