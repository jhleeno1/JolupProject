using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Unit Data", menuName = "ScriptableObjects/UnitData")]
public class UnitData : ScriptableObject
{
    public string unitName;
    [Header("Visuals")]
    public UnitVisualData visualData;

    [Header("Rewards")]
    [Min(0)] public int goldReward;

    [Header("Combat Stats")]
    public UnitStatProfile statProfile;
    
    public int speed;
    public List<Action> attackActions = new List<Action>();
    public List<Action> defenseActions = new List<Action>();
}
