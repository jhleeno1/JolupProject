using UnityEngine;
using System.Collections;

/// <summary>
/// 전투 중 발생하는 이벤트(턴 시작, 타겟 지정, 공격, 피격 등)를 감지하여
/// CameraManager에 적절한 카메라 연출을 지시하는 컨트롤러.
/// BattleManager와 연동하여 동작함.
/// </summary>
public class BattleCameraController : MonoBehaviour
{
    [Header("Camera Profile Settings")]
    [Tooltip("전투 중 상시 동작할 기본 카메라 프로필입니다.")]
    public CameraProfileBase defaultProfile;

    /// <summary>
    /// 비주얼 재생 시작과 종료 이벤트를 전달하는 매니저 참조입니다.
    /// </summary>
    private BattleVisualManager _battleVisualManager;

    // 특별 모션이 실행 중일 때는 기본 카메라 연출 이벤트를 무시하기 위한 플래그
    private bool _isSpecialMotionPlaying = false;

    /// <summary>
    /// 외부에서 특별한 카메라 워킹 코루틴을 주입하여 단발성으로 실행합니다.
    /// 해당 코루틴이 도는 동안에는 기본 프로필 연출이 개입하지 않습니다.
    /// </summary>
    public void PlaySpecialMotion(IEnumerator customCameraWork)
    {
        if (customCameraWork == null) return;
        StartCoroutine(SpecialMotionWrapper(customCameraWork));
    }

    private IEnumerator SpecialMotionWrapper(IEnumerator customCameraWork)
    {
        _isSpecialMotionPlaying = true;
        yield return StartCoroutine(customCameraWork);
        _isSpecialMotionPlaying = false;
    }

    private void Start()
    {
        // BattleManager의 주요 전투 흐름 이벤트 구독
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted += HandleTurnStarted;
            BattleManager.Instance.OnTargetSelected += HandleTargetSelected;
            BattleManager.Instance.OnTurnEnded += HandleTurnEnded;
            BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
            BattleManager.Instance.OnPlayerActionRequest += HandlePlayerActionRequest;

            _battleVisualManager = BattleManager.Instance.VisualManager;
            if (_battleVisualManager != null)
            {
                _battleVisualManager.OnVisualsStarted += HandleVisualsStarted;
                _battleVisualManager.OnVisualsEnded += HandleVisualsEnded;
            }
        }
    }

    private void OnDestroy()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted -= HandleTurnStarted;
            BattleManager.Instance.OnTargetSelected -= HandleTargetSelected;
            BattleManager.Instance.OnTurnEnded -= HandleTurnEnded;
            BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
            BattleManager.Instance.OnPlayerActionRequest -= HandlePlayerActionRequest;
        }

        if (_battleVisualManager != null)
        {
            _battleVisualManager.OnVisualsStarted -= HandleVisualsStarted;
            _battleVisualManager.OnVisualsEnded -= HandleVisualsEnded;
        }
    }

    /// <summary>
    /// 플레이어 행동 선택 상태에 맞는 카메라 기준 상태를 적용합니다.
    /// </summary>
    private void HandlePlayerActionRequest(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnActionSetupStarted();
        }
    }

    /// <summary>
    /// 비주얼 재생 상태에 맞는 카메라 기준 상태를 적용합니다.
    /// </summary>
    private void HandleVisualsStarted()
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnVisualPlaybackStarted();
        }
    }

    /// <summary>
    /// 비주얼 재생 종료 후 이어질 상태에 맞는 카메라 기준 상태를 적용합니다.
    /// </summary>
    private void HandleVisualsEnded()
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnVisualPlaybackEnded();
        }
    }

    /// <summary>
    /// 턴이 시작될 때 액티브 유닛 쪽으로 카메라를 살짝 줌인함.
    /// </summary>
    private void HandleTurnStarted(Unit activeUnit)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnTurnStarted(activeUnit);
        }
    }

    /// <summary>
    /// 타겟이 지정되면 양측의 공방을 볼 수 있도록 카메라를 원상 복귀함.
    /// </summary>
    private void HandleTargetSelected(Unit targetUnit)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnTargetSelected(targetUnit);
        }
    }

    /// <summary>
    /// 턴이 종료될 때 카메라를 기본 상태로 완전히 되돌리고 남은 이벤트를 해제함.
    /// </summary>
    private void HandleTurnEnded(Unit activeUnit)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnTurnEnded(activeUnit);
        }
    }

    /// <summary>
    /// 전투 종료 시 카메라 연출을 초기화함.
    /// </summary>
    private void HandleBattleEnded(bool isWin, bool isLose)
    {
        // 전투가 끝나면 특별 모션 여부와 상관없이 무조건 리셋
        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.ResetCamera(1.0f);
            _isSpecialMotionPlaying = false;
        }
    }

    #region Visual Trigger Methods (BattleManager.PlayTurnVisuals에서 호출)

    /// <summary>
    /// 비주얼 재생 단계에서 공격 모션에 맞춰 카메라 연출을 실행합니다.
    /// </summary>
    public void PlayVisualAttack()
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnAttack();
        }
    }

    /// <summary>
    /// 비주얼 재생 단계에서 피격 모션에 맞춰 카메라 연출을 실행합니다.
    /// </summary>
    public void PlayVisualHit()
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnHit();
        }
    }

    #endregion
}
