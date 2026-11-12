using UnityEngine;
using UnityEngine.Rendering.Universal;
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

    /// <summary>배틀 카메라 자식으로 붙어 같은 화면을 겹쳐 그리는 카메라(이펙트 카메라 등)입니다.</summary>
    private Camera[] _followerCameras;
    private Camera _followerCamerasOwner;
    private Coroutine _baseTransitionWork;
    private bool _isBaseTransitionPlaying;

    /// <summary>
    /// 카메라가 기준 상태로 전환 중인지 알려줍니다.
    /// 외부 연출은 이 값을 통해 기준 전환과 겹치는 입력을 조율할 수 있습니다.
    /// </summary>
    public bool IsBaseTransitionPlaying => _isBaseTransitionPlaying;

    /// <summary>
    /// 카메라 기준 위치와 회전, 줌 값을 지정된 값으로 갱신합니다.
    /// 이후 복귀와 기준 기반 연출은 갱신된 값을 기준으로 계산됩니다.
    /// </summary>
    /// <param name="localPosition">부모 Transform 기준의 카메라 위치입니다.</param>
    /// <param name="localRotation">부모 Transform 기준의 카메라 회전입니다.</param>
    /// <param name="orthographicSize">직교 카메라에서 사용하는 기준 크기입니다.</param>
    /// <param name="fieldOfView">원근 카메라에서 사용하는 기준 시야각입니다.</param>
    public void SetBaseState(Vector3 localPosition, Quaternion localRotation, float orthographicSize, float fieldOfView)
    {
        _originalPosition = localPosition;
        _originalRotation = localRotation;
        _originalOrthographicSize = orthographicSize;
        _originalFieldOfView = fieldOfView;
    }

    /// <summary>
    /// 카메라 기준 위치와 회전, 줌 값을 지정된 시간 동안 갱신합니다.
    /// 기준값 자체가 매 프레임 변하며 카메라는 해당 기준값을 따라 이동합니다.
    /// </summary>
    /// <param name="localPosition">부모 Transform 기준의 목표 카메라 위치입니다.</param>
    /// <param name="localRotation">부모 Transform 기준의 목표 카메라 회전입니다.</param>
    /// <param name="orthographicSize">직교 카메라에서 사용하는 목표 기준 크기입니다.</param>
    /// <param name="fieldOfView">원근 카메라에서 사용하는 목표 기준 시야각입니다.</param>
    /// <param name="duration">기준 상태를 갱신하는 시간입니다.</param>
    public void SetBaseState(Vector3 localPosition, Quaternion localRotation, float orthographicSize, float fieldOfView, float duration)
    {
        if (battleObjectCamera == null) return;

        if (_baseTransitionWork != null)
        {
            StopCoroutine(_baseTransitionWork);
            _baseTransitionWork = null;
            _isBaseTransitionPlaying = false;
        }

        if (duration <= 0f)
        {
            SetBaseState(localPosition, localRotation, orthographicSize, fieldOfView);
            ApplyCurrentBaseStateToCamera();
            return;
        }

        _baseTransitionWork = StartCoroutine(BaseStateTransitionCoroutine(localPosition, localRotation, orthographicSize, fieldOfView, duration));
    }

    /// <summary>
    /// 현재 카메라 상태를 기준 위치와 회전, 줌 값으로 저장합니다.
    /// 씬에서 배치된 카메라 상태를 런타임 기준으로 채택할 때 사용합니다.
    /// </summary>
    public void CaptureCurrentAsBaseState()
    {
        if (battleObjectCamera == null) return;

        SaveOriginalStatus();
    }

    /// <summary>
    /// 카메라를 현재 기준 위치와 회전, 줌 값으로 이동시킵니다.
    /// </summary>
    /// <param name="duration">기준 상태까지 이동하는 시간입니다.</param>
    public void MoveToBaseState(float duration)
    {
        ResetCamera(duration);
    }

    /// <summary>
    /// 현재 기준 상태를 카메라 Transform과 줌 값에 즉시 반영합니다.
    /// </summary>
    private void ApplyCurrentBaseStateToCamera()
    {
        battleObjectCamera.transform.localPosition = _originalPosition;
        battleObjectCamera.transform.localRotation = _originalRotation;

        if (battleObjectCamera.orthographic)
            battleObjectCamera.orthographicSize = _originalOrthographicSize;
        else
            battleObjectCamera.fieldOfView = _originalFieldOfView;
    }

    /// <summary>
    /// 기준 상태 값을 시간에 따라 갱신하고 카메라가 갱신된 기준을 따르게 합니다.
    /// </summary>
    /// <param name="targetPosition">목표 기준 위치입니다.</param>
    /// <param name="targetRotation">목표 기준 회전입니다.</param>
    /// <param name="targetOrthographicSize">목표 직교 크기입니다.</param>
    /// <param name="targetFieldOfView">목표 시야각입니다.</param>
    /// <param name="duration">기준 상태 갱신 시간입니다.</param>
    private IEnumerator BaseStateTransitionCoroutine(
        Vector3 targetPosition,
        Quaternion targetRotation,
        float targetOrthographicSize,
        float targetFieldOfView,
        float duration)
    {
        _isBaseTransitionPlaying = true;

        Vector3 startPosition = _originalPosition;
        Quaternion startRotation = _originalRotation;
        float startOrthographicSize = _originalOrthographicSize;
        float startFieldOfView = _originalFieldOfView;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            _originalPosition = Vector3.Lerp(startPosition, targetPosition, t);
            _originalRotation = Quaternion.Slerp(startRotation, targetRotation, t);
            _originalOrthographicSize = Mathf.Lerp(startOrthographicSize, targetOrthographicSize, t);
            _originalFieldOfView = Mathf.Lerp(startFieldOfView, targetFieldOfView, t);

            ApplyCurrentBaseStateToCamera();
            yield return null;
        }

        SetBaseState(targetPosition, targetRotation, targetOrthographicSize, targetFieldOfView);
        ApplyCurrentBaseStateToCamera();
        _baseTransitionWork = null;
        _isBaseTransitionPlaying = false;
    }

    private void LateUpdate()
    {
        SyncFollowerCameraLens();
    }

    /// <summary>
    /// 배틀 카메라의 자식 카메라(BattleEffectCamera 등)가 배틀 카메라와 같은 시야각·직교 크기를 쓰도록 맞춥니다.
    /// 줌·포커스·기준 자세 전환은 배틀 카메라의 렌즈 값만 바꾸므로, 맞추지 않으면 이펙트가 캐릭터와 다르게 확대/축소됩니다.
    /// 코루틴이 렌즈 값을 바꾼 뒤 렌더링 전에 적용되도록 LateUpdate에서 호출합니다.
    /// </summary>
    private void SyncFollowerCameraLens()
    {
        if (battleObjectCamera == null)
            return;

        if (_followerCameras == null || _followerCamerasOwner != battleObjectCamera)
        {
            _followerCameras = battleObjectCamera.GetComponentsInChildren<Camera>(true);
            _followerCamerasOwner = battleObjectCamera;
        }

        foreach (Camera follower in _followerCameras)
        {
            if (follower == null || follower == battleObjectCamera)
                continue;

            // 깊이를 지우지 않아야 앞서 그려진 유닛 스프라이트의 깊이로 이펙트가 가려집니다.
            DisableClearDepth(follower);

            follower.orthographic = battleObjectCamera.orthographic;
            follower.fieldOfView = battleObjectCamera.fieldOfView;
            follower.orthographicSize = battleObjectCamera.orthographicSize;
        }
    }

    private static readonly System.Reflection.FieldInfo ClearDepthField =
        typeof(UniversalAdditionalCameraData).GetField("m_ClearDepth",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    /// <summary>
    /// 오버레이 카메라의 Clear Depth를 끕니다. URP의 clearDepth 프로퍼티는 읽기 전용이라
    /// 인스펙터의 'Clear Depth' 체크와 같은 직렬화 필드를 직접 바꿉니다.
    /// </summary>
    private static void DisableClearDepth(Camera camera)
    {
        UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
        if (data == null || !data.clearDepth)
            return;

        if (ClearDepthField != null)
            ClearDepthField.SetValue(data, false);
        else
            Debug.LogWarning($"[CameraManager] {camera.name}: Clear Depth를 끌 수 없습니다. 카메라 인스펙터에서 Rendering > Clear Depth를 직접 꺼 주세요.");
    }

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
        {
            StopCoroutine(_currentCameraWork);
        }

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
        {
            StopCoroutine(_currentCameraWork);
        }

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
        {
            StopCoroutine(_currentCameraWork);
        }

        _currentCameraWork = StartCoroutine(ResetCoroutine(duration, true));
    }

    private IEnumerator ResetCoroutine(float duration, bool isBaseTransition)
    {
        _isBaseTransitionPlaying = isBaseTransition;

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
        _isBaseTransitionPlaying = false;
    }
}
