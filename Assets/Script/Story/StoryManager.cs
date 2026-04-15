/* ====================================================================
 * 스크립트명: StoryManager.cs
 * 역할: 런타임 스토리 환경 관리자. 유저의 현재 획득 플래그를 저장하고 이벤트들의 스위치를 올려주는 컨트롤 타워입니다.
 * 
 * [변수 역할]
 * - activeKeys: 현재 유저가 진행하며 플레이 도중 흭득한 스토리 키(진행 상태)들을 캐싱해두고 있는 장부(Dictionary).
 * - allStoryEvents: 게임에 존재하는 모든 스토리 이벤트(ScriptableObject) SO 에셋들의 총집합체 리스트.
 * - eventDependencyMap: 퍼포먼스 최적화의 핵심. 특정 키를 Key로 놓고, 그 키를 요구하는 이벤트들의 목록을 밸류(Value)로 걸어둔 역추적 장부. 
 * - eventQueue: 순차실행형(Queued) 이벤트들이 동시 발생했을 때, 줄을 세워두고 이전 것이 완전히 종료될 때까지 대기시키는 큐.
 * - IsEventRunning: 현재 큐가 멈춰있는지 아니면 뭔가 화면에서 틀어지고 있는 중인지 확인하는 락킹(Locking) 플래그.
 * 
 * [함수 역할]
 * - InitializeDependencies(): 게임 시작 시 O(N) 최적화를 위해 역색인 장부(DependencyMap)를 메모리에 세팅함.
 * - HasKey() / MatchKeyExact(): 다른 스크립트가 "현재 플레이어가 특정 Key를 얻은 상황인가?" 물어봤을 때 검사해주는 기능.
 * - AddStoryKey(key): [매우 중요] 외부 액션(몬스터 사망, 버튼 클릭)에 의해 플레이어에게 새로운 상태(Key)가 부여되는 유일한 통로. 들어오자마자 Map을 검사함.
 * - TryEnqueueEvent() / ExecuteNextInQueue(): 이벤트를 즉시 터뜨릴지 줄을 세울지 분배하고, 줄이 세워졌다면 앞부터 하나씩 꺼냄.
 * - ExecuteEventInternal(): 실제로 이벤트 객체의 Execute()를 발동시키는 종착지. 이벤트가 끝나면 1회성 완료 키를 획득시키는 마무리 작업 수행.
 * 
 * [새로운 요소를 추가/수정하려면?]
 * - Q. 이벤트를 발동시킬 트리거(발동처)를 늘리고 싶다면?
 *   => 매니저 하단의 `OnSceneEntered` 함수처럼 `public void OnBossKilled()` 같은 함수를 만들고, foreach를 통해 특정 triggerType인 이벤트들만 훑어서 TryEnqueueEvent()에 밀어넣도록 짜면 됩니다.
 * - Q. 세이브/로드를 구현하고 싶다면?
 *   => 게임 종료 직전 activeKeys 딕셔너리에 있는 모든 키의 문자열들을 List 혹은 JSON 직렬화하여 파일로 빼내면 됩니다. 게임을 켜면 반대로 읽어와 activeKeys 안에 넣어주면 됩니다!
 * ==================================================================== */

using System.Collections.Generic;
using UnityEngine;

namespace Global.Story
{
    public class StoryManager : MonoBehaviour
    {
        public static StoryManager Instance { get; private set; }

        [Header("Runtime State")]
        private Dictionary<string, StoryKey> activeKeys = new Dictionary<string, StoryKey>();

        [Header("Event Databases")]
        [SerializeField] private List<StoryEvent> allStoryEvents = new List<StoryEvent>();
        
        private Dictionary<string, List<StoryEvent>> eventDependencyMap = new Dictionary<string, List<StoryEvent>>();
        private Queue<StoryEvent> eventQueue = new Queue<StoryEvent>();
        public bool IsEventRunning { get; private set; } = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeDependencies();
        }

        #region Save / Load
        
        public IEnumerable<StoryKey> GetActiveKeys()
        {
            return activeKeys.Values;
        }

        public void InitializeFromLoad(List<StoryKey> loadedKeys)
        {
            activeKeys.Clear();
            if (loadedKeys != null)
            {
                foreach (var key in loadedKeys)
                {
                    activeKeys[key.Key] = key;
                }
            }
        }

        public void InitializeNewRun()
        {
            activeKeys.Clear();
        }

        #endregion

        private void InitializeDependencies()
        {
            foreach (var sEvent in allStoryEvents)
            {
                if (sEvent.triggerType == EventTriggerType.OnKeyAcquired)
                {
                    foreach (var requiredKey in sEvent.requiredKeys)
                    {
                        if (!eventDependencyMap.ContainsKey(requiredKey.Key))
                        {
                            eventDependencyMap[requiredKey.Key] = new List<StoryEvent>();
                        }
                        eventDependencyMap[requiredKey.Key].Add(sEvent);
                    }
                }
            }
        }

        #region 데이터 검증 로직 (Key Checks)

        public bool HasKey(string keyName)
        {
            return activeKeys.ContainsKey(keyName);
        }

        public bool MatchKeyExact(StoryKey conditionKey)
        {
            if (activeKeys.TryGetValue(conditionKey.Key, out StoryKey storedKey))
            {
                return storedKey.Equals(conditionKey);
            }
            return false;
        }

        #endregion

        #region 상태 변경 및 트리거 평가

        public void AddStoryKey(StoryKey key)
        {
            if (activeKeys.ContainsKey(key.Key))
            {
                activeKeys[key.Key] = key; // Update
            }
            else
            {
                activeKeys.Add(key.Key, key); // Add
            }

            Debug.Log($"[StoryManager] Key Added: {key.Key}");

            if (eventDependencyMap.TryGetValue(key.Key, out var relatedEvents))
            {
                foreach (var sEvent in relatedEvents)
                {
                    if (sEvent.CanExecute(this)) 
                    {
                        TryEnqueueEvent(sEvent);
                    }
                }
            }
        }

        #endregion

        #region 이벤트 실행 파이프라인

        public void TryEnqueueEvent(StoryEvent storyEvent)
        {
            if (storyEvent.executionMode == EventExecutionMode.Immediate)
            {
                ExecuteEventInternal(storyEvent);
            }
            else
            {
                eventQueue.Enqueue(storyEvent);
                ExecuteNextInQueue();
            }
        }

        private void ExecuteNextInQueue()
        {
            if (IsEventRunning || eventQueue.Count == 0) return;

            var nextEvent = eventQueue.Dequeue();
            IsEventRunning = true;
            ExecuteEventInternal(nextEvent);
        }

        private void ExecuteEventInternal(StoryEvent storyEvent)
        {
            storyEvent.Execute(onComplete: () => 
            {
                if (storyEvent.isOneTimeEvent && !string.IsNullOrEmpty(storyEvent.eventID))
                {
                    AddStoryKey(new StoryKey($"{storyEvent.eventID}_Done", "true"));
                }

                if (storyEvent.executionMode == EventExecutionMode.Queued)
                {
                    IsEventRunning = false;
                    ExecuteNextInQueue(); 
                }
            });
        }

        #endregion

        #region 외부 트리거 매핑

        public void OnSceneEntered(string sceneName)
        {
            foreach (var sEvent in allStoryEvents)
            {
                if (sEvent.triggerType == EventTriggerType.OnSceneLoad && sEvent.CanExecute(this))
                {
                    TryEnqueueEvent(sEvent);
                }
            }
        }

        #endregion
    }
}
