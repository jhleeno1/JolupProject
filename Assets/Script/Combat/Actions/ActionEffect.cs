using UnityEngine;

/// <summary>
/// 액션 이펙트가 발동할 때 전달되는 전투 문맥 데이터입니다.
/// 효과는 이 데이터를 통해 발동 주체, 상대, 행동 정보, 전투 결과 기록을 참조합니다.
/// </summary>
public class ActionEffectContext
{
    /// <summary>현재 실행 중인 액션 이펙트 문맥입니다.</summary>
    public static ActionEffectContext Current { get; private set; }

    /// <summary>현재 실행 중인 액션 이펙트 발동 시점입니다.</summary>
    public ActionEffect.TriggerTiming timing;

    /// <summary>효과가 붙은 행동을 사용하는 유닛입니다.</summary>
    public Unit owner;

    /// <summary>효과 발동 주체와 공방 관계에 있는 상대 유닛입니다.</summary>
    public Unit opponent;

    /// <summary>효과가 붙은 행동 인스턴스입니다.</summary>
    public ActionInstance selfAction;

    /// <summary>같은 공방 순서에서 맞서는 상대 행동 인스턴스입니다.</summary>
    public ActionInstance opposingAction;

    /// <summary>현재 공방 순서의 인덱스입니다.</summary>
    public int actionIndex;

    /// <summary>전투 로직 결과와 비주얼 이벤트를 누적하는 컨테이너입니다.</summary>
    public TurnResult turnResult;

    /// <summary>
    /// 현재 실행 중인 액션 이펙트 문맥을 등록합니다.
    /// 이 문맥은 액션 이펙트 내부의 피해 처리에서 원인 정보를 이어받는 데 사용됩니다.
    /// </summary>
    public static void PushCurrent(ActionEffectContext context)
    {
        Current = context;
    }

    /// <summary>
    /// 현재 실행 중인 액션 이펙트 문맥을 이전 값으로 되돌립니다.
    /// 중첩된 이펙트 실행 흐름에서 바깥 문맥을 유지하기 위한 처리입니다.
    /// </summary>
    public static void RestoreCurrent(ActionEffectContext previousContext)
    {
        Current = previousContext;
    }
}

/// <summary>
/// 액션에 부착되는 효과의 추상 클래스입니다.
/// 각 파생 효과는 지정된 발동 시점에 전투 문맥을 받아 고유한 효과를 적용합니다.
/// </summary>
public abstract class ActionEffect : ScriptableObject
{
    /// <summary>
    /// 액션 이펙트가 반응하는 전투 흐름상의 시점입니다.
    /// </summary>
    public enum TriggerTiming
    {
        OnEquipped,          // 슬롯에 장착되는 시점입니다.
        OnExecuted,          // 기존 실행 시점 효과와의 호환을 위한 시점입니다.
        OnActionPrepared,    // 행동의 비용과 실행 가능 상태가 확정된 시점입니다.
        OnActionStarted,     // 행동이 실제 실행 상태로 진입하는 시점입니다.
        BeforeOpposedAction, // 자기 행동과 상대 행동의 값을 비교하기 직전 시점입니다.
        AfterOpposedAction,  // 기본 공방 결과가 반영된 직후 시점입니다.
        OnActionFinished,    // 한 공방 순서의 처리가 끝나는 시점입니다.
        OnTurnFinished       // 해당 턴의 행동 처리가 끝나는 시점입니다.
    }

    /// <summary>이 효과가 발동할 전투 흐름상의 시점입니다.</summary>
    public TriggerTiming timing;

    /// <summary>
    /// 기존 액션 이펙트 구현을 위한 효과 적용 함수입니다.
    /// selfInstance는 발동 주체 행동이고, owner는 행동 사용자이며, myIndex는 행동 순서입니다.
    /// </summary>
    public virtual void ApplyEffect(ActionInstance selfInstance, Unit owner, int myIndex)
    {
    }

    /// <summary>
    /// 전투 문맥을 기반으로 액션 이펙트를 적용합니다.
    /// 파생 효과는 필요한 전투 정보를 문맥에서 읽어 고유한 효과를 처리합니다.
    /// </summary>
    public virtual void ApplyEffect(ActionEffectContext context)
    {
        if (context == null)
            return;

        ApplyEffect(context.selfAction, context.owner, context.actionIndex);
    }
}
