using System.Collections;
using UnityEngine;

/// <summary>
/// 전투 비주얼 재생을 전담하는 매니저입니다.
/// BattleManager.ExecuteTurnLogic()이 생성한 TurnResult를 받아
/// 캐릭터 비주얼, 카메라 워킹, UI 텍스트를 코루틴으로 순차 재생합니다.
/// </summary>
public class BattleVisualManager : MonoBehaviour
{
    [Header("비주얼 타이밍 설정")]
    [Tooltip("공방 사이클 사이의 딜레이 (초)")]
    public float actionCycleDelay = 0.5f;

    [Header("참조")]
    [SerializeField] private BattleCameraController battleCameraController;

    // ── 비주얼 재생 상태 이벤트 ──
    /// <summary>비주얼 재생이 시작될 때 발생. UI는 이 시점부터 OnStatusChanged를 무시해야 합니다.</summary>
    public event System.Action OnVisualsStarted;
    /// <summary>비주얼 재생이 완전히 종료된 후 발생. UI는 실제 Unit 값으로 동기화해야 합니다.</summary>
    public event System.Action OnVisualsEnded;
    /// <summary>비주얼 이벤트 하나가 재생될 때 발생. 해당 시점의 스냅샷 데이터를 포함합니다.</summary>
    public event System.Action<VisualEvent> OnVisualStatusUpdate;

    /// <summary>
    /// 비주얼 모드(NotifyVisualsStarting ~ OnVisualsEnded) 중인지 여부입니다.
    /// </summary>
    public bool IsInVisualMode { get; private set; }

    /// <summary>
    /// 외부에서 필요 시 참조를 재설정할 때 사용합니다.
    /// </summary>
    public void SetCameraController(BattleCameraController controller)
    {
        battleCameraController = controller;
    }

    /// <summary>
    /// 유닛의 비주얼 상태를 Idle로 설정합니다.
    /// </summary>
    public void SetUnitIdle(Unit unit)
    {
        if (unit != null && unit.unitVisual != null)
            unit.unitVisual.SetState(UnitVisualState.Idle);
    }

    /// <summary>
    /// 비주얼 모드를 끝내고 OnVisualsEnded 를 한 번만 발행합니다.
    /// </summary>
    private void EndVisualMode()
    {
        if (!IsInVisualMode)
            return;

        IsInVisualMode = false;
        OnVisualsEnded?.Invoke();
    }

    /// <summary>
    /// 재생 도중 오브젝트가 꺼지면(전투 종료, 화면 전환 등) 코루틴이 끝까지 돌지 못하므로
    /// 종료 신호를 대신 보내 UI가 비주얼 모드에 갇히지 않게 합니다.
    /// </summary>
    private void OnDisable()
    {
        EndVisualMode();
    }

    /// <summary>
    /// 로직 실행 직전에 호출하여, UI에 비주얼 모드 진입을 알립니다.
    /// ExecuteTurnLogic 중 OnStatusChanged로 UI가 최종값으로 점프하는 것을 방지합니다.
    /// </summary>
    public void NotifyVisualsStarting()
    {
        IsInVisualMode = true;
        OnVisualsStarted?.Invoke();
    }

    /// <summary>
    /// ExecuteTurnLogic의 결과(TurnResult)를 코루틴으로 순차 재생합니다.
    /// 캐릭터 비주얼, 카메라 워킹, UI 텍스트를 이 단계에서 갱신합니다.
    /// </summary>
    public IEnumerator PlayTurnVisuals(TurnResult result)
    {
        foreach (VisualEvent evt in result.events)
        {
            // 각 이벤트마다 UI 갱신용 스냅샷 브로드캐스트
            OnVisualStatusUpdate?.Invoke(evt);

            switch (evt.type)
            {
                case VisualEventType.Attack:
                    BroadcastDebugText(evt.message);
                    if (evt.sourceUnit?.unitVisual != null)
                        evt.sourceUnit.unitVisual.SetState(UnitVisualState.Attack);
                    if (battleCameraController != null)
                        battleCameraController.PlayVisualAttack();
                    yield return null;
                    break;

                case VisualEventType.Defend:
                    BroadcastDebugText(evt.message);
                    if (evt.sourceUnit?.unitVisual != null && !evt.sourceUnit.unitVisual.DefendOnResultOnly)
                        evt.sourceUnit.unitVisual.SetState(UnitVisualState.Defend);
                    yield return null;
                    break;

                case VisualEventType.DefenseSucceeded:
                    if (evt.targetUnit?.unitVisual != null && evt.targetUnit.unitVisual.DefendOnResultOnly)
                    {
                        evt.targetUnit.unitVisual.SetState(UnitVisualState.Defend);
                        yield return null;
                    }
                    break;

                case VisualEventType.NoDefense:
                    BroadcastDebugText(evt.message);
                    yield return null;
                    break;

                case VisualEventType.DamageDealt:
                    BroadcastDebugText(evt.message);
                    if (evt.targetUnit?.unitVisual != null)
                        evt.targetUnit.unitVisual.SetState(UnitVisualState.Hit);
                    if (battleCameraController != null)
                        battleCameraController.PlayVisualHit();
                    yield return null;
                    break;

                case VisualEventType.FlowLost:
                    BroadcastDebugText(evt.message);
                    yield return null;
                    break;

                case VisualEventType.Draw:
                    BroadcastDebugText(evt.message);
                    if (evt.targetUnit?.unitVisual != null)
                        evt.targetUnit.unitVisual.SetState(UnitVisualState.Defend);
                    yield return null;
                    break;

                case VisualEventType.FatigueExhausted:
                case VisualEventType.FlowDepleted:
                case VisualEventType.TargetDead:
                    BroadcastDebugText(evt.message);
                    yield return null;
                    break;

                case VisualEventType.ActionCycleEnd:
                    yield return new WaitForSeconds(actionCycleDelay);
                    break;

                case VisualEventType.Message:
                    if (!string.IsNullOrEmpty(evt.message))
                        BroadcastDebugText(evt.message);
                    yield return null;
                    break;
            }
        }

        // 비주얼 재생 완전 종료 → UI를 실제 Unit 값으로 동기화
        EndVisualMode();
    }

    /// <summary>
    /// BattleManager의 UpdateDebugText를 경유하여 UI 텍스트를 갱신합니다.
    /// </summary>
    private void BroadcastDebugText(string message)
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.UpdateDebugText(message);
    }
}
