using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private PlayerStateManager playerState;
    [SerializeField] private SpriteRenderer backgroundRenderer;

    [Header("Stage Progression")]
    [Tooltip("인덱스 0: 1~10R, 인덱스 1: 11~20R...")]
    [SerializeField] private List<StageDataSO> stageProgression;

    private StageDataSO currentStageData;
    private List<Enemy_You> currentEnemies;

    /// <summary>
    /// [API] 라운드 시작 전 호출: 스테이지를 갱신하고 새로운 적을 셋업합니다.
    /// </summary>
    public void PrepareNextRound(int currentRound)
    {
        // 10라운드 단위로 스테이지 인덱스 계산 (1~10 -> 0, 11~20 -> 1)
        int stageIndex = (currentRound - 1) / 10;
        stageIndex = Mathf.Clamp(stageIndex, 0, stageProgression.Count - 1);

        UpdateStageTheme(stageProgression[stageIndex]);
        
        // 적 스폰
        currentEnemies = enemySpawner.SpawnEnemiesForRound(currentStageData);
        
        Debug.Log($"[StageManager] {currentRound}라운드 준비 완료. 현재 테마: {currentStageData.stageName}");
    }

    /// <summary>
    /// [API] 라운드 종료(혹은 턴 종료) 시 호출: 스테이지 고유의 환경 효과를 발동합니다.
    /// </summary>
    public void ApplyStageHazards()
    {
        if (currentStageData != null && currentStageData.stageHazard != null)
        {
            currentStageData.stageHazard.ApplyEffect(playerState, currentEnemies);
        }
    }

    private void UpdateStageTheme(StageDataSO newStageData)
    {
        if (currentStageData == newStageData) return; // 이미 같은 스테이지면 무시

        currentStageData = newStageData;
        if (backgroundRenderer != null)
        {
            backgroundRenderer.sprite = currentStageData.stageBackground;
        }
        // TODO: BGM 변경 로직 등 추가
    }
}