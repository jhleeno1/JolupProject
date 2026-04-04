using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 프리팹을 활용한 범용 오브젝트 풀 매니저입니다.
/// 이펙트 등의 인스턴스를 관리하고 재생 후 자동으로 딕셔너리에 반환합니다.
/// </summary>
public class PoolManager : Singleton<PoolManager>
{
    private Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();

    /// <summary>
    /// 지정된 위치와 부모에 프리팹을 스폰합니다.
    /// autoReturnTime이 0보다 크면, 지정된 시간 후 자동으로 풀로 반환(비활성화) 됩니다.
    /// 기본적으로 부모는 null (월드 포지션) 입니다.
    /// </summary>
    public GameObject Spawn(GameObject prefab, Vector3 position, Transform parent = null, float autoReturnTime = 2f)
    {
        if (prefab == null) return null;

        string tag = prefab.name;

        if (!poolDictionary.ContainsKey(tag))
        {
            poolDictionary[tag] = new Queue<GameObject>();
        }

        GameObject objToSpawn = null;

        if (poolDictionary[tag].Count > 0)
        {
            objToSpawn = poolDictionary[tag].Dequeue();
            // 씬에서 삭제된 missing 객체 걸러내기
            while (objToSpawn == null && poolDictionary[tag].Count > 0)
            {
                objToSpawn = poolDictionary[tag].Dequeue();
            }
        }

        if (objToSpawn == null)
        {
            objToSpawn = Instantiate(prefab);
            objToSpawn.name = prefab.name;
        }

        // 부모 설정 (parent가 null이면 최상위 월드 포지션)
        objToSpawn.transform.SetParent(parent);
        objToSpawn.transform.position = position;
        
        objToSpawn.transform.rotation = prefab.transform.rotation;
        objToSpawn.transform.localScale = prefab.transform.localScale;

        objToSpawn.SetActive(true);

        // 일정 시간 후 자동 반환 처리
        if (autoReturnTime > 0f)
        {
            StartCoroutine(ReturnToPoolRoutine(objToSpawn, tag, autoReturnTime));
        }

        return objToSpawn;
    }

    private IEnumerator ReturnToPoolRoutine(GameObject obj, string tag, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (obj != null && obj.activeSelf)
        {
            ReturnToPool(obj, tag);
        }
    }

    /// <summary>
    /// 재생이 끝난 오브젝트를 수동으로 풀에 반환할 때 사용합니다.
    /// </summary>
    public void ReturnToPool(GameObject obj, string tag)
    {
        if (obj == null) return;
        
        obj.SetActive(false);
        obj.transform.SetParent(this.transform);

        if (!poolDictionary.ContainsKey(tag))
        {
            poolDictionary[tag] = new Queue<GameObject>();
        }

        poolDictionary[tag].Enqueue(obj);
    }
}
