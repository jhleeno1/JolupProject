/* ====================================================================
 * 스크립트명: InputManager.cs
 * 역할: 전역 환경(PC, 모바일)에서의 다양한 입력을 통합 관리하는 유틸리티 클래스
 * 
 * [구조 및 기능]
 * - 정적(Static) 클래스로 구성되어 인스턴스 생성 없이 전역에서 바로 접근 가능합니다. (Global.Core.InputManager)
 * - 유니티의 #if 전처리기를 사용하여 빌드 환경(Standalone/Editor, Android/iOS)에 맞춰 
 *   내부적으로 처리 로직(마우스/키보드 vs 모바일 터치)을 깔끔하게 분기합니다.
 * - 반복적인 터치 ID 판별, UI 중복 체크 등의 번거로움을 줄여 외부 스크립트를 간결하게 만들어 줍니다.
 * 
 * [주요 함수 설명]
 * 1. IsClickDown / IsClickHold / IsClickUp
 *    - 마우스 왼쪽 클릭이나 모바일 터치의 상태를 반환합니다.
 *    - `out Vector3 clickPosition` 으로 이벤트가 발생한 좌표(스크린 좌표계)를 함께 넘겨주기 때문에
 *      화면 안의 오브젝트 선택이나 좌표 기반 작업에 유용합니다.
 * 
 * 2. IsButtonDown / IsButtonUp
 *    - 클릭 및 터치뿐만 아니라 스페이스바(Space), 엔터(Return) 키까지 한 번에 감지합니다.
 *    - 좌표가 필요 없고, 단순히 대상을 "선택"하거나 대화 창을 "다음으로 넘기는" 등의 작업에 사용합니다.
 * 
 * 3. IsPointerOverUIObject
 *    - 현재 클릭(또는 터치)한 위치 바로 아래에 uGUI 오브젝트(버튼, 패널 등)가 있는지 판별합니다.
 *    - 예: 게임 진행을 위해 화면을 터치했지만, 그 부분이 "옵션 버튼"이었다면 게임 진행을 막아야 할 때 주로 사용합니다.
 * 
 * [외부에서의 사용법 예시]
 * - 터치/클릭 좌표가 필요할 때:
 *     if (Global.Core.InputManager.IsClickDown(out Vector3 pos)) { 
 *         Debug.Log("클릭한 위치: " + pos); 
 *     }
 * 
 * - UI를 클릭한 게 아닐 때만 다음으로 진행하고 싶을 때:
 *     // 클릭 또는 스페이스바를 눌렀고, 누른 곳이 UI 버튼이 아니라면
 *     if (Global.Core.InputManager.IsButtonDown() && !Global.Core.InputManager.IsPointerOverUIObject()) {
 *         // 대화 넘기기 또는 캐릭터 이동 등 실행
 *     }
 * ==================================================================== */

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Global.Core
{
    /// <summary>
    /// 모바일 환경(터치)과 PC/에디터 환경(마우스/키보드)의 입력을 
    /// 통합해서 처리하는 전역 입력 관리 클래스입니다.
    /// (New Input System 기반으로 재작성되었습니다)
    /// </summary>
    public static class InputManager
    {
        #region 이벤트 기반 액션 시스템 (New Input System)

        // 1. 구체적인 키가 아닌 '행동(Action)' 자체를 선언합니다.
        public static InputAction StartGameAction { get; private set; }

        // 외부에서 구독할 수 있는 이벤트
        public static event System.Action OnStartGame;

        // 씬 로드 전(게임 시작 시점)에 최초 1회 초기화됩니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeActions()
        {
            // 동적으로 액션 생성 (타입: 한 번 누르는 버튼 형태)
            StartGameAction = new InputAction(name: "StartGame", type: InputActionType.Button);

            // 다중 환경 바인딩 (PC, 게임패드, 터치 등)
            StartGameAction.AddBinding("<Keyboard>/space");                   // PC 키보드 스페이스
            StartGameAction.AddBinding("<Gamepad>/start");                    // 콘솔/PC 게임패드 Start 버튼
            // 필요 시 모바일 화면 탭 등으로 확장 가능 (여기서는 주석 처리)
            // StartGameAction.AddBinding("<Touchscreen>/primaryTouch/tap");     

            // 이벤트 구독 연결 (Update 감시 대신 액션 수행 시 콜백 호출)
            StartGameAction.performed += HandleStartGame;

            // 액션 활성화
            StartGameAction.Enable();
        }

        private static void HandleStartGame(InputAction.CallbackContext context)
        {
            // 터치나 마우스 장비에서 발생한 입력일 경우, UI 클릭 시엔 이벤트를 발동시키지 않습니다.
            if (context.control.device is Pointer && IsPointerOverUIObject())
            {
                return;
            }

            OnStartGame?.Invoke();
        }

        #endregion

        #region 클릭/터치 입력 관련
        
        /// <summary>
        /// 클릭 또는 터치가 시작되었는지 감지하여 반환합니다.
        /// </summary>
        /// <param name="clickPosition">발생한 화면 좌표</param>
        public static bool IsClickDown(out Vector3 clickPosition)
        {
            clickPosition = Vector3.zero;

            // 모바일 환경 (터치)
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                clickPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            // PC/에디터 환경 (마우스)
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                clickPosition = Mouse.current.position.ReadValue();
                return true;
            }

            return false;
        }

        /// <summary>
        /// 클릭 또는 터치가 계속 유지되고 있는지 감지하여 반환합니다.
        /// </summary>
        public static bool IsClickHold(out Vector3 clickPosition)
        {
            clickPosition = Vector3.zero;

            // 모바일 환경 (터치)
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                clickPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            // PC/에디터 환경 (마우스)
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                clickPosition = Mouse.current.position.ReadValue();
                return true;
            }

            return false;
        }

        /// <summary>
        /// 클릭 또는 터치가 종료되었는지 감지하여 반환합니다.
        /// </summary>
        public static bool IsClickUp(out Vector3 clickPosition)
        {
            clickPosition = Vector3.zero;

            // 모바일 환경 (터치)
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                clickPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            // PC/에디터 환경 (마우스)
            if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                clickPosition = Mouse.current.position.ReadValue();
                return true;
            }

            return false;
        }

        /// <summary>
        /// 스페이스바, 엔터 키 등 진행/확인을 의미하는 키보드 입력을 감지합니다.
        /// (클릭 및 터치는 제외됩니다)
        /// </summary>
        public static bool IsSubmitKeyDown()
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame || 
                    Keyboard.current.enterKey.wasPressedThisFrame || 
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 단순 모든 버튼 누름 감지 (UI 무시 여부를 신경쓰지 않을 때 사용)
        /// </summary>
        public static bool IsButtonDown()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                return true;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;

            if (IsSubmitKeyDown())
                return true;

            return false;
        }

        /// <summary>
        /// 대화 넘기기, 씬 넘어가기 등 "진행(Submit)" 용도로 최적화된 통합 신호입니다.
        /// 스페이스바나 엔터 키는 무조건 진행 신호로 받아들이며, 
        /// 마우스 클릭/터치는 UI 컴포넌트(버튼 등)를 우연히 누른 게 아닐 때만 유효한 진행 신호로 취급합니다.
        /// </summary>
        public static bool IsGlobalSubmitDown()
        {
            // 1. 키보드 스페이스바/엔터는 위치 불문 항상 허용
            if (IsSubmitKeyDown())
                return true;

            // 2. 화면 터치 및 마우스 클릭은 다른 UI를 누르지 않았을 때만 허용
            if (IsClickDown(out _) && !IsPointerOverUIObject())
                return true;

            return false;
        }

        /// <summary>
        /// 확인 버튼(터치 종료, 클릭 해제, 키 해제) 입력을 감지합니다.
        /// </summary>
        public static bool IsButtonUp()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
                return true;

            if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
                return true;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasReleasedThisFrame || 
                    Keyboard.current.enterKey.wasReleasedThisFrame || 
                    Keyboard.current.numpadEnterKey.wasReleasedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region 유틸리티

        /// <summary>
        /// 현재 입력(터치 또는 마우스)이 "상호작용 가능한 UI 요소(버튼, 스크롤 등)" 위에 있는지 확인합니다.
        /// (뒷배경 클릭 방지용으로 Raycast Target이 켜진 단순 판넬 등은 무시합니다)
        /// </summary>
        /// <returns>상호작용 가능한 UI 위를 가리키면 true, 아니면 false</returns>
        public static bool IsPointerOverUIObject()
        {
            if (EventSystem.current == null) return false;

            PointerEventData eventData = new PointerEventData(EventSystem.current);

            // 포인터 위치 지정
            if (Touchscreen.current != null && (Touchscreen.current.primaryTouch.press.isPressed || Touchscreen.current.primaryTouch.press.wasPressedThisFrame))
            {
                eventData.position = Touchscreen.current.primaryTouch.position.ReadValue();
            }
            else if (Mouse.current != null)
            {
                eventData.position = Mouse.current.position.ReadValue();
            }
            else
            {
                return false;
            }

            // RaycastAll을 통해 포인터 아래의 모든 UI 요소 검사
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);

            foreach (var result in results)
            {
                // 단순히 뒷면 클릭만 막는 Image 판넬이 아니라, 
                // 실제로 눌리는 버튼(Selectable)이거나 클릭 이벤트를 강제로 받는 오브젝트인지 확인
                if (result.gameObject.GetComponent<UnityEngine.UI.Selectable>() != null || 
                    result.gameObject.GetComponent<IPointerClickHandler>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
