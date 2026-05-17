using System.Collections;
using UnityEngine;

/// <summary>
/// 행동 대응선이 화면에 배치될 때 CanvasGroup 알파를 이용해 선명해지는 연출을 재생합니다.
/// </summary>
public class DividerAppearFade : MonoBehaviour
{
    /// <summary>
    /// 행동 대응선 전체의 투명도를 제어하는 CanvasGroup 참조입니다.
    /// </summary>
    [SerializeField] private CanvasGroup canvasGroup;

    /// <summary>
    /// 알파가 0에서 1까지 선형적으로 증가하는 데 걸리는 시간입니다.
    /// </summary>
    [SerializeField] private float duration = 0.25f;

    /// <summary>
    /// 현재 실행 중인 페이드 코루틴을 추적하여 재생 흐름을 관리합니다.
    /// </summary>
    private Coroutine fadeRoutine;

    /// <summary>
    /// 컴포넌트 초기화 시 CanvasGroup 참조를 확보합니다.
    /// </summary>
    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    /// <summary>
    /// 오브젝트가 활성화될 때 생성 페이드 연출을 시작합니다.
    /// </summary>
    private void OnEnable()
    {
        Play();
    }

    /// <summary>
    /// 오브젝트가 비활성화될 때 진행 중인 페이드 연출 상태를 정리합니다.
    /// </summary>
    private void OnDisable()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }
    }

    /// <summary>
    /// 행동 대응선의 투명도를 초기화하고 선명해지는 연출을 재생합니다.
    /// </summary>
    public void Play()
    {
        if (canvasGroup == null)
            return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeIn());
    }

    /// <summary>
    /// 지정된 시간 동안 CanvasGroup 알파를 선형적으로 증가시킵니다.
    /// </summary>
    private IEnumerator FadeIn()
    {
        canvasGroup.alpha = 0f;

        if (duration <= 0f)
        {
            canvasGroup.alpha = 1f;
            fadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        fadeRoutine = null;
    }
}
