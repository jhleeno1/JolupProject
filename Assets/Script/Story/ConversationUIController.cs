using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace Global.Story
{
    /* ====================================================================
     * 스크립트명: ConversationUIController.cs
     * 역할: 대화 연출에 필요한 UI 요소(캐릭터 스프라이트, 위치 등)를 총괄하고,
     *       JSON 데이터로부터 받은 연출 명령(이벤트)을 실제 DOTween 애니메이션으로 변환하여 실행하는 컨트롤러.
     *
     * [기능 설명]
     * - 캐릭터 동적 생성: 대화에 필요한 캐릭터 이미지를 동적으로 생성하고 관리(Pool)합니다.
     * - 위치 관리: Enum과 인스펙터에서 지정한 Transform을 기반으로 캐릭터의 위치를 관리합니다.
     * - 이벤트 실행: 리플렉션을 이용해 'ConversationEvent_[이름]' 형식의 스크립트를 찾아 연출을 실행합니다.
     * - 다중/동시 연출: 한 대사에서 여러 연출이 동시에 실행될 수 있으며, 클릭 시 모든 연출을 한번에 스킵할 수 있습니다.
     *
     * [외부에서 조작 시 사용법]
     * - ConversationManager가 이 컨트롤러의 참조를 들고, 대사(DialogueLine)가 바뀔 때마다 PlayEvents()를 호출합니다.
     * - 유니티 에디터:
     *   1. 대화용 캔버스에 이 스크립트를 부착합니다.
     *   2. Screen Rect에 화면 전체를 감싸는 최상위 UI Panel을 연결합니다.
     *   3. Character Container에 동적으로 생성될 캐릭터 이미지들의 부모가 될 빈 RectTransform을 연결합니다.
     *   4. Position Mappings 리스트에 캐릭터를 배치할 위치(Enum)와 해당 위치를 나타내는 RectTransform들을 연결합니다.
     * ==================================================================== */
    public enum CharacterPosition
    {
        OffscreenLeft,
        FarLeft,
        Left,
        Center,
        Right,
        FarRight,
        OffscreenRight
    }

    [System.Serializable]
    public class PositionMapping
    {
        public CharacterPosition position;
        public RectTransform targetTransform;
    }

    [System.Serializable]
    public class CharacterSpriteMapping
    {
        public string spriteName;
        public Sprite sprite;
    }

    public class ConversationUIController : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("화면 전체를 감싸는 최상위 부모 UI 패널 (화면 흔들림, 전체 이동 등 다목적 화면 연출의 기준점)")]
        public RectTransform screenRect;
        
        [Tooltip("화면 전체의 투명도를 조절하는 캔버스 그룹 (암전, 페이드 인/아웃, 전체 투명화 등 화면 알파값 연출 대상)")]
        public CanvasGroup screenCanvasGroup;
        
        [Header("Positioning")]
        [Tooltip("미리 정의된 위치 이름과 실제 RectTransform을 연결합니다.")]
        public List<PositionMapping> positionMappings = new List<PositionMapping>();

        [Tooltip("캐릭터 스프라이트들이 동적으로 생성될 부모 컨테이너")]
        public RectTransform characterContainer;

        [Header("Character Sprites")]
        [Tooltip("인스펙터에서 미리 할당할 캐릭터 스프라이트 매핑")]
        public List<CharacterSpriteMapping> spriteMappings = new List<CharacterSpriteMapping>();

        // 현재 재생 중인 다중 연출을 추적하기 위한 리스트
        private List<Tween> activeTweens = new List<Tween>();
        private Vector2 screenDefaultPos;

        // 스폰된 캐릭터 이미지들을 스프라이트 이름으로 추적
        private Dictionary<string, Image> characterImages = new Dictionary<string, Image>();

        // 인스펙터에서 지정한 위치들을 빠르게 찾기 위한 캐시
        private Dictionary<CharacterPosition, Vector2> positionCache = new Dictionary<CharacterPosition, Vector2>();

        // 스프라이트 이름으로 빠르게 찾기 위한 캐시
        private Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        // 이벤트 이름과 해당 실행 클래스를 매핑하는 딕셔너리
        private Dictionary<string, IConversationUIEvent> eventHandlers = new Dictionary<string, IConversationUIEvent>();

        private void Awake()
        {
            if (screenRect != null) screenDefaultPos = screenRect.anchoredPosition;

            // GetComponent 호출을 피하기 위해 Awake 시점에 미리 변수로 캐싱/생성합니다.
            if (screenCanvasGroup == null && screenRect != null)
            {
                screenCanvasGroup = screenRect.GetComponent<CanvasGroup>();
                if (screenCanvasGroup == null)
                {
                    screenCanvasGroup = screenRect.gameObject.AddComponent<CanvasGroup>();
                }
            }

            // 인스펙터에서 설정된 위치 매핑 정보를 캐시합니다.
            foreach (var mapping in positionMappings)
            {
                if (mapping.targetTransform != null)
                {
                    // 앵커를 통해 위치를 지정했을 경우 anchoredPosition이 (0,0)일 수 있으므로,
                    // 실제 월드 좌표를 characterContainer 기준의 로컬 좌표로 변환하여 저장합니다.
                    Vector3 localPos = characterContainer != null 
                        ? characterContainer.InverseTransformPoint(mapping.targetTransform.position)
                        : mapping.targetTransform.localPosition;
                    positionCache[mapping.position] = localPos;
                }
            }

            // 인스펙터에서 설정된 스프라이트 매핑 정보를 캐시합니다.
            foreach (var mapping in spriteMappings)
            {
                if (!string.IsNullOrEmpty(mapping.spriteName) && mapping.sprite != null)
                {
                    spriteCache[mapping.spriteName] = mapping.sprite;
                }
            }
        }

        /// <summary>
        /// 위치 이름에 따른 실제 Vector2 앵커 좌표를 반환합니다.
        /// </summary>
        public Vector2 GetPositionVector(string positionStr)
        {
            // 1. Enum으로 먼저 파싱 시도 (대소문자 무시)
            if (System.Enum.TryParse<CharacterPosition>(positionStr, true, out CharacterPosition posEnum))
            {
                if (positionCache.TryGetValue(posEnum, out Vector2 cachedPos))
                {
                    return cachedPos;
                }
                Debug.LogWarning($"[ConversationUI] 위치 '{positionStr}'가 Enum에 정의되었지만, 인스펙터에 매핑되지 않았습니다.");
            }

            // 2. "x,y" 형식의 직접 좌표 파싱 시도
            string[] pos = positionStr.Split(',');
            if (pos.Length == 2 && float.TryParse(pos[0], out float x) && float.TryParse(pos[1], out float y))
                return new Vector2(x, y);

            // 실패 시 기본값(중앙) 반환
            if (positionCache.TryGetValue(CharacterPosition.Center, out Vector2 centerPos))
            {
                Debug.LogWarning($"[ConversationUI] 위치 '{positionStr}'를 파싱할 수 없습니다. 기본값인 'Center' 위치로 대체합니다.");
                return centerPos;
            }
            
            return Vector2.zero;
        }

        /// <summary>
        /// 이름에 해당하는 캐릭터 이미지를 찾거나 새로 생성하여 반환합니다.
        /// </summary>
        public Image GetOrSpawnCharacter(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return null;
            
            if (characterImages.TryGetValue(spriteName, out Image existingImg))
                return existingImg;

            if (characterContainer == null)
            {
                Debug.LogWarning("[ConversationUI] characterContainer가 할당되지 않았습니다.");
                return null;
            }

            GameObject go = new GameObject($"Char_{spriteName}");
            go.transform.SetParent(characterContainer, false);
            
            Image newImage = go.AddComponent<Image>();
            newImage.rectTransform.anchoredPosition = Vector2.zero;

            if (spriteCache.TryGetValue(spriteName, out Sprite sp))
            {
                newImage.sprite = sp;
                newImage.SetNativeSize(); // 원본 비율 적용
            }
            else
            {
                Debug.LogWarning($"[ConversationUI] '{spriteName}' 스프라이트를 인스펙터 매핑에서 찾을 수 없습니다.");
            }

            characterImages[spriteName] = newImage;
            return newImage;
        }

        /// <summary>
        /// 하위 호환용 단일 스프라이트 표출 (단, 다른 캐릭터를 가리지 않음)
        /// </summary>
        public void ShowSprite(string spriteName)
        {
            Image img = GetOrSpawnCharacter(spriteName);
            if (img != null)
            {
                img.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// 전달받은 다중 이벤트 리스트를 순회하며 모두 비동기 실행합니다.
        /// </summary>
        public void PlayEvents(List<DialogueCommand> commands)
        {
            CompleteAllEvents(); // 이전 연출을 모두 완료 및 리스트 비우기

            if (commands == null || commands.Count == 0) return;

            foreach (var cmd in commands)
            {
                Tween t = PlaySingleEvent(cmd.eventName, cmd.eventParam);
                if (t != null)
                {
                    activeTweens.Add(t);
                }
            }
        }

        private Tween PlaySingleEvent(string eventName, string param)
        {
            if (string.IsNullOrEmpty(eventName)) return null;

            // 1. 딕셔너리에 이미 생성된 핸들러가 있는지 확인 (성능 최적화용 캐싱)
            if (eventHandlers.TryGetValue(eventName, out IConversationUIEvent handler))
            {
                return handler.Execute(this, param);
            }

            // 2. 캐싱된 객체가 없다면, 리플렉션을 통해 규칙에 맞는 클래스(예: ConversationEvent_ShakeScreen)를 검색하여 생성
            string className = $"Global.Story.ConversationEvent_{eventName}";
            System.Type type = System.Type.GetType(className);

            if (type != null && typeof(IConversationUIEvent).IsAssignableFrom(type))
            {
                handler = System.Activator.CreateInstance(type) as IConversationUIEvent;
                eventHandlers[eventName] = handler; // 다음 호출부터는 생성 없이 꺼내 쓸 수 있도록 딕셔너리에 보관
                return handler.Execute(this, param);
            }

            Debug.LogWarning($"[ConversationUIController] 처리할 수 없는 이벤트입니다: {eventName} ({className} 스크립트를 찾을 수 없음)");
            return null;
        }

        /// <summary>
        /// 하나라도 연출이 진행 중인지 확인합니다.
        /// </summary>
        public bool IsAnyEventPlaying()
        {
            foreach (var t in activeTweens)
            {
                if (t != null && t.IsActive() && !t.IsComplete()) return true;
            }
            return false;
        }

        /// <summary>
        /// 현재 진행 중인 모든 연출을 즉시 스킵/완료 상태로 만듭니다.
        /// </summary>
        public void CompleteAllEvents()
        {
            foreach (var t in activeTweens)
            {
                if (t != null && t.IsActive() && !t.IsComplete())
                {
                    t.Complete();
                }
            }
            activeTweens.Clear();
        }

        /// <summary>
        /// UI 캔버스 위치를 기본값으로 되돌립니다.
        /// </summary>
        public void ResetUI()
        {
            CompleteAllEvents();
            if (screenRect != null) screenRect.anchoredPosition = screenDefaultPos;
            if (screenCanvasGroup != null) screenCanvasGroup.alpha = 1f;
            
            foreach (var img in characterImages.Values)
            {
                if (img != null) img.gameObject.SetActive(false);
            }
        }
    }
}
