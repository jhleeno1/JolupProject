using System.Collections;
using UnityEngine;

/// <summary>
/// 행동 대응선의 UI 위치를 기준으로 생성 VFX를 배치하고 재생합니다.
/// </summary>
public class DividerVfxAnchor : MonoBehaviour
{
    /// <summary>
    /// 행동 대응선 생성 위치에 재생할 VFX 프리팹입니다.
    /// </summary>
    [SerializeField] private DividerAppearVfxPlayer appearVfxPrefab;

    /// <summary>
    /// VFX가 바라볼 월드 카메라 참조입니다.
    /// </summary>
    [SerializeField] private Camera worldCamera;

    /// <summary>
    /// 행동 대응선의 UI 위치와 크기를 계산하기 위한 RectTransform 참조입니다.
    /// </summary>
    private RectTransform rectTransform;

    /// <summary>
    /// 컴포넌트 초기화 시 RectTransform 참조를 확보합니다.
    /// </summary>
    private void Awake()
    {
        rectTransform = transform as RectTransform;
    }

    /// <summary>
    /// 오브젝트가 활성화될 때 UI 배치가 갱신된 다음 프레임에 VFX를 재생합니다.
    /// </summary>
    private void OnEnable()
    {
        StartCoroutine(PlayAppearNextFrame());
    }

    /// <summary>
    /// 행동 대응선 위치에 생성 VFX 인스턴스를 만들고 크기 정보를 전달합니다.
    /// </summary>
    public void PlayAppear()
    {
        if (appearVfxPrefab == null || rectTransform == null)
            return;

        DividerAppearVfxPlayer player = Instantiate(appearVfxPrefab, transform.root);
        player.ConfigureFromDivider(rectTransform, ResolveCamera());
        player.Play();
    }

    /// <summary>
    /// Canvas 설정을 기준으로 VFX 정렬에 사용할 카메라를 선택합니다.
    /// </summary>
    private Camera ResolveCamera()
    {
        if (worldCamera != null)
            return worldCamera;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        return Camera.main;
    }

    /// <summary>
    /// 풀링으로 재사용된 UI 배치가 적용된 뒤 생성 VFX를 재생합니다.
    /// </summary>
    private IEnumerator PlayAppearNextFrame()
    {
        yield return null;
        PlayAppear();
    }
}
