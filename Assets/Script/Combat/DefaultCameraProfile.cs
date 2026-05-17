using UnityEngine;

/// <summary>
/// 기존 시스템에 작성되었던 기본 전투 카메라 워킹입니다.
/// 프로젝트 뷰에서 'Camera/Default Camera Profile' 메뉴로 생성할 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "DefaultCameraProfile", menuName = "Camera/Default Camera Profile")]
public class DefaultCameraProfile : CameraProfileBase
{
    /// <summary>
    /// 전투 카메라가 사용할 기준 상태의 종류입니다.
    /// </summary>
    public enum BattleCameraBaseState
    {
        /// <summary>
        /// 플레이어가 행동을 선택하는 동안 사용하는 기준 상태입니다.
        /// </summary>
        ActionSetup,

        /// <summary>
        /// 행동 결과 비주얼을 재생하는 동안 사용하는 기준 상태입니다.
        /// </summary>
        VisualPlayback
    }

    /// <summary>
    /// 카메라 기준 위치와 회전, 줌 값 및 전환 시간을 보관합니다.
    /// </summary>
    [System.Serializable]
    public class CameraBasePose
    {
        /// <summary>
        /// 이 기준 상태의 적용 여부입니다.
        /// </summary>
        public bool isEnabled;

        /// <summary>
        /// 부모 Transform 기준의 카메라 위치입니다.
        /// </summary>
        public Vector3 localPosition;

        /// <summary>
        /// 부모 Transform 기준의 카메라 회전값입니다.
        /// </summary>
        public Vector3 localEulerAngles;

        /// <summary>
        /// 직교 카메라에서 사용하는 기준 크기입니다.
        /// </summary>
        public float orthographicSize = 5f;

        /// <summary>
        /// 원근 카메라에서 사용하는 기준 시야각입니다.
        /// </summary>
        public float fieldOfView = 60f;

        /// <summary>
        /// 기준 상태로 이동하는 데 걸리는 시간입니다.
        /// </summary>
        public float transitionDuration = 0.35f;
    }

    [Header("Base Poses")]
    /// <summary>
    /// 행동 선택 상태에서 사용할 카메라 기준 상태입니다.
    /// </summary>
    [Tooltip("행동 선택 상태에서 사용할 카메라 기준 상태입니다.")]
    public CameraBasePose actionSetupPose = new CameraBasePose();

    /// <summary>
    /// 비주얼 재생 상태에서 사용할 카메라 기준 상태입니다.
    /// </summary>
    [Tooltip("비주얼 재생 상태에서 사용할 카메라 기준 상태입니다.")]
    public CameraBasePose visualPlaybackPose = new CameraBasePose();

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

    /// <summary>
    /// 행동 선택 상태의 기준 카메라 위치를 적용합니다.
    /// </summary>
    public override void OnActionSetupStarted()
    {
        ApplyBasePose(actionSetupPose);
    }

    /// <summary>
    /// 비주얼 재생 상태의 기준 카메라 위치를 적용합니다.
    /// </summary>
    public override void OnVisualPlaybackStarted()
    {
        ApplyBasePose(visualPlaybackPose);
    }

    /// <summary>
    /// 비주얼 재생 종료 후 행동 선택 기준 카메라 위치를 적용합니다.
    /// </summary>
    public override void OnVisualPlaybackEnded()
    {
        ApplyBasePose(actionSetupPose);
    }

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

    /// <summary>
    /// 지정된 기준 상태를 카메라 매니저에 전달하고 전환을 실행합니다.
    /// </summary>
    /// <param name="pose">적용할 카메라 기준 상태입니다.</param>
    private void ApplyBasePose(CameraBasePose pose)
    {
        if (CameraManager.Instance == null || pose == null || !pose.isEnabled)
            return;

        CameraManager.Instance.SetBaseState(
            pose.localPosition,
            Quaternion.Euler(pose.localEulerAngles),
            pose.orthographicSize,
            pose.fieldOfView,
            pose.transitionDuration);
    }
}
