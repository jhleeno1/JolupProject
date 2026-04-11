using UnityEngine;
using System.Collections;

/// <summary>
/// 게임 내 카메라 워킹(Camera Working)을 전담하는 매니저 클래스.
/// 전투 중 배틀 오브젝트 카메라의 흔들림(Shake), 포커싱(Focus), 원상 복귀(Reset) 기능 등을 제공함.
/// 사용법: GameInitializer를 통해 Initialize()를 호출하여 초기화한 후, CameraManager.Instance.기능() 형태로 사용함.
/// </summary>
public class CameraManager : Singleton<CameraManager>
{
    [Header("Cameras")]
    public Camera mainCamera;
    public Camera uiCamera;
    public Camera battleObjectCamera;

    private Vector3 _originalPosition;
    private Quaternion _originalRotation;
    private float _originalOrthographicSize;
    private float _originalFieldOfView;

    private Coroutine _currentCameraWork;

    /// <summary>
    /// 매니저 초기화. (GameInitializer 등에서 호출됨)
    /// 할당된 배틀 카메라의 초기 위치와 줌 상태를 저장함.
    /// </summary>
    public void Initialize()
    {
        if (battleObjectCamera != null)
        {
            SaveOriginalStatus();
            Debug.Log("[CameraManager] 카메라 초기값 저장 완료.");
        }
        else
        {
            Debug.LogWarning("[CameraManager] 배틀 카메라가 할당되지 않았습니다!");
        }
    }

    /// <summary>
    /// 배틀 카메라를 외부에서 런타임에 재할당할 때 사용함.
    /// 변경된 카메라의 초기 상태를 즉시 저장함.
    /// </summary>
    public void SetBattleCamera(Camera cam)
    {
        battleObjectCamera = cam;
        if (battleObjectCamera != null)
        {
            SaveOriginalStatus();
        }
    }

    /// <summary>
    /// 추후 복구(Reset)를 위해 카메라의 현재 위치 및 줌 상태를 캐싱함.
    /// </summary>
    private void SaveOriginalStatus()
    {
        _originalPosition = battleObjectCamera.transform.localPosition;
        _originalRotation = battleObjectCamera.transform.localRotation;
        _originalOrthographicSize = battleObjectCamera.orthographicSize;
        _originalFieldOfView = battleObjectCamera.fieldOfView;
    }

    /// <summary>
    /// 카메라의 위치나 각도를 지정된 범위 내에서 랜덤하게 순간이동.
    /// </summary>
    public void RandomTeleport(float posRange, float rotRange)
    {
        if (battleObjectCamera == null) return;

        Vector3 randomPosOffset = new Vector3(
            Random.Range(-posRange, posRange),
            Random.Range(-posRange, posRange),
            0f);

        float randomRotZ = Random.Range(-rotRange, rotRange);
        float randomRotY = Random.Range(-rotRange, rotRange); // Y 각도도 동일한 범위로 랜덤 생성

        battleObjectCamera.transform.localPosition = _originalPosition + randomPosOffset;
        battleObjectCamera.transform.localRotation = _originalRotation * Quaternion.Euler(0, randomRotY, randomRotZ);
    }

    /// <summary>
    /// 지정된 시간(duration)과 강도(magnitude)로 배틀 카메라를 무작위로 흔듦.
    /// 피격 또는 강력한 타격 연출 시 호출하여 타격감을 줌.
    /// </summary>
    public void ShakeCamera(float duration, float magnitude)
    {
        if (battleObjectCamera == null) return;

        if (_currentCameraWork != null)
            StopCoroutine(_currentCameraWork);

        _currentCameraWork = StartCoroutine(ShakeCoroutine(duration, magnitude));
    }

    private IEnumerator ShakeCoroutine(float duration, float magnitude)
    {
        Vector3 originalPos = battleObjectCamera.transform.localPosition;
        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            battleObjectCamera.transform.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        battleObjectCamera.transform.localPosition = originalPos;
        _currentCameraWork = null;
    }

    /// <summary>
    /// 배틀 카메라를 대상의 위치로 부드럽게 이동시킴과 동시에 줌인/줌아웃함.
    /// 스킬 발동이나 특정 대상을 강조하는 연출 시 사용함.
    /// </summary>
    /// <param name="targetPos">이동 시킬 대상의 월드 좌표</param>
    /// <param name="duration">도달에 걸리는 시간</param>
    /// <param name="zoomFactor">1.0 기준. 작으면 줌인, 크면 줌아웃</param>
    public void FocusOnTarget(Vector3 targetPos, float duration, float zoomFactor = 1.0f)
    {
        if (battleObjectCamera == null) return;

        if (_currentCameraWork != null)
            StopCoroutine(_currentCameraWork);

        _currentCameraWork = StartCoroutine(FocusCoroutine(targetPos, duration, zoomFactor));
    }

    private IEnumerator FocusCoroutine(Vector3 targetPos, float duration, float zoomFactor)
    {
        Vector3 startPos = battleObjectCamera.transform.position;
        // z값은 카메라 원래(시작) 상태를 유지하거나 _originalPosition z를 기준
        Vector3 endPos = new Vector3(targetPos.x, targetPos.y, startPos.z); 

        float startOrtho = battleObjectCamera.orthographicSize;
        float startFOV = battleObjectCamera.fieldOfView;

        float targetOrtho = _originalOrthographicSize * zoomFactor;
        float targetFOV = _originalFieldOfView * zoomFactor;

        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // 부드러운 시작과 끝을 위한 SmoothStep
            t = t * t * (3f - 2f * t);

            battleObjectCamera.transform.position = Vector3.Lerp(startPos, endPos, t);
            
            if (battleObjectCamera.orthographic)
                battleObjectCamera.orthographicSize = Mathf.Lerp(startOrtho, targetOrtho, t);
            else
                battleObjectCamera.fieldOfView = Mathf.Lerp(startFOV, targetFOV, t);

            yield return null;
        }

        battleObjectCamera.transform.position = endPos;
        if (battleObjectCamera.orthographic)
            battleObjectCamera.orthographicSize = targetOrtho;
        else
            battleObjectCamera.fieldOfView = targetFOV;

        _currentCameraWork = null;
    }

    /// <summary>
    /// 배틀 카메라를 초기 위치와 줌 상태로 부드럽게 되돌림.
    /// 카메라 연출이 끝난 후 원상 복구 시 호출함.
    /// </summary>
    /// <param name="duration">복구에 걸리는 시간</param>
    public void ResetCamera(float duration)
    {
        if (battleObjectCamera == null) return;

        if (_currentCameraWork != null)
            StopCoroutine(_currentCameraWork);

        _currentCameraWork = StartCoroutine(ResetCoroutine(duration));
    }

    private IEnumerator ResetCoroutine(float duration)
    {
        Vector3 startPos = battleObjectCamera.transform.localPosition;
        Quaternion startRot = battleObjectCamera.transform.localRotation;
        
        float startOrtho = battleObjectCamera.orthographicSize;
        float startFOV = battleObjectCamera.fieldOfView;

        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t);

            battleObjectCamera.transform.localPosition = Vector3.Lerp(startPos, _originalPosition, t);
            battleObjectCamera.transform.localRotation = Quaternion.Slerp(startRot, _originalRotation, t);
            
            if (battleObjectCamera.orthographic)
                battleObjectCamera.orthographicSize = Mathf.Lerp(startOrtho, _originalOrthographicSize, t);
            else
                battleObjectCamera.fieldOfView = Mathf.Lerp(startFOV, _originalFieldOfView, t);

            yield return null;
        }

        battleObjectCamera.transform.localPosition = _originalPosition;
        battleObjectCamera.transform.localRotation = _originalRotation;
        if (battleObjectCamera.orthographic)
            battleObjectCamera.orthographicSize = _originalOrthographicSize;
        else
            battleObjectCamera.fieldOfView = _originalFieldOfView;

        _currentCameraWork = null;
    }
}
