using UnityEngine;

/// <summary>
/// MonoBehaviour 기반의 제네릭 싱글톤 클래스입니다.
/// 각 매니저나 UI 시스템 클래스에서 이 클래스를 상속받아 사용하면 싱글톤 구현 코드를 중복 작성할 필요가 없습니다.
/// 사용 예: public class GameManager : Singleton<GameManager> { ... }
/// </summary>
public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<T>();
                if (_instance == null)
                {
                    GameObject obj = new GameObject(typeof(T).Name);
                    _instance = obj.AddComponent<T>();
                }
            }
            return _instance;
        }
    }

    protected virtual void Awake()
    {
        if (_instance == null)
        {
            _instance = this as T;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
}