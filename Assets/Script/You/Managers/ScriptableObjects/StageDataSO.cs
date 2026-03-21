using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewStageData", menuName = "Game/Stage Data")]
public class StageDataSO : ScriptableObject
{
    public string stageName;
    public Sprite stageBackground;
    public StageEffectSO stageHazard; 
    
    [Header("Enemy Pool")]
    public List<Unit_Enemy> enemyPrefabs; 
}