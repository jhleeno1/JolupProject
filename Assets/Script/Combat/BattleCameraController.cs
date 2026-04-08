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
            BattleManager.Instance.OnDefenseSucceeded += HandleDefenseSucceeded;
            BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
        }
    }

    private void OnDestroy()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted -= HandleTurnStarted;
            BattleManager.Instance.OnTargetSelected -= HandleTargetSelected;
            BattleManager.Instance.OnTurnEnded -= HandleTurnEnded;
            BattleManager.Instance.OnDefenseSucceeded -= HandleDefenseSucceeded;
            BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
        }
    }

    /// <summary>
    /// 턴이 시작될 때 액티브 유닛 쪽으로 카메라를 살짝 줌인함.
    /// 해당 유닛의 공격(OnAttack) 이벤트를 일회성 구독함.
    /// </summary>
    private void HandleTurnStarted(Unit activeUnit)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnTurnStarted(activeUnit);
        }

        if (activeUnit != null)
        {
            // 이전 턴 등에 구독되었을 수 있으므로 안전하게 구독 해제 후 재구독
            activeUnit.OnAttack -= HandleUnitAttack;
            activeUnit.OnAttack += HandleUnitAttack;
        }
    }

    /// <summary>
    /// 타겟이 지정되면 양측의 공방을 볼 수 있도록 카메라를 원상 복귀함.
    /// 타겟 유닛의 피격(OnHit) 이벤트를 일회성 구독함.
    /// </summary>
    private void HandleTargetSelected(Unit targetUnit)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnTargetSelected(targetUnit);
        }

        if (targetUnit != null)
        {
            // 실제 데미지를 입는 피격 이벤트를 수신하여 화면을 흔들기 위해 구독
            targetUnit.OnHit -= HandleUnitHit;
            targetUnit.OnHit += HandleUnitHit;
        }
    }

    /// <summary>
    /// 턴이 종료될 때 카메라를 기본 상태로 완전히 되돌리고 남은 이벤트를 해제함.
    /// </summary>
    private void HandleTurnEnded(Unit activeUnit)
    {
        if (activeUnit != null)
        {
            activeUnit.OnAttack -= HandleUnitAttack;
        }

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

    /// <summary>
    /// 유닛이 공격 모션을 취할 때 호출됨. (가벼운 반동 연출)
    /// </summary>
    private void HandleUnitAttack()
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnAttack();
        }
    }

    /// <summary>
    /// 유닛의 방어가 뚫려 실제 데미지를 입었을 때 호출됨. (강한 피격 연출)
    /// </summary>
    private void HandleUnitHit()
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnHit();
        }
    }

    /// <summary>
    /// 방어 성공 시 기본 카메라 프로필의 방어 성공 연출을 호출한다.
    /// </summary>
    private void HandleDefenseSucceeded(Unit attacker, Unit defender, int flowDamage)
    {
        if (!_isSpecialMotionPlaying)
        {
            defaultProfile?.OnDefenseSuccess();
        }
    }
}
