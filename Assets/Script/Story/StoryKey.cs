/* ====================================================================
 * 스크립트명: StoryKey.cs
 * 역할: 게임 내 스토리 진행 상태, 특정 조건, 분기 플래그를 저장하는 최소 단위 데이터 모델.
 * 
 * [변수 및 프로퍼티 역할]
 * - key (string): "Tutorial_Clear", "TalkWithKing" 같은 고유 식별자 이름.
 * - internalValue (string): "1", "3", "True" 등 단순 플래그 존재 여부를 넘어 구체적인 대소 비교나 개수 통제 등을 위해 쓰일 수 있는 부가적인 값.
 * 
 * [새로운 요소를 추가/수정하려면?]
 * - Q. 발동 조건이나 실행 방식을 늘리고 싶다면?
 *   => 하단의 EventExecutionMode(실행 방식: 즉시/큐)나 EventTriggerType(발동 조건: 획득시/씬이동시) Enum에 새로운 항목을 추가하고, StoryManager쪽 제어 로직에 분기를 늘리면 됩니다.
 * 
 * [함수 역할]
 * - Equals(), GetHashCode(): Dictionary나 List 탐색 시 이 StoryKey가 다른 키와 동일한지(값까지 완전히 같은지)를 매우 빠르게 판단하기 위해 내부적으로 재정의한 핵심 C# 연산 함수들.
 * ==================================================================== */

using System;
using UnityEngine;

namespace Global.Story
{
    [System.Serializable]
    public class StoryKey : IEquatable<StoryKey>
    {
        [SerializeField] private string key;
        [SerializeField] private string internalValue;

        public StoryKey(string key, string internalValue = "")
        {
            this.key = key;
            this.internalValue = internalValue;
        }

        public string Key => key;

        public string InternalValue
        {
            get => internalValue;
            set => internalValue = value;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as StoryKey);
        }

        public bool Equals(StoryKey other)
        {
            if (ReferenceEquals(other, null)) return false;

            return string.Equals(this.key, other.key, StringComparison.Ordinal) &&
                   string.Equals(this.internalValue, other.internalValue, StringComparison.Ordinal);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(key, internalValue);
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(internalValue) ? key : $"{key} (Value: {internalValue})";
        }
    }

    /// <summary>
    /// 이벤트가 실행되는 방식 (흐름 제어권 관련)
    /// </summary>
    public enum EventExecutionMode
    {
        Immediate, // 즉시 배후에서 실행 (로그, 아이템 지급 등)
        Queued     // 화면을 가리며 순서대로 실행 (대화, 연출, 컷신 등)
    }

    /// <summary>
    /// 이벤트가 언제 조건을 검사할지 결정하는 타이밍
    /// </summary>
    public enum EventTriggerType
    {
        OnKeyAcquired, // 특정 스토리 키(플래그)를 얻자마자 평가
        OnSceneLoad,   // 맵/씬에 진입했을 때 평가
        OnInteract     // 특정 NPC나 오브젝트를 눌렀을 때 수동으로 평가
    }
}
