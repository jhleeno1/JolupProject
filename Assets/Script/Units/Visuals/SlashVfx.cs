using UnityEngine;
using UnityEngine.VFX;

/// <summary>
/// 검격 VFX Graph(SlashSweep.vfx)를 공격한 유닛에 맞춰 배치하고 재생합니다.
///
/// 칼끝이 지나가는 궤적·타이밍·임팩트는 모두 그래프 안에서 처리됩니다.
///   - 궤적: Position Sequential(Circle)로 기울어진 3D 원 위에 순서대로 입자를 놓고 파티클 스트립으로 이어 그립니다.
///           일정 시간 동안 일정 속도로 생성되므로 칼끝이 원을 따라 진행하고, 오래된 꼬리부터 가늘어지며 사라집니다.
///   - 가림: 원의 왼쪽 절반은 캐릭터 뒤(z > 0)를 지나갑니다. 유닛 스프라이트가 깊이를 쓰고(STS/Sprite Depth Write)
///           이펙트 카메라가 그 깊이를 유지하므로, 스프라이트 뒤를 지나는 픽셀만 자연스럽게 가려집니다.
///
/// 이 컴포넌트는 그래프 좌표(유닛 키 = 1, 원점 = 가슴 높이)를 실제 유닛 위치·크기·방향에 맞추는 일만 합니다.
/// </summary>
public enum SlashVfxAnchor
{
    /// <summary>스프라이트 중심 기준 (베기: 몸을 감싸는 궤적)</summary>
    BodyCenter,
    /// <summary>스프라이트의 앞쪽 끝 기준 (찌르기: 칼끝)</summary>
    FrontEdge,
}

[DisallowMultipleComponent]
[RequireComponent(typeof(VisualEffect))]
public class SlashVfx : MonoBehaviour
{
    [Header("Placement")]
    [Tooltip("가장 가까운 유닛의 스프라이트 크기에 맞춰 위치와 크기를 자동으로 정합니다.")]
    [SerializeField] private bool autoPlaceFromUnit = true;
    [Tooltip("BodyCenter: 스프라이트 중심 기준(베기) / FrontEdge: 상대 쪽 스프라이트 끝 기준(찌르기 칼끝)")]
    [SerializeField] private SlashVfxAnchor anchor = SlashVfxAnchor.BodyCenter;
    [Tooltip("궤적 중심 높이(유닛 발밑 기준, 키 대비 비율)입니다.")]
    [SerializeField] private float heightRatio = 0.55f;
    [Tooltip("궤적 중심을 상대 방향으로 옮기는 비율(키 대비)입니다.")]
    [SerializeField] private float forwardRatio = 0f;
    [Tooltip("궤적 전체 크기 배율입니다. 1이면 그래프 좌표 1 = 유닛 키입니다.")]
    [SerializeField] private float sizeRatio = 1f;
    [SerializeField] private Vector2 fallbackOffset = new Vector2(0f, 2.6f);
    [SerializeField] private float fallbackSize = 5f;

    [Header("Playback")]
    [SerializeField] private string playEventName = "OnPlay";
    [Tooltip("재생 속도 배율입니다. 2면 이펙트 전체가 두 배 빠르게(절반 시간에) 재생됩니다.")]
    [SerializeField, Min(0.01f)] private float playRate = 1f;

    private VisualEffect vfx;
    private bool placed;

    private void Awake()
    {
        vfx = GetComponent<VisualEffect>();
    }

    private void OnEnable()
    {
        // 처음 생성될 때는 Instantiate 안에서 OnEnable이 먼저 불리고 그 뒤에 풀 매니저가 위치를 정합니다.
        // 그래서 배치와 재생은 첫 Update로 미룹니다. (프리팹의 Initial Event는 비워 두었습니다)
        placed = false;
    }

    /// <summary>다음 프레임에 현재 유닛 포즈 기준으로 다시 배치하고 처음부터 재생합니다.</summary>
    public void Replay()
    {
        placed = false;
    }

    private void Update()
    {
        if (placed || vfx == null)
            return;

        placed = true;
        Place();
        vfx.playRate = playRate;
        vfx.Reinit();
        vfx.SendEvent(playEventName);
    }

    private void Place()
    {
        Vector3 origin = transform.position;
        float facing = 1f;
        float size = fallbackSize;
        Vector3 position = origin + new Vector3(fallbackOffset.x, fallbackOffset.y, 0f);

        float averageX = 0f;
        int count = 0;
        UnitVisual owner = autoPlaceFromUnit ? FindNearestUnitVisual(origin, out averageX, out count) : null;
        if (owner != null)
        {
            // 다른 유닛들이 있는 쪽(전장 가운데 쪽)을 바라봅니다.
            if (count > 1)
                facing = owner.transform.position.x <= averageX ? 1f : -1f;

            if (TryGetSpriteBounds(owner, out Bounds bounds))
            {
                float height = bounds.size.y;
                size = height * sizeRatio;
                float baseX = anchor == SlashVfxAnchor.FrontEdge
                    ? (facing > 0f ? bounds.max.x : bounds.min.x)
                    : bounds.center.x;
                position = new Vector3(
                    baseX + facing * height * forwardRatio,
                    bounds.min.y + height * heightRatio,
                    owner.transform.position.z);
            }
            else
            {
                position = origin + new Vector3(fallbackOffset.x * facing, fallbackOffset.y, 0f);
            }
        }

        transform.position = position;
        transform.rotation = Quaternion.identity;
        // 그래프는 로컬 공간이므로 X를 뒤집으면 궤적 방향도 뒤집힙니다. Z(앞뒤)는 그대로라 가림은 유지됩니다.
        transform.localScale = new Vector3(size * facing, size, size);
    }

    private static UnitVisual FindNearestUnitVisual(Vector3 origin, out float averageX, out int count)
    {
        UnitVisual nearest = null;
        float best = float.PositiveInfinity;
        float sumX = 0f;
        count = 0;

        foreach (UnitVisual visual in FindObjectsByType<UnitVisual>(FindObjectsSortMode.None))
        {
            if (!visual.isActiveAndEnabled)
                continue;

            Vector3 p = visual.transform.position;
            sumX += p.x;
            count++;

            float d = (p - origin).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = visual;
            }
        }

        averageX = count > 0 ? sumX / count : 0f;
        return nearest;
    }

    private bool TryGetSpriteBounds(UnitVisual visual, out Bounds bounds)
    {
        bounds = default;
        bool found = false;

        foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null || sr.transform.IsChildOf(transform))
                continue;

            if (!found)
            {
                bounds = sr.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(sr.bounds);
            }
        }

        return found && bounds.size.y > 0.01f;
    }
}
