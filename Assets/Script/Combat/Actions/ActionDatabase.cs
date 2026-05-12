using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ActionDatabase", menuName = "ScriptableObjects/Action Database")]
public class ActionDatabase : ScriptableObject
{
    [SerializeField] private List<Action> actions = new List<Action>();

    public Action FindAction(string actionDataId)
    {
        if (string.IsNullOrWhiteSpace(actionDataId))
            return null;

        for (int i = 0; i < actions.Count; i++)
        {
            Action action = actions[i];
            if (action != null && string.Equals(GetActionDataId(action), actionDataId, System.StringComparison.Ordinal))
                return action;
        }

        return null;
    }

    public static Action FindLoadedAction(string actionDataId)
    {
        if (string.IsNullOrWhiteSpace(actionDataId))
            return null;

        Action[] loadedActions = Resources.FindObjectsOfTypeAll<Action>();
        for (int i = 0; i < loadedActions.Length; i++)
        {
            Action action = loadedActions[i];
            if (action != null && string.Equals(GetActionDataId(action), actionDataId, System.StringComparison.Ordinal))
                return action;
        }

        return null;
    }

    public static string GetActionDataId(Action action)
    {
        if (action == null)
            return string.Empty;

        return string.IsNullOrWhiteSpace(action.actionId) ? action.name : action.actionId;
    }
}
