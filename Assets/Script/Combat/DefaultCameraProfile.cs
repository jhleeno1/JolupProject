using UnityEngine;

/// <summary>
/// 기존 시스템에 작성되었던 기본 전투 카메라 워킹입니다.
/// 프로젝트 뷰에서 'Camera/Default Camera Profile' 메뉴로 생성할 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "DefaultCameraProfile", menuName = "Camera/Default Camera Profile")]
public class DefaultCameraProfile : CameraProfileBase
{
    [Header("Turn Target Focus")]
    public float focusZoomFactor = 0.85f;
    public float focusDuration = 0.4f;

    [Header("Target Reset")]
    public float resetDuration = 0.5f;

    [Header("Attack Motion")]
    public float attackShakeDuration = 0.1f;
    public float attackShakeMagnitude = 0.05f;

    [Header("Hit Motion")]
    public float hitShakeDuration = 0.3f;
    public float hitShakeMagnitude = 0.2f;

    [Header("Impact Teleport")]
    public bool enableImpactTeleport = true;
    public float teleportPositionRange = 0.2f;
    public float teleportRotationRange = 1.0f;

    public override void OnTurnStarted(Unit activeUnit)
    {
        if (CameraManager.Instance != null && activeUnit != null)
        {
            CameraManager.Instance.FocusOnTarget(activeUnit.transform.position, focusDuration, focusZoomFactor);
        }
    }

    public override void OnTargetSelected(Unit targetUnit)
    {
        if (CameraManager.Instance != null && targetUnit != null)
        {
            CameraManager.Instance.ResetCamera(resetDuration);
        }
    }

    public override void OnAttack()
    {
        if (CameraManager.Instance != null)
        {
            if (enableImpactTeleport)
            {
                CameraManager.Instance.RandomTeleport(teleportPositionRange, teleportRotationRange);
            }
            CameraManager.Instance.ShakeCamera(attackShakeDuration, attackShakeMagnitude);
        }
    }
    public override void OnDefenseSuccess()
    {
        
    }
    public override void OnHit()
    {
        if (CameraManager.Instance != null)
        {
            if (enableImpactTeleport)
            {
                // 피격 시에는 조금 더 강한 텔레포트 적용
                CameraManager.Instance.RandomTeleport(teleportPositionRange * 1.5f, teleportRotationRange * 1.5f);
            }
            CameraManager.Instance.ShakeCamera(hitShakeDuration, hitShakeMagnitude);
        }
    }

    public override void OnTurnEnded(Unit activeUnit)
    {
        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.ResetCamera(resetDuration);
        }
    }
}
