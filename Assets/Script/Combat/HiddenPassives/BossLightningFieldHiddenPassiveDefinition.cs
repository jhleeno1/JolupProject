using UnityEngine;

/// <summary>
/// 보스 번개 필드 숨겨진 패시브의 설정 에셋입니다.
/// 번개 필드 프리팹과 생성 위치를 보관하고 런타임 컴포넌트를 생성합니다.
/// </summary>
[CreateAssetMenu(fileName = "BossLightningFieldHiddenPassive", menuName = "ScriptableObjects/Hidden Passives/Boss Lightning Field")]
public class BossLightningFieldHiddenPassiveDefinition : HiddenPassiveDefinition
{
    /// <summary>
    /// 전투 중 맵에 배치할 번개 필드 오브젝트 프리팹입니다.
    /// </summary>
    [SerializeField] private GameObject lightningObjectPrefab;

    /// <summary>
    /// 번개 필드 오브젝트가 생성될 월드 좌표 목록입니다.
    /// </summary>
    [SerializeField]
    private Vector3[] spawnPositions =
    {
        new Vector3(-3f, 0f, 0f),
        new Vector3(0f, 0f, 0f),
        new Vector3(3f, 0f, 0f)
    };

    /// <summary>
    /// 번개 필드 런타임 컴포넌트를 생성하고 설정을 전달합니다.
    /// </summary>
    /// <param name="hostObject">런타임 컴포넌트를 추가할 호스트 오브젝트입니다.</param>
    /// <param name="owner">숨겨진 패시브를 보유한 유닛입니다.</param>
    /// <returns>생성된 번개 필드 런타임입니다.</returns>
    public override IHiddenPassiveRuntime CreateRuntime(GameObject hostObject, Unit owner)
    {
        if (hostObject == null || owner == null || lightningObjectPrefab == null || spawnPositions == null || spawnPositions.Length == 0)
            return null;

        BossLightningFieldHiddenPassive runtime = hostObject.AddComponent<BossLightningFieldHiddenPassive>();
        runtime.Activate(owner, lightningObjectPrefab, spawnPositions);
        return runtime;
    }
}
