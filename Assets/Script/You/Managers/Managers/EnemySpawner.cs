using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;
    private List<Unit_Enemy> currentActiveEnemies = new List<Unit_Enemy>();

    public List<Unit_Enemy> SpawnEnemiesForRound(StageDataSO stageData)
    {
        ClearPreviousEnemies();

        foreach (Transform point in spawnPoints)
        {
            if (stageData.enemyPrefabs.Count == 0) continue;

            int randomIndex = Random.Range(0, stageData.enemyPrefabs.Count);
            Unit_Enemy prefab = stageData.enemyPrefabs[randomIndex];
            
            Unit_Enemy spawnedEnemy = Instantiate(prefab, point.position, Quaternion.identity);
            currentActiveEnemies.Add(spawnedEnemy);
        }

        return currentActiveEnemies;
    }

    private void ClearPreviousEnemies()
    {
        foreach (var enemy in currentActiveEnemies)
        {
            if (enemy != null) Destroy(enemy.gameObject); 
        }
        currentActiveEnemies.Clear();
    }
}