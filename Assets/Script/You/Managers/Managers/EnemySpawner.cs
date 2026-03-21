using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;
    private List<Enemy_You> currentActiveEnemies = new List<Enemy_You>();

    public List<Enemy_You> SpawnEnemiesForRound(StageDataSO stageData)
    {
        ClearPreviousEnemies();

        foreach (Transform point in spawnPoints)
        {
            if (stageData.enemyPrefabs.Count == 0) continue;

            int randomIndex = Random.Range(0, stageData.enemyPrefabs.Count);
            Enemy_You prefab = stageData.enemyPrefabs[randomIndex];
            
            Enemy_You spawnedEnemy = Instantiate(prefab, point.position, Quaternion.identity);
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