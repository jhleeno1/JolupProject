/* ====================================================================
 * 스크립트명: ConversationManager.cs
 * 역할: 게임 플레이 동안 대화 스크립트(JSON) 파일들을 메모리에 올려 파싱하고 관리하는 싱글톤 매니저.
 * 
 * [구조 및 기능]
 * - 싱글톤(Singleton) 패턴으로 씬이 넘어가도 파괴되지 않으며 전역적으로 호출 가능합니다.
 * - StreamingAssets 폴더 내부에 있는 JSON 대화 파일을 읽어와서 파싱(Parsing)합니다.
 * - 언어 변경(SetLanguage) 시, 현재 언어에 맞는 JSON 파일을 새로 로드합니다.
 * 
 * [변수 설명]
 * - Instance : 전역에서 매니저에 접근하기 위한 싱글톤 인스턴스.
 * - currentLanguage : 현재 설정된 대사 출력 언어(KO, EN 등). 초기값은 KO(한국어).
 * - dialogueDictionary : 대화ID(conversationID)를 키(Key) 값으로 하여, 해당 대화 내용을 즉시 꺼내보기 쉽게 저장하는 사전(Dictionary).
 * 
 * [함수 설명]
 * - Awake() : 싱글톤 초기화 및 게임 시작 시 LoadDialogues()를 호출해 기본 언어 스크립트 적재.
 * - SetLanguage() : 게임 옵션창 등에서 언어를 바꿨을 때 호출하면, 언어를 교체하고 파일을 다시 읽어옵니다.
 * - LoadDialogues() : PC나 모바일(Android 등) 환경에 맞추어 StreamingAssets에서 JSON을 읽어옵니다.
 * - StartConversation() : 스토리 이벤트가 매니저에게 실제 대화 시작을 요청하는 함수. (현재는 콘솔 테스트용 로그가 작성됨)
 * 
 * [외부에서의 사용법]
 * - 옵션 메뉴에서 언어 변경 시: ConversationManager.Instance.SetLanguage(ConversationManager.Language.EN);
 * - 특정 이벤트를 띄울 때: 
 *      ConversationManager.Instance.StartConversation("Talk_TEST_01", () => {
 *          // 대화가 완료된 후 실행될 콜백 (다음 이벤트 진행 등)
 *      });
 * ==================================================================== */

using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationManager : MonoBehaviour
    {
        // 전역 접근용 싱글톤 객체
        public static ConversationManager Instance { get; private set; }

        public enum Language { KO, EN }
        public Language currentLanguage = Language.KO;

        [Header("대화 UI 참조")]
        [Tooltip("대화 시 켜지고 꺼질 전체 오버레이 캔버스")]
        public GameObject dialogueCanvas;
        
        [Tooltip("화자 이름을 표시할 TextMeshPro")]
        public TMP_Text speakerNameText;
        
        [Tooltip("대사 내용을 표시할 TextMeshPro")]
        public TMP_Text dialogueText;

        [Tooltip("스프라이트 및 DOTween 연출을 전담할 컨트롤러")]
        public ConversationUIController uiController;

        // ID를 이용한 빠른 대화 검색을 위한 캐싱 딕셔너리
        private Dictionary<string, DialogueData> dialogueDictionary = new Dictionary<string, DialogueData>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 매니저가 처음 생성될 때, 설정된 언어를 바탕으로 JSON 읽기 시작
            LoadDialogues();
        }

        /// <summary>
        /// 다른 스크립트(UI 등)에서 인게임 언어를 바꾸고 싶을 때 호출합니다. 
        /// </summary>
        /// <param name="lang">바꾸고자 하는 언어 (KO, EN)</param>
        public void SetLanguage(Language lang)
        {
            currentLanguage = lang;
            LoadDialogues();
        }

        /// <summary>
        /// StreamingAssets 폴더에서 "Dialogue_[언어].json" 파일을 찾아 읽어옵니다.
        /// </summary>
        private void LoadDialogues()
        {
            dialogueDictionary.Clear();
            string fileName = $"Dialogue_{currentLanguage}.json";
            string filePath = Path.Combine(Application.streamingAssetsPath, "Dialogues", fileName);

            string jsonContent = "";

            // Android 빌드 환경(jar 압축 형태)일 경우를 대비해 WebRequest로 비동기 로딩을 시도합니다.
            if (filePath.Contains("://") || filePath.Contains(":///"))
            {
                StartCoroutine(LoadDialoguesCoroutine(filePath));
                return;
            }
            else
            {
                // PC 등 직접 파일 접근이 가능한 환경이면 동기(동시에)로 즉시 파일을 읽습니다.
                if (File.Exists(filePath))
                {
                    jsonContent = File.ReadAllText(filePath);
                    ParseJson(jsonContent);
                }
                else
                {
                    Debug.LogError($"[ConversationManager] JSON 파일을 찾을 수 없습니다: {filePath}");
                }
            }
        }

        private IEnumerator LoadDialoguesCoroutine(string uri)
        {
            using (UnityWebRequest webRequest = UnityWebRequest.Get(uri))
            {
                yield return webRequest.SendWebRequest();
                if (webRequest.result == UnityWebRequest.Result.Success)
                {
                    ParseJson(webRequest.downloadHandler.text);
                }
                else
                {
                    Debug.LogError($"[ConversationManager] JSON 로드 실패: {uri}");
                }
            }
        }

        /// <summary>
        /// 내부적으로 읽어들인 긴 JSON 텍스트를 구조체(리스트/클래스)로 파싱하여 딕셔너리에 분배합니다.
        /// </summary>
        private void ParseJson(string json)
        {
            try
            {
                DialogueDatabase db = JsonUtility.FromJson<DialogueDatabase>(json);
                if (db != null && db.conversations != null)
                {
                    foreach (var convo in db.conversations)
                    {
                        if (!dialogueDictionary.ContainsKey(convo.conversationID))
                        {
                            dialogueDictionary.Add(convo.conversationID, convo);
                        }
                    }
                    Debug.Log($"[ConversationManager] {currentLanguage} 언어 대화 데이터 {db.conversations.Count}개 로드 완료.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ConversationManager] JSON 파싱 에러: {e.Message}");
            }
        }

        private Coroutine conversationCoroutine;

        /// <summary>
        /// ID에 해당하는 대화 이벤트를 시작합니다. 
        /// 외부에선 이 함수를 호출해 실제 스토리를 출력시킵니다.
        /// </summary>
        /// <param name="conversationID">출력할 대화의 고유 ID</param>
        /// <param name="onDialogFinished">대화가 완전히 종료된 후 반드시 불려야 하는 후속 실행 콜백</param>
        public void StartConversation(string conversationID, System.Action onDialogFinished)
        {
            // 전달받은 ID가 딕셔너리 안에 존재하는지 체크합니다.
            if (dialogueDictionary.TryGetValue(conversationID, out DialogueData data))
            {
                if (conversationCoroutine != null)
                {
                    StopCoroutine(conversationCoroutine);
                }
                conversationCoroutine = StartCoroutine(ProcessConversationRoutine(data, conversationID, onDialogFinished));
            }
            else
            {
                Debug.LogWarning($"[ConversationManager] '{conversationID}'에 일치하는 대화 정보가 없습니다!");
                onDialogFinished?.Invoke();
            }
        }

        private IEnumerator ProcessConversationRoutine(DialogueData data, string conversationID, System.Action onDialogFinished)
        {
            // TODO: 실제 UI 시스템(캔버스 오브젝트들)이 만들어지면 이 부분을 UI 조작 코드로 조립해야 합니다.
            Debug.Log($"<color=cyan>[대화 시작]</color> 현재 대화 ID: {conversationID}");
            
            if (dialogueCanvas != null) dialogueCanvas.SetActive(true);
            if (uiController != null) uiController.ResetUI();

            foreach (var line in data.lines)
            {
                Debug.Log($"<color=yellow><b>[{line.speaker}]</b></color> {line.text}");

                // UI 텍스트 갱신
                if (speakerNameText != null) speakerNameText.text = line.speaker;
                if (dialogueText != null) dialogueText.text = line.text;

                // 스프라이트 갱신 및 DOTween 연출 다중 실행
                if (uiController != null)
                {
                    uiController.ShowSprite(line.spriteName);
                    uiController.PlayEvents(line.commands);
                }

                yield return null; // 중복 클릭 방지를 위해 한 프레임 대기

                bool isWaitingForNextLine = true;
                while (isWaitingForNextLine)
                {
                    if (IsAdvanceInputDetected())
                    {
                        if (uiController != null && uiController.IsAnyEventPlaying())
                        {
                            uiController.CompleteAllEvents(); // 재생 중인 모든 연출 즉시 완료(스킵)
                            yield return null;
                        }
                        else
                        {
                            isWaitingForNextLine = false; // 연출이 없거나 모두 끝났다면 다음 대사로
                        }
                    }
                    yield return null;
                }
            }

            Debug.Log($"<color=cyan>[대화 종료]</color> ID: {conversationID}");
            if (dialogueCanvas != null) dialogueCanvas.SetActive(false);
            conversationCoroutine = null;
            
            // 대화창이 닫히고 끝났음을 이벤트를 요청한 주체(주로 StoryManager)에게 알림 (비동기 체인 진행용)
            onDialogFinished?.Invoke();
        }

        /// <summary>
        /// 다음 대사로 넘어가는 입력이 발생했는지 확인합니다.
        /// </summary>
        private bool IsAdvanceInputDetected()
        {
            // InputManager.IsGlobalSubmitDown(): 
            // 스페이스바/엔터 키이거나, 일반 화면 영역(UI 외부)을 터치/클릭했을 때 
            // true를 반환하는 통합 서브밋 래퍼 함수입니다.
            return Global.Core.InputManager.IsGlobalSubmitDown();
        }
    }
}
