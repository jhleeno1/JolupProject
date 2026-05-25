using UnityEngine;
using System.Collections.Generic;

public class Unit : MonoBehaviour
{
    public enum UnitType { Ally, Enemy }
    
    public event System.Action OnStatusChanged;
    public event System.Action<Unit> OnDied;

    // 내부 로직용 이벤트: 공격/방어/피격 시 발동되는 게임 효과 (예: 방어 시 체력 회복 등)를 위한 옵저버 패턴.
    // 비주얼 연출(스프라이트, 카메라 등)은 BattleManager.PlayTurnVisuals에서 직접 제어됩니다.
    public event System.Action OnIdle;
    public event System.Action OnAttack;
    public event System.Action OnHit;
    public event System.Action OnDefend;

    public void TriggerAttack() { OnAttack?.Invoke(); }
    public void TriggerDefend() { OnDefend?.Invoke(); }

    public UnitData unitData;
    public string unitName;

    public int maxHp;
    private int _currentHp;
    public int currentHp
    {
        get => _currentHp;
        set { _currentHp = value; OnStatusChanged?.Invoke(); }
    }

    public int maxFatigue; // 최대 피로도
    public int fatigueRecovery; // 턴마다 회복되는 피로도
    private int _currentFatigue; // 현재 턴에 남은 피로도 코스트
    public int currentFatigue
    {
        get => _currentFatigue;
        set { _currentFatigue = value; OnStatusChanged?.Invoke(); }
    }
    private int spentFatigueSinceLastResourceRefresh;
    public int SpentFatigueSinceLastResourceRefresh => spentFatigueSinceLastResourceRefresh;

    public int speed;   // 행동 순서 결정
    public int attackPowerBonus;
    public int defensePowerBonus;

    private int _currentShield;
    public int currentShield
    {
        get => _currentShield;
        private set { _currentShield = value; OnStatusChanged?.Invoke(); }
    }

    public int pendingBattleShield;

    private int _currentFlow;    // 공격 턴 동안 유지되는 흐름 (시작 시 100 고정)
    public int currentFlow
    {
        get => _currentFlow;
        set { _currentFlow = value; OnStatusChanged?.Invoke(); }
    }

    // 액티브(공격) 행동 목록과 리액티브(수비) 행동 목록
    public List<DeckAction> attackActions = new List<DeckAction>();
    public List<DeckAction> defenseActions = new List<DeckAction>();

    // 이번 턴에 사용할 예정인 행동 리스트
    public List<ActionInstance> plannedAttackActions = new List<ActionInstance>();
    public List<ActionInstance> plannedDefenseActions = new List<ActionInstance>();

    public bool isDead = false;

    private bool _isDefending = false;
    public bool isDefending
    {
        get => _isDefending;
        set { _isDefending = value; OnStatusChanged?.Invoke(); }
    }
    public UnitType unitType;

    public UnitStatusEffects statusEffects;
    public UnitVisual unitVisual;

    // 현재 유닛의 상태를 보기 쉽게 반환하는 프로퍼티
    public string Status 
    {
        get 
        {
            string baseStatus = $"[체력: {currentHp}/{maxHp} | 피로도: {currentFatigue}/{maxFatigue} | 흐름: {Mathf.Max(0, currentFlow)}]";
            if (statusEffects != null && statusEffects.activeEffects.Count > 0)
            {
                string effectsStr = "";
                foreach (var effect in statusEffects.activeEffects)
                {
                    effectsStr += $"{effect.effectName}:{effect.stacks} ";
                }
                return baseStatus + $" [상태이상: {effectsStr.Trim()}]";
            }
            return baseStatus;
        }
    }
    protected virtual void OnEnable()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted += HandleTurnStarted;
            BattleManager.Instance.OnTurnEnded += HandleTurnEnded;
            BattleManager.Instance.OnTargetSelected += HandleTargetSelected;
        }
    }

    protected virtual void OnDisable()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted -= HandleTurnStarted;
            BattleManager.Instance.OnTurnEnded -= HandleTurnEnded;
            BattleManager.Instance.OnTargetSelected -= HandleTargetSelected;
        }
    }

    protected virtual void HandleTurnStarted(Unit unit)
    {
        if (unit == this)
        {
            statusEffects?.OnTurnStart();
        }
    }

    protected virtual void HandleTurnEnded(Unit unit)
    {
        if (unit == this)
        {
            statusEffects?.OnTurnEnd();
            plannedAttackActions.Clear();
            plannedDefenseActions.Clear();
            OnStatusChanged?.Invoke();
        }
    }

    protected virtual void HandleTargetSelected(Unit target)
    {
        if (target == this)
        {
            RecoverFatigue(); // 타겟이 되었을 때(수비 시) 피로도 회복
            plannedDefenseActions.Clear(); // 수비 행동 리스트 초기화
            OnStatusChanged?.Invoke(); // 비워진 상태로 UI 갱신!
        }
    }

    public virtual void Init(UnitData data)
    {
        this.unitData = data;
        this.unitName = data.unitName;
        UnitStatProfile statProfile = data.statProfile != null ? data.statProfile : UnitStatProfile.CreateDefaultRuntimeProfile();
        this.maxHp = statProfile.startingMaxHp;
        this.currentHp = statProfile.startingMaxHp;
        this.maxFatigue = statProfile.maxFatigue;
        this.fatigueRecovery = statProfile.fatigueRecovery;
        this.speed = data.speed;
        
        this.attackActions = new List<DeckAction>();
        foreach(var a in data.attackActions) this.attackActions.Add(new DeckAction(a));

        this.defenseActions = new List<DeckAction>();
        foreach(var a in data.defenseActions) this.defenseActions.Add(new DeckAction(a));
        this.attackPowerBonus = 0;
        this.defensePowerBonus = 0;
        this.currentShield = 0;
        this.pendingBattleShield = 0;
        
        this.statusEffects = new UnitStatusEffects(this);

        this.currentFatigue = this.maxFatigue; // 전투 시작 시 최대 피로도로 초기화
        ClearTrackedFatigueSpent();
        
        if (data.visualData != null)
        {
            unitVisual = GetComponentInChildren<UnitVisual>();
            if (unitVisual == null) 
            {
                unitVisual = gameObject.AddComponent<UnitVisual>();
            }
            
            unitVisual.Initialize(this, data.visualData);
        }
    }

    // 턴이 시작될 때 피로도를 회복하고 흐름을 초기화
    public void StartTurn()
    {
        OnIdle?.Invoke();
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        rules.TurnResourceRule.ApplyTurnStartResources(this);
        plannedAttackActions.Clear();
        plannedDefenseActions.Clear();
        OnStatusChanged?.Invoke(); // 비워진 상태로 UI 갱신!
    }

    // 피로도 회복 함수
    public void RecoverFatigue()
    {
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        rules.TurnResourceRule.RecoverFatigue(this);
    }

    /// <summary>
    /// 행동 실행으로 사용한 피로도를 현재 자원 회복 주기의 소모량에 누적합니다.
    /// 회복 규칙이 유닛별 사용량을 기준으로 회복량을 계산할 수 있게 합니다.
    /// </summary>
    public void SpendFatigue(int amount)
    {
        int spentAmount = Mathf.Max(0, amount);
        if (spentAmount <= 0)
            return;

        currentFatigue = Mathf.Max(0, currentFatigue - spentAmount);
        spentFatigueSinceLastResourceRefresh += spentAmount;
    }

    /// <summary>
    /// 자원 회복 기준으로 사용한 피로도 기록을 새 주기 상태로 정리합니다.
    /// 전투 시작, 완전 회복, 턴 종료 회복처럼 새 기준이 필요한 시점에 사용합니다.
    /// </summary>
    public void ClearTrackedFatigueSpent()
    {
        spentFatigueSinceLastResourceRefresh = 0;
    }

    // 테스트용: 턴 시작 시 남은 피로도 한도 내에서 랜덤으로 공격 행동을 리스트에 채움
    public void FillRandomAttackActions()
    {
        plannedAttackActions.Clear();
        if (attackActions.Count == 0) return;

        while (true)
        {
            DeckAction randomAction = attackActions[Random.Range(0, attackActions.Count)];
            bool equipped = EquipAction(randomAction);
            if (!equipped)
                break;
        }
    }
    // 테스트용: 타겟으로 지정되었을 때 피로도 한도 내에서 랜덤으로 수비 행동을 채움
    public void FillRandomDefenseActions()
    {
        plannedDefenseActions.Clear();
        if (defenseActions.Count == 0) return;

        while (true)
        {
            DeckAction randomAction = defenseActions[Random.Range(0, defenseActions.Count)];
            bool equipped = EquipAction(randomAction);
            if (!equipped)
                break;
        }
    }

    // 외부 참조용: 현재 장착된 행동들의 예상 피로도 총합 (이미 실행된 행동 제외)
    public int plannedFatigueCost
    {
        get
        {
            return CalculatePlannedFatigueCost(plannedAttackActions) + CalculatePlannedFatigueCost(plannedDefenseActions);
        }
    }

    /// <summary>
    /// 예정된 행동 목록의 예상 피로도 소모량을 현재 전투 규칙으로 계산합니다.
    /// 실제 사용 순서에 따른 초과 행동 부담을 미리 보여주기 위한 값입니다.
    /// </summary>
    private int CalculatePlannedFatigueCost(List<ActionInstance> plannedActions)
    {
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        int totalPlannedCost = 0;

        for (int i = 0; i < plannedActions.Count; i++)
        {
            ActionInstance action = plannedActions[i];
            if (action.isExecuted)
                continue;

            totalPlannedCost += rules.ActionUseCostRule.CalculateUseCost(action, this, i + 1);
        }

        return totalPlannedCost;
    }

    // 선택된 행동을 검증하고 유닛에 장착
    public bool EquipAction(DeckAction action)
    {
        if (action == null)
            return false;

        if (!ActionSelectionPolicy.CanEquipAction(this, action))
        {
            Debug.Log($"[{unitName}] 현재 행동 선택 규칙에 따라 선택이 보류되었습니다.");
            return false;
        }

        int projectedFatigueCost = CalculateProjectedFatigueCost(action);
        if (projectedFatigueCost > currentFatigue)
        {
            Debug.LogWarning($"{unitName}의 피로도가 부족하여 장착할 수 없습니다! 예상 코스트 총합: {projectedFatigueCost} / 보유 피로도: {currentFatigue}");
            return false;
        }

        ActionInstance instance = CreateActionInstance(action);

        if (action.Type == ActionType.Attack)
        {
            plannedAttackActions.Add(instance);
            instance.TriggerOnEquipped(this, plannedAttackActions.Count - 1);
        }
        else
        {
            plannedDefenseActions.Add(instance);
            instance.TriggerOnEquipped(this, plannedDefenseActions.Count - 1);
        }
        
        OnStatusChanged?.Invoke();
        ActionSelectionPolicy.NotifyActionEquipped(this, instance);
        Debug.Log($"{unitName}에 {action.Type} (값: {action.currentCombatValue}) 장착 완료. 예정 코스트 총합: {plannedFatigueCost} / 보유 피로도: {currentFatigue}");
        return true;
    }

    /// <summary>
    /// 새 행동을 계획에 추가했을 때의 예상 피로도 총합을 계산합니다.
    /// 행동 선택 단계에서 현재 피로도 한도를 넘는 계획을 제한하기 위한 값입니다.
    /// </summary>
    private int CalculateProjectedFatigueCost(DeckAction action)
    {
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        ActionInstance projectedAction = new ActionInstance(action);
        int useIndex = action.Type == ActionType.Attack
            ? plannedAttackActions.Count + 1
            : plannedDefenseActions.Count + 1;

        return plannedFatigueCost + rules.ActionUseCostRule.CalculateUseCost(projectedAction, this, useIndex);
    }

    public bool UnequipAction(ActionInstance instance)
    {
        if (!ActionSelectionPolicy.CanUnequipAction(this, instance))
        {
            Debug.Log($"[{unitName}] 현재 행동 선택 규칙에 따라 제거가 보류되었습니다.");
            return false;
        }

        if (plannedAttackActions.Contains(instance))
        {
            plannedAttackActions.Remove(instance);
            OnStatusChanged?.Invoke();
            return true;
        }
        else if (plannedDefenseActions.Contains(instance))
        {
            plannedDefenseActions.Remove(instance);
            OnStatusChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void TakeDamage(int damage)
    {
        ActionEffectContext actionEffectContext = ActionEffectContext.Current;
        if (actionEffectContext != null)
        {
            CombatEffectContext effectDamageContext = new CombatEffectContext
            {
                timing = CombatEffectTiming.BeforeDamageApplied,
                damageSourceType = DamageSourceType.ActionEffect,
                sourceUnit = actionEffectContext.owner,
                targetUnit = this,
                sourceAction = actionEffectContext.selfAction,
                targetAction = actionEffectContext.opposingAction,
                actionIndex = actionEffectContext.actionIndex,
                damageAmount = damage,
                originalDamageAmount = damage,
                turnResult = actionEffectContext.turnResult
            };

            TakeDamage(effectDamageContext);
            return;
        }

        CombatEffectContext context = new CombatEffectContext
        {
            timing = CombatEffectTiming.BeforeDamageApplied,
            damageSourceType = DamageSourceType.Other,
            targetUnit = this,
            damageAmount = damage,
            originalDamageAmount = damage
        };

        TakeDamage(context);
    }

    /// <summary>
    /// 전투 효과 문맥을 기반으로 피해를 적용합니다.
    /// 상태이상은 문맥을 통해 피해량과 처리 흐름을 조정할 수 있습니다.
    /// </summary>
    public void TakeDamage(CombatEffectContext context)
    {
        if (context == null || isDead)
            return;

        context.targetUnit = context.targetUnit != null ? context.targetUnit : this;
        context.originalDamageAmount = context.originalDamageAmount > 0 ? context.originalDamageAmount : context.damageAmount;
        context.timing = CombatEffectTiming.BeforeDamageApplied;

        context.sourceUnit?.statusEffects?.TriggerEffects(context);
        if (context.sourceUnit != this)
            statusEffects?.TriggerEffects(context);

        int damage = Mathf.Max(0, context.damageAmount);
        if (damage <= 0 || context.isDamageCancelled)
            return;

        statusEffects?.OnTakeDamage(damage);

        if (currentShield > 0)
        {
            int blockedDamage = Mathf.Min(currentShield, damage);
            currentShield -= blockedDamage;
            damage -= blockedDamage;
            Debug.Log($"{unitName}의 보호막이 {blockedDamage}의 피해를 막았습니다! [남은 보호막: {currentShield}]");
        }

        if (damage <= 0)
        {
            Debug.Log($"{unitName}은(는) 보호막으로 모든 피해를 막았다! {Status}");
            OnDefend?.Invoke();
            return;
        }

        currentHp -= damage;
        if (currentHp < 0) currentHp = 0;
        Debug.Log($"{unitName}은(는) {damage}의 피해를 입었다! {Status}");
        OnHit?.Invoke();
        CheckDeath();

        context.damageAmount = damage;
        context.timing = CombatEffectTiming.AfterDamageApplied;
        context.sourceUnit?.statusEffects?.TriggerEffects(context);
        if (context.sourceUnit != this)
            statusEffects?.TriggerEffects(context);
    }

    // 지정한 수치만큼 체력을 회복하는 함수
    public void Heal(int amount)
    {
        if (isDead) return; // 이미 사망한 유닛은 회복하지 않음

        currentHp += amount;
        if (currentHp > maxHp) currentHp = maxHp;
        
        Debug.Log($"{unitName}은(는) {amount}의 체력을 회복했다! {Status}");
    }

    // 모든 체력과 피로도를 완전히 회복하는 함수 (보상/휴식 스테이지에서 사용)
    public void FullHeal()
    {
        if (isDead) return;

        currentHp = maxHp;
        currentFatigue = maxFatigue;
        ClearTrackedFatigueSpent();
        currentShield = 0;
        Debug.Log($"{unitName}의 상태가 완전히 회복되었다! {Status}");
    }

    public void IncreaseMaxHp(int amount, bool healAmountAlso = true)
    {
        if (amount <= 0 || isDead) return;

        maxHp += amount;
        if (healAmountAlso) currentHp = Mathf.Min(maxHp, currentHp + amount);
        OnStatusChanged?.Invoke();
        Debug.Log($"{unitName}의 최대 체력이 {amount} 증가했다! {Status}");
    }

    public void IncreaseAttackPower(int amount)
    {
        if (amount <= 0 || isDead) return;

        attackPowerBonus += amount;
        OnStatusChanged?.Invoke();
        Debug.Log($"{unitName}의 공격 보너스가 {amount} 증가했다! [공격 보너스: {attackPowerBonus}]");
    }

    public void IncreaseDefensePower(int amount)
    {
        if (amount <= 0 || isDead) return;

        defensePowerBonus += amount;
        OnStatusChanged?.Invoke();
        Debug.Log($"{unitName}의 방어 보너스가 {amount} 증가했다! [방어 보너스: {defensePowerBonus}]");
    }

    public void IncreaseSpeed(int amount)
    {
        if (amount <= 0 || isDead) return;

        speed += amount;
        OnStatusChanged?.Invoke();
        Debug.Log($"{unitName}의 속도가 {amount} 증가했다! [속도: {speed}]");
    }

    public void AddShield(int amount)
    {
        if (amount <= 0 || isDead) return;

        currentShield += amount;
        Debug.Log($"{unitName}이(가) 보호막 {amount}을 획득했다! [현재 보호막: {currentShield}]");
    }

    public void AddPendingBattleShield(int amount)
    {
        if (amount <= 0 || isDead) return;

        pendingBattleShield += amount;
        Debug.Log($"{unitName}이(가) 다음 전투 보호막 {amount}을 예약했다! [예약 보호막: {pendingBattleShield}]");
    }

    public void ApplyPendingBattleStartEffects()
    {
        currentShield = 0;

        if (pendingBattleShield > 0)
        {
            AddShield(pendingBattleShield);
            Debug.Log($"{unitName}의 다음 전투 시작 보호막이 적용되었다!");
            pendingBattleShield = 0;
        }
    }

    public void ResetCombatStateForNewBattle()
    {
        plannedAttackActions.Clear();
        plannedDefenseActions.Clear();
        isDefending = false;
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        currentFlow = rules.TurnResourceRule.GetStartingFlow(this);
        currentFatigue = maxFatigue;
        ClearTrackedFatigueSpent();
    }

    public int GetPreviewValue(DeckAction action)
    {
        if (action == null) return 0;
        return action.currentCombatValue + GetActionValueBonus(action.Type);
    }

    private ActionInstance CreateActionInstance(DeckAction action)
    {
        ActionInstance instance = new ActionInstance(action);
        instance.currentValue += GetActionValueBonus(action.Type);
        return instance;
    }

    private int GetActionValueBonus(ActionType actionType)
    {
        return actionType == ActionType.Attack ? attackPowerBonus : defensePowerBonus;
    }

    public void CheckDeath()
    {
        if (currentHp <= 0 && !isDead)
        {
            isDead = true;
            Debug.Log($"{unitName} 사망! {Status}");
            OnDied?.Invoke(this);
        }
    }
}
