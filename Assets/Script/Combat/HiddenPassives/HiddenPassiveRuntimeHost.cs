using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 중 유닛 데이터의 숨겨진 패시브 정의를 실행하고 생성된 런타임을 관리하는 호스트입니다.
/// 개별 패시브 런타임은 전투 시작 시 정의 에셋을 통해 이 호스트 오브젝트에 추가됩니다.
/// </summary>
public class HiddenPassiveRuntimeHost : MonoBehaviour
{
    /// <summary>
    /// 현재 전투에서 생성된 숨겨진 패시브 런타임 목록입니다.
    /// </summary>
    private readonly List<IHiddenPassiveRuntime> activeRuntimes = new List<IHiddenPassiveRuntime>();

    /// <summary>
    /// BattleManager 구독 완료 여부입니다.
    /// </summary>
    private bool isSubscribed;

    /// <summary>
    /// BattleManager 연결을 준비합니다.
    /// </summary>
    private void Awake()
    {
        StartCoroutine(SubscribeWhenBattleManagerReady());
    }

    /// <summary>
    /// 호스트가 비활성화될 때 이벤트 구독과 활성 런타임을 정리합니다.
    /// </summary>
    private void OnDisable()
    {
        UnsubscribeBattleEvents();
        DeactivateAll();
    }

    /// <summary>
    /// BattleManager 인스턴스가 준비되는 시점에 전투 이벤트를 구독합니다.
    /// </summary>
    /// <returns>코루틴 반복 제어자입니다.</returns>
    private IEnumerator SubscribeWhenBattleManagerReady()
    {
        while (BattleManager.Instance == null)
            yield return null;

        SubscribeBattleEvents();
    }

    /// <summary>
    /// BattleManager의 공개 전투 이벤트를 구독합니다.
    /// </summary>
    private void SubscribeBattleEvents()
    {
        if (isSubscribed || BattleManager.Instance == null)
            return;

        BattleManager.Instance.OnBattleStarted += HandleBattleStarted;
        BattleManager.Instance.OnUnitDied += HandleUnitDied;
        BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
        isSubscribed = true;
    }

    /// <summary>
    /// BattleManager의 공개 전투 이벤트 구독을 해제합니다.
    /// </summary>
    private void UnsubscribeBattleEvents()
    {
        if (!isSubscribed || BattleManager.Instance == null)
            return;

        BattleManager.Instance.OnBattleStarted -= HandleBattleStarted;
        BattleManager.Instance.OnUnitDied -= HandleUnitDied;
        BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
        isSubscribed = false;
    }

    /// <summary>
    /// 전투 시작 시 적 유닛들의 숨겨진 패시브 정의를 실행합니다.
    /// </summary>
    private void HandleBattleStarted()
    {
        DeactivateAll();

        if (BattleManager.Instance == null || BattleManager.Instance.field == null)
            return;

        foreach (Unit enemy in BattleManager.Instance.field.enemies)
        {
            CreateRuntimesForUnit(enemy);
        }
    }

    /// <summary>
    /// 사망한 유닛이 소유한 숨겨진 패시브 런타임을 정리합니다.
    /// </summary>
    /// <param name="deadUnit">사망한 유닛입니다.</param>
    private void HandleUnitDied(Unit deadUnit)
    {
        DeactivateRuntimesForOwner(deadUnit);
    }

    /// <summary>
    /// 전투 종료 시 모든 숨겨진 패시브 런타임을 정리합니다.
    /// </summary>
    /// <param name="hasAlly">전투 종료 시점의 아군 생존 여부입니다.</param>
    /// <param name="hasEnemy">전투 종료 시점의 적 생존 여부입니다.</param>
    private void HandleBattleEnded(bool hasAlly, bool hasEnemy)
    {
        DeactivateAll();
    }

    /// <summary>
    /// 지정된 유닛의 숨겨진 패시브 정의를 실행해 런타임을 생성합니다.
    /// </summary>
    /// <param name="unit">숨겨진 패시브 정의를 검사할 유닛입니다.</param>
    private void CreateRuntimesForUnit(Unit unit)
    {
        if (unit == null || unit.isDead || unit.unitData == null || unit.unitData.hiddenPassives == null)
            return;

        foreach (HiddenPassiveDefinition passiveDefinition in unit.unitData.hiddenPassives)
        {
            if (passiveDefinition == null)
                continue;

            IHiddenPassiveRuntime runtime = passiveDefinition.CreateRuntime(gameObject, unit);
            if (runtime != null)
                activeRuntimes.Add(runtime);
        }
    }

    /// <summary>
    /// 지정된 소유자와 연결된 숨겨진 패시브 런타임을 정리합니다.
    /// </summary>
    /// <param name="owner">정리 대상 패시브 소유 유닛입니다.</param>
    private void DeactivateRuntimesForOwner(Unit owner)
    {
        for (int i = activeRuntimes.Count - 1; i >= 0; i--)
        {
            IHiddenPassiveRuntime runtime = activeRuntimes[i];
            if (!IsRuntimeAlive(runtime))
            {
                activeRuntimes.RemoveAt(i);
                continue;
            }

            if (runtime == null || runtime.Owner != owner)
                continue;

            runtime.Deactivate();
            activeRuntimes.RemoveAt(i);
        }
    }

    /// <summary>
    /// 현재 활성화된 모든 숨겨진 패시브 런타임을 정리합니다.
    /// </summary>
    private void DeactivateAll()
    {
        foreach (IHiddenPassiveRuntime runtime in activeRuntimes)
        {
            if (IsRuntimeAlive(runtime))
                runtime.Deactivate();
        }

        activeRuntimes.Clear();
    }

    /// <summary>
    /// 런타임 컴포넌트 참조가 Unity 오브젝트로 유효한지 확인합니다.
    /// </summary>
    /// <param name="runtime">검사할 숨겨진 패시브 런타임입니다.</param>
    /// <returns>런타임 컴포넌트가 유효하면 true를 반환합니다.</returns>
    private bool IsRuntimeAlive(IHiddenPassiveRuntime runtime)
    {
        MonoBehaviour runtimeBehaviour = runtime as MonoBehaviour;
        return runtimeBehaviour != null;
    }
}
