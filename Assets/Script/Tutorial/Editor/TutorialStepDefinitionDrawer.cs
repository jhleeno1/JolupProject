using UnityEditor;
using UnityEngine;

/// <summary>
/// 튜토리얼 단계 설정을 단계 타입에 맞는 항목만 보이도록 그립니다.
/// 에셋 작성자가 현재 단계에서 필요한 값에 집중할 수 있도록 합니다.
/// </summary>
[CustomPropertyDrawer(typeof(TutorialStepDefinition))]
public class TutorialStepDefinitionDrawer : PropertyDrawer
{
    private const float Spacing = 2f;

    /// <summary>
    /// 튜토리얼 단계 타입에 맞는 직렬화 필드만 인스펙터에 표시합니다.
    /// </summary>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty stepType = property.FindPropertyRelative("stepType");
        Rect currentRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

        property.isExpanded = EditorGUI.Foldout(currentRect, property.isExpanded, label, true);
        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            currentRect.y += EditorGUIUtility.singleLineHeight + Spacing;
            DrawProperty(ref currentRect, stepType);

            TutorialStepType type = (TutorialStepType)stepType.enumValueIndex;
            DrawCommonFields(ref currentRect, property, type);
            DrawTypeFields(ref currentRect, property, type);
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    /// <summary>
    /// 현재 단계 타입에서 필요한 전체 높이를 계산합니다.
    /// </summary>
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight;

        SerializedProperty stepType = property.FindPropertyRelative("stepType");
        TutorialStepType type = (TutorialStepType)stepType.enumValueIndex;

        float height = EditorGUIUtility.singleLineHeight + Spacing;
        height += GetPropertyHeight(stepType);
        height += GetCommonFieldsHeight(property, type);
        height += GetTypeFieldsHeight(property, type);
        return height;
    }

    private void DrawCommonFields(ref Rect currentRect, SerializedProperty property, TutorialStepType type)
    {
        DrawProperty(ref currentRect, property.FindPropertyRelative("guideKey"));

        if (type == TutorialStepType.ActionGuide)
            DrawProperty(ref currentRect, property.FindPropertyRelative("highlightTargetKey"));
    }

    private void DrawTypeFields(ref Rect currentRect, SerializedProperty property, TutorialStepType type)
    {
        switch (type)
        {
            case TutorialStepType.Dialogue:
                DrawProperty(ref currentRect, property.FindPropertyRelative("conversationID"));
                break;
            case TutorialStepType.ActionGuide:
                DrawActionGuideFields(ref currentRect, property);
                break;
            case TutorialStepType.BattleEventWait:
                DrawProperty(ref currentRect, property.FindPropertyRelative("waitCondition"));
                break;
        }
    }

    private float GetCommonFieldsHeight(SerializedProperty property, TutorialStepType type)
    {
        float height = GetPropertyHeight(property.FindPropertyRelative("guideKey"));

        if (type == TutorialStepType.ActionGuide)
            height += GetPropertyHeight(property.FindPropertyRelative("highlightTargetKey"));

        return height;
    }

    private float GetTypeFieldsHeight(SerializedProperty property, TutorialStepType type)
    {
        switch (type)
        {
            case TutorialStepType.Dialogue:
                return GetPropertyHeight(property.FindPropertyRelative("conversationID"));
            case TutorialStepType.ActionGuide:
                return GetActionGuideFieldsHeight(property);
            case TutorialStepType.BattleEventWait:
                return GetPropertyHeight(property.FindPropertyRelative("waitCondition"));
            default:
                return 0f;
        }
    }

    private void DrawProperty(ref Rect currentRect, SerializedProperty property)
    {
        float height = EditorGUI.GetPropertyHeight(property, true);
        currentRect.height = height;
        EditorGUI.PropertyField(currentRect, property, true);
        currentRect.y += height + Spacing;
    }

    private float GetPropertyHeight(SerializedProperty property)
    {
        return EditorGUI.GetPropertyHeight(property, true) + Spacing;
    }

    private void DrawActionGuideFields(ref Rect currentRect, SerializedProperty property)
    {
        SerializedProperty guideActionType = property.FindPropertyRelative("guideActionType");
        DrawProperty(ref currentRect, guideActionType);

        TutorialGuideActionType actionType = (TutorialGuideActionType)guideActionType.enumValueIndex;
        switch (actionType)
        {
            case TutorialGuideActionType.EquipAction:
                DrawProperty(ref currentRect, property.FindPropertyRelative("allowedActions"));
                DrawProperty(ref currentRect, property.FindPropertyRelative("restrictActionsToAllowed"));
                DrawPlanRequirementFields(ref currentRect, property);
                DrawProperty(ref currentRect, property.FindPropertyRelative("advanceOnPlanSatisfied"));
                break;
            case TutorialGuideActionType.UnequipAction:
                DrawPlanRequirementFields(ref currentRect, property);
                DrawProperty(ref currentRect, property.FindPropertyRelative("advanceOnPlanSatisfied"));
                break;
            case TutorialGuideActionType.ConfirmTurn:
                break;
        }
    }

    private void DrawPlanRequirementFields(ref Rect currentRect, SerializedProperty property)
    {
        DrawProperty(ref currentRect, property.FindPropertyRelative("requiredPlannedActions"));
        DrawProperty(ref currentRect, property.FindPropertyRelative("requireExactOrder"));
        DrawProperty(ref currentRect, property.FindPropertyRelative("minimumPlannedActionCount"));
        DrawProperty(ref currentRect, property.FindPropertyRelative("maximumPlannedActionCount"));
    }

    private float GetActionGuideFieldsHeight(SerializedProperty property)
    {
        SerializedProperty guideActionType = property.FindPropertyRelative("guideActionType");
        float height = GetPropertyHeight(guideActionType);

        TutorialGuideActionType actionType = (TutorialGuideActionType)guideActionType.enumValueIndex;
        switch (actionType)
        {
            case TutorialGuideActionType.EquipAction:
                height += GetPropertyHeight(property.FindPropertyRelative("allowedActions"));
                height += GetPropertyHeight(property.FindPropertyRelative("restrictActionsToAllowed"));
                height += GetPlanRequirementFieldsHeight(property);
                height += GetPropertyHeight(property.FindPropertyRelative("advanceOnPlanSatisfied"));
                break;
            case TutorialGuideActionType.UnequipAction:
                height += GetPlanRequirementFieldsHeight(property);
                height += GetPropertyHeight(property.FindPropertyRelative("advanceOnPlanSatisfied"));
                break;
            case TutorialGuideActionType.ConfirmTurn:
                break;
        }

        return height;
    }

    private float GetPlanRequirementFieldsHeight(SerializedProperty property)
    {
        return GetPropertyHeight(property.FindPropertyRelative("requiredPlannedActions"))
            + GetPropertyHeight(property.FindPropertyRelative("requireExactOrder"))
            + GetPropertyHeight(property.FindPropertyRelative("minimumPlannedActionCount"))
            + GetPropertyHeight(property.FindPropertyRelative("maximumPlannedActionCount"));
    }
}
