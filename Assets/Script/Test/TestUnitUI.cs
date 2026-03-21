using UnityEngine;
using TMPro;

public class TestUnitUI : MonoBehaviour
{
    public TMP_Text statusText;
    private Unit unit;

    void Start()
    {
        unit = GetComponent<Unit>();
    }

    void Update()
    {
        if (unit == null || statusText == null) return;

        // 유닛의 상태(체력, 피로도, 흐름) 및 수비 상태 업데이트
        string defendingText = unit.isDefending ? "\n<color=#FFD700>[Defending]</color>" : "";
        statusText.text = $"HP: {unit.hp}\nFatigue: {unit.currentFatigue}\nFlow: {Mathf.Max(0, unit.currentFlow)}{defendingText}";
    }
}
