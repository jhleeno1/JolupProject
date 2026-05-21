/// <summary>
/// 전투 효과가 반응하는 흐름상의 시점을 정의합니다.
/// 상태이상, 액션 이펙트, 유물 효과가 공통 문맥을 해석할 때 사용합니다.
/// </summary>
public enum CombatEffectTiming
{
    BeforeDamageApplied,
    AfterDamageApplied,
    BeforeOpposedAction,
    AfterOpposedAction,
    OnActionStarted,
    OnActionFinished,
    OnTurnFinished
}

/// <summary>
/// 피해가 발생한 원인을 분류합니다.
/// 피해 반응 효과가 원인별로 서로 다른 처리를 선택할 때 사용합니다.
/// </summary>
public enum DamageSourceType
{
    OpposedAction,
    ActionEffect,
    StatusEffect,
    RelicEffect,
    Other
}

/// <summary>
/// 전투 효과가 실행될 때 공유되는 범용 문맥 데이터입니다.
/// 효과는 문맥의 유닛, 행동, 피해량, 결과 기록을 참조하여 필요한 처리를 수행합니다.
/// </summary>
public class CombatEffectContext
{
    /// <summary>현재 전투 효과가 반응하는 흐름상의 시점입니다.</summary>
    public CombatEffectTiming timing;

    /// <summary>피해가 발생한 원인 분류입니다.</summary>
    public DamageSourceType damageSourceType = DamageSourceType.Other;

    /// <summary>효과 또는 피해를 발생시킨 유닛입니다.</summary>
    public Unit sourceUnit;

    /// <summary>효과 또는 피해의 대상 유닛입니다.</summary>
    public Unit targetUnit;

    /// <summary>효과 또는 피해를 발생시킨 행동 인스턴스입니다.</summary>
    public ActionInstance sourceAction;

    /// <summary>같은 공방 순서에서 맞서는 대상 행동 인스턴스입니다.</summary>
    public ActionInstance targetAction;

    /// <summary>현재 공방 순서의 인덱스입니다.</summary>
    public int actionIndex;

    /// <summary>현재 처리 중인 피해량입니다.</summary>
    public int damageAmount;

    /// <summary>효과들이 조정하기 전의 최초 피해량입니다.</summary>
    public int originalDamageAmount;

    /// <summary>피해 적용 처리의 진행 여부를 제어하는 값입니다.</summary>
    public bool isDamageCancelled;

    /// <summary>전투 로직 결과와 비주얼 이벤트를 누적하는 컨테이너입니다.</summary>
    public TurnResult turnResult;
}
