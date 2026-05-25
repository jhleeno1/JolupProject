using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 번개 필드 숨겨진 패시브가 실행되는 동안 번개 필드 오브젝트를 유지하는 런타임 컴포넌트입니다.
/// 이 스크립트는 숨겨진 패시브 정의 에셋이 전투 시작 시 생성합니다.
/// </summary>
public class BossLightningFieldHiddenPassive : MonoBehaviour, IHiddenPassiveRuntime
{
    /// <summary>
    /// 현재 패시브 소유자로 추적 중인 적 유닛입니다.
    /// </summary>
    private Unit owner;

    /// <summary>
    /// 생성된 번개 필드 오브젝트 목록입니다.
    /// </summary>
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    /// <summary>
    /// 소유자 유효성을 주기적으로 확인하는 감시 코루틴입니다.
    /// </summary>
    private Coroutine ownerWatchRoutine;

    /// <summary>
    /// 패시브 소유 유닛입니다.
    /// </summary>
    public Unit Owner => owner;

    /// <summary>
    /// 패시브 소유 유닛과 정의 에셋 설정을 기준으로 번개 필드 오브젝트를 생성하고 감시를 시작합니다.
    /// </summary>
    /// <param name="owner">숨겨진 패시브를 보유한 유닛입니다.</param>
    /// <param name="lightningObjectPrefab">전투 맵에 생성할 번개 필드 오브젝트 프리팹입니다.</param>
    /// <param name="spawnPositions">번개 필드 오브젝트 생성 위치 목록입니다.</param>
    public void Activate(Unit owner, GameObject lightningObjectPrefab, IReadOnlyList<Vector3> spawnPositions)
    {
        this.owner = owner;

        if (lightningObjectPrefab == null)
        {
            Debug.LogWarning("[BossLightningFieldHiddenPassive] 번개 필드 오브젝트 프리팹 설정이 필요합니다.");
            return;
        }

        if (spawnPositions == null || spawnPositions.Count == 0)
        {
            Debug.LogWarning("[BossLightningFieldHiddenPassive] 번개 필드 오브젝트 생성 위치 설정이 필요합니다.");
            return;
        }

        foreach (Vector3 spawnPosition in spawnPositions)
        {
            GameObject spawnedObject = Instantiate(
                lightningObjectPrefab,
                spawnPosition,
                lightningObjectPrefab.transform.rotation);

            spawnedObjects.Add(spawnedObject);
        }

        ownerWatchRoutine = StartCoroutine(WatchOwnerRoutine());
    }

    /// <summary>
    /// 번개 필드 오브젝트와 소유자 감시 상태를 정리하고 런타임 컴포넌트를 제거합니다.
    /// </summary>
    public void Deactivate()
    {
        if (ownerWatchRoutine != null)
        {
            StopCoroutine(ownerWatchRoutine);
            ownerWatchRoutine = null;
        }

        foreach (GameObject spawnedObject in spawnedObjects)
        {
            if (spawnedObject != null)
                Destroy(spawnedObject);
        }

        spawnedObjects.Clear();
        owner = null;
        Destroy(this);
    }

    /// <summary>
    /// 런타임 컴포넌트가 파괴될 때 생성물을 정리합니다.
    /// </summary>
    private void OnDestroy()
    {
        foreach (GameObject spawnedObject in spawnedObjects)
        {
            if (spawnedObject != null)
                Destroy(spawnedObject);
        }

        spawnedObjects.Clear();
    }

    /// <summary>
    /// 소유자가 전투 필드에서 제거되거나 비활성화되는 흐름을 감지해 패시브를 정리합니다.
    /// </summary>
    /// <returns>코루틴 반복 제어자입니다.</returns>
    private IEnumerator WatchOwnerRoutine()
    {
        while (owner != null)
        {
            if (!IsOwnerStillPresent())
            {
                Deactivate();
                yield break;
            }

            yield return null;
        }
    }

    /// <summary>
    /// 현재 소유자가 전투 필드에서 유효하게 존재하는지 확인합니다.
    /// </summary>
    /// <returns>소유자가 전투 필드에 남아 있으면 true를 반환합니다.</returns>
    private bool IsOwnerStillPresent()
    {
        if (owner == null || owner.gameObject == null)
            return false;

        if (!owner.gameObject.activeInHierarchy || owner.isDead)
            return false;

        return BattleManager.Instance != null
            && BattleManager.Instance.field != null
            && BattleManager.Instance.field.enemies != null
            && BattleManager.Instance.field.enemies.Contains(owner);
    }
}
