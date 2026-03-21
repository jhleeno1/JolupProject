using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewStageData", menuName = "Game/Stage Data")]
public class StageDataSO : ScriptableObject
{
    public string stageName;
    public Sprite stageBackground;
    public StageEffectSO stageHazard; 
    
    [Header("Enemy Pool")]
    // 이 부분에 있던 오타를 완벽하게 고친 코드입니다.
    public List<Enemy_You> enemyPrefabs; 
}