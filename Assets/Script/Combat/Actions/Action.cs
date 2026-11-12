using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public enum ActionType 
{ 
    Attack, 
    Defend 
}

/// <summary>
/// 전투에서 사용되는 기본 행동(Action) 데이터 클래스입니다.
/// 
/// [ 동적 텍스트 치환(태그) 사용법 ] 
/// description 텍스트(설명란) 내에 다음 태그들을 사용하시면 게임 실행 시 해당하는 실제 값으로 자동 치환됩니다.
/// 
/// 1. 런타임 계산 값 (가장 자주 사용됨):
///    - {value} : 현재 상태(버프 등)가 적용된 최종 데미지 / 방어도
///    - {cost}  : 현재 적용된 최종 요구 피로도 코스트
///    - {type}  : "공격" 또는 "수비" 로 출력
///
/// 2. 기존 원본 값:
///    - {baseValue} : 변동되지 않은 원본 데미지 / 방어도
///    - {baseCost}  : 변동되지 않은 원본 요구 코스트
///    - {actionName}: 인스펙터에 지정한 행동 이름
/// 
/// 3. ActionEffect 내부 변수 및 기타 확장 변수 (강력한 리플렉션 지원):
///    - {effects[0].변수이름} : 첫 번째로 추가한 이펙트의 내부 변수를 직통으로 가져옵니다. 
///                              예) {effects[0].bonusDamage}
///    - {직접추가한_필드이름} : 차후 이 클래스에 변수를 추가로 코딩하시더라도 파서를 수정할 필요 없이
///                              중괄호로만 감싸면 실시간으로 읽어옵니다.
/// </summary>
[CreateAssetMenu(fileName = "New Action", menuName = "ScriptableObjects/Action")]
public class Action : ScriptableObject
{
    [Tooltip("Stable ID used by save data. Falls back to the asset name when empty.")]
    public string actionId;
    public string actionName;
    public Sprite icon;

    public ActionType type;
    public int value; // 공격일 땐 공격 값(데미지), 방어일 땐 수비 값
    public int cost = 1; // 행동을 사용할 때 소모되는 피로도 코스트

    /// <summary>
    /// 기본 공방 결과에서 이 행동이 체력 피해를 발생시키는지 나타냅니다.
    /// 행동별 전투 성격을 데이터로 제어하기 위한 값입니다.
    /// </summary>
    public bool dealsOpposedActionDamage = true;

    [TextArea(2, 5)]
    public string description;

    // 이 행동이 가진 특수 효과들 (다형성 지원을 위해 SerializeReference 사용)
    [SerializeReference]
    public List<ActionEffect> effects = new List<ActionEffect>();

    /// <summary>
    /// 원본 및 현재 상태(비용, 값 등)를 반영하여 동적으로 텍스트를 파싱합니다.
    /// 정규식과 리플렉션을 사용하여 {effects[0].보너스값} 같은 형태의 치환도 지원합니다.
    /// </summary>
    /// <summary>
    /// 설명문 속 변수(실제 값으로 바뀌는 부분)를 표시하는 색입니다. 밑줄 + 기울임과 함께 쓰입니다.
    /// </summary>
    public const string DescriptionVariableColor = "#7B4FE0";

    /// <summary>
    /// 설명문 변수 값을 '밑줄 + 기울임 + 보라색'으로 감쌉니다. (TextMeshPro 리치 텍스트)
    /// </summary>
    public static string StyleDescriptionVariable(string text)
    {
        return $"<color={DescriptionVariableColor}><i><u>{text}</u></i></color>";
    }

    /// <summary>
    /// 변수 값을 문자열로 바꿉니다. 형식 지정자 ':%'가 붙으면 0.1 → 10% 처럼 백분율로 표시합니다.
    /// </summary>
    private static string FormatDescriptionValue(object raw, string format)
    {
        if (raw == null)
            return null;

        if (format == ":%")
        {
            try
            {
                double number = System.Convert.ToDouble(raw, System.Globalization.CultureInfo.InvariantCulture);
                return (number * 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";
            }
            catch (System.Exception)
            {
                return raw.ToString();
            }
        }

        if (raw is float f)
            return f.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        if (raw is double d)
            return d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return raw.ToString();
    }

    public virtual string GetParsedDescription(int currentCost, int currentValue)
    {
        if (string.IsNullOrEmpty(description)) 
            return "";

        string parsed = description;

        // 1. 컨텍스트 기반으로 런타임에 가장 우선적으로 바뀌어야 하는 특수 값
        parsed = parsed.Replace("{cost}", StyleDescriptionVariable(currentCost.ToString()));
        parsed = parsed.Replace("{value}", StyleDescriptionVariable(currentValue.ToString()));
        parsed = parsed.Replace("{type}", this.type == ActionType.Attack ? "공격" : "수비");

        // 2. 이펙트 필드 매핑 (예: {effects[0].damage})
        parsed = System.Text.RegularExpressions.Regex.Replace(parsed, @"\{effects\[(\d+)\]\.([a-zA-Z0-9_]+)(:%)?\}", match =>
        {
            if (int.TryParse(match.Groups[1].Value, out int index))
            {
                if (index >= 0 && index < effects.Count && effects[index] != null)
                {
                    string fieldName = match.Groups[2].Value;
                    string format = match.Groups[3].Value;
                    object target = effects[index];
                    
                    var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        string text = FormatDescriptionValue(field.GetValue(target), format);
                        return text != null ? StyleDescriptionVariable(text) : match.Value;
                    }

                    var prop = target.GetType().GetProperty(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (prop != null)
                    {
                        string text = FormatDescriptionValue(prop.GetValue(target), format);
                        return text != null ? StyleDescriptionVariable(text) : match.Value;
                    }
                }
            }
            return match.Value; // 변환 실패시 그대로 둠
        });

        // 3. 이 클래스 (Action 및 상속받은 자식)의 다른 기존 필드나 프로퍼티를 자유롭게 가져옴
        //    예: {baseCost}, {baseValue}, {actionName} 및 자식 클래스가 확장한 추가 변수
        parsed = System.Text.RegularExpressions.Regex.Replace(parsed, @"\{([a-zA-Z0-9_]+)\}", match =>
        {
            string fieldName = match.Groups[1].Value;

            // 이미 치환된 예약어라면 패스
            if (fieldName == "cost" || fieldName == "value" || fieldName == "type")
                return match.Value;

            // baseCost/baseValue의 경우 예전 방식을 유지해주기 위한 매핑 포인트
            if (fieldName == "baseCost") return StyleDescriptionVariable(this.cost.ToString());
            if (fieldName == "baseValue") return StyleDescriptionVariable(this.value.ToString());

            // 리플렉션으로 필드 탐색
            var field = this.GetType().GetField(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                string text = FormatDescriptionValue(field.GetValue(this), "");
                return text != null ? StyleDescriptionVariable(text) : match.Value;
            }

            var prop = this.GetType().GetProperty(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (prop != null)
            {
                string text = FormatDescriptionValue(prop.GetValue(this), "");
                return text != null ? StyleDescriptionVariable(text) : match.Value;
            }

            return match.Value;
        });

        return parsed;
    }
}
