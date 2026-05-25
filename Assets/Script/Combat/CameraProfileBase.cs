using UnityEngine;

/// <summary>
/// 전투 카메라의 연출 동작을 정의하는 추상 베이스 프로필입니다.
/// "이벤트 발생 시 카메라를 어떻게 움직일 것인가"의 데이터/로직만을 가집니다.
/// ScriptableObject이므로 필요한 경우 [CreateAssetMenu]를 붙여 기획자가 여러 에셋을 생성/수정 가능합니다.
/// </summary>
public abstract class CameraProfileBase : ScriptableObject
{
    /// <summary>
    /// 행동 선택 상태에 맞는 카메라 기준 상태를 적용합니다.
    /// </summary>
    public abstract void OnActionSetupStarted();

    /// <summary>
    /// 비주얼 재생 상태에 맞는 카메라 기준 상태를 적용합니다.
    /// </summary>
    public abstract void OnVisualPlaybackStarted();

    /// <summary>
    /// 비주얼 재생 종료 후 이어질 상태에 맞는 카메라 기준 상태를 적용합니다.
    /// </summary>
    public abstract void OnVisualPlaybackEnded();
    /// <summary>
    /// 턴이 시작될 때 카메라가 수행할 연출.
    /// </summary>
    public abstract void OnTurnStarted(Unit activeUnit);

    /// <summary>
    /// 타겟이 갱신(지정)되었을 때 카메라가 수행할 연출.
    /// </summary>
    public abstract void OnTargetSelected(Unit targetUnit);

    /// <summary>
    /// 단위 유닛이 공격 모션을 취할 때 수행할 연출.
    /// </summary>
    public abstract void OnAttack();

    /// <summary>
    /// 단위 유닛이 실제로 피해를 입었을 때(피격) 수행할 연출.
    /// </summary>
    public abstract void OnHit();

    /// <summary>
    /// 턴이 완전히 종료될 때 카메라가 수행할 연출.
    /// </summary>
    public abstract void OnTurnEnded(Unit activeUnit);
}
