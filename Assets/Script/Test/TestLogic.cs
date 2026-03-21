using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestLogic : MonoBehaviour
{
    public enum TurnState { None, PlayerTurn, EnemyTurn }
    public static TestLogic Instance { get; private set; }
    
    public BattleField field = new BattleField();

    public event System.Action<Unit> OnTurnStarted;
    public event System.Action<Unit> OnTurnEnded;
    public event System.Action<Unit> OnTargetSelected;
    public event System.Action<string> OnCombatLogUpdated;
    public event System.Action<Unit, Unit, bool> OnPlayerActionRequest;
    public event System.Action OnPlayerActionCompleted;

    public TurnState currentTurnState = TurnState.None;
    private bool isPlayerActionConfirmed = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // [에러 해결 1] StageManager가 호출할 수 있도록 public 선언된 StartBattle
    public void StartBattle()
    {
        StartCoroutine(BattleLoop());
    }

    // [에러 해결 2] StageManager가 접근할 수 있도록 public으로 변경된 UpdateDebugText
    public void UpdateDebugText(string message)
    {
        OnCombatLogUpdated?.Invoke(message);
    }

    IEnumerator BattleLoop()
    {
        Debug.Log("===== 전투 시작 =====");

        while (true)
        {
            List<Unit> aliveUnits = field.GetAllAliveUnits();
            bool hasAlly = aliveUnits.Exists(u => field.allies.Contains(u));
            bool hasEnemy = aliveUnits.Exists(u => field.enemies.Contains(u));

            // 승패 판정 후 StageManager에 결과 통보
            if (!hasAlly)
            {
                StageManager.Instance.GameOver();
                yield break; 
            }

            if (!hasEnemy)
            {
                StageManager.Instance.StageClear();
                yield break; 
            }

            aliveUnits.Sort((a, b) => b.speed.CompareTo(a.speed));

            foreach (Unit activeUnit in aliveUnits)
            {
                if (activeUnit.isDead) continue;

                currentTurnState = activeUnit.unitType == Unit.UnitType.Ally ? TurnState.PlayerTurn : TurnState.EnemyTurn;
                activeUnit.StartTurn();
                UpdateDebugText($"[{activeUnit.unitName}] Turn Started");
                OnTurnStarted?.Invoke(activeUnit);

                Unit target = GetTarget();
                if (target == null) 
                {
                    OnTurnEnded?.Invoke(activeUnit);
                    continue;
                }

                UpdateDebugText($"[{activeUnit.unitName}] targets [{target.unitName}]");
                target.isDefending = true;
                yield return null;
                OnTargetSelected?.Invoke(target);

                yield return WaitForPlayerAction(activeUnit, target);

                int actionIndex = 0;
                while (actionIndex < activeUnit.plannedAttackActions.Count)
                {
                    if (target.isDead)
                    {
                        UpdateDebugText($"[{target.unitName}] is Dead! Turn Ends.");
                        yield return null;
                        break;
                    }

                    ActionInstance atkInstance = activeUnit.plannedAttackActions[actionIndex];
                    atkInstance.TriggerOnExecuted(activeUnit, actionIndex);
                    
                    if (activeUnit.currentFatigue < atkInstance.currentCost)
                    {
                        UpdateDebugText($"[{activeUnit.unitName}] is exhausted! Turn Ends.");
                        yield return null;
                        break;
                    }

                    activeUnit.currentFatigue -= atkInstance.currentCost;
                    UpdateDebugText($"[{activeUnit.unitName}] Attacks! (Value: {atkInstance.currentValue})");
                    yield return null; 

                    ActionInstance defInstance = null;
                    if (actionIndex < target.plannedDefenseActions.Count)
                    {
                        ActionInstance plannedDef = target.plannedDefenseActions[actionIndex];
                        plannedDef.TriggerOnExecuted(target, actionIndex); 
                        if (target.currentFatigue >= plannedDef.currentCost)
                        {
                            target.currentFatigue -= plannedDef.currentCost;
                            defInstance = plannedDef;
                        }
                    }

                    int defValue = 0;
                    if (defInstance != null && defInstance.baseAction.type == ActionType.Defend)
                    {
                        defValue = defInstance.currentValue;
                        UpdateDebugText($"[{target.unitName}] Defends! (Value: {defValue})");
                        yield return null; 
                    }

                    if (atkInstance.currentValue > defValue)
                    {
                        int finalDamage = atkInstance.currentValue - defValue;
                        UpdateDebugText($"Attack succeeds! [{target.unitName}] takes {finalDamage} damage.");
                        yield return null;
                        target.TakeDamage(finalDamage);
                    }
                    else if (defValue > atkInstance.currentValue)
                    {
                        int sum = defValue + atkInstance.currentValue;
                        if (sum > 0)
                        {
                            int flowDamage = (defValue - atkInstance.currentValue) * 100 / sum;
                            activeUnit.currentFlow -= flowDamage;
                            UpdateDebugText($"Defense succeeds! [{activeUnit.unitName}] loses {flowDamage} Flow.");
                            yield return null;
                        }
                    }
                    else
                    {
                        UpdateDebugText($"Draw! No damage or Flow lost.");
                        yield return null;
                    }

                    if (activeUnit.currentFlow <= 0)
                    {
                        UpdateDebugText($"[{activeUnit.unitName}] Flow depleted! Turn Ends.");
                        yield return null;
                        break;
                    }

                    yield return new WaitForSeconds(0.5f); 
                    actionIndex++;
                }

                if (target != null) target.isDefending = false;
                UpdateDebugText($"[{activeUnit.unitName}] Turn Ended");
                OnTurnEnded?.Invoke(activeUnit);
                yield return null;
            }
        }
    }

    Unit GetTarget()
    {
        List<Unit> targetList = currentTurnState == TurnState.PlayerTurn ? field.enemies : field.allies;
        foreach (Unit u in targetList)
        {
            if (!u.isDead) return u;
        }
        return null;
    }

    public void ConfirmPlayerAction() => isPlayerActionConfirmed = true;

    IEnumerator WaitForPlayerAction(Unit activeUnit, Unit target)
    {
        if (currentTurnState != TurnState.PlayerTurn && target.unitType != Unit.UnitType.Ally)
            yield break;

        Unit playerUnit = currentTurnState == TurnState.PlayerTurn ? activeUnit : target;
        Unit enemyUnit = currentTurnState == TurnState.PlayerTurn ? target : activeUnit;
        bool isAttackTurn = currentTurnState == TurnState.PlayerTurn;
        
        string actionType = isAttackTurn ? "공격" : "수비";
        UpdateDebugText($"Select {actionType} actions, then press Execute");

        if (OnPlayerActionRequest != null)
        {
            isPlayerActionConfirmed = false;
            OnPlayerActionRequest.Invoke(playerUnit, enemyUnit, isAttackTurn);
            yield return new WaitUntil(() => isPlayerActionConfirmed);
            OnPlayerActionCompleted?.Invoke();
        }
    }
}