using UnityEngine;
using System.Collections.Generic;

public class SaveManager : Singleton<SaveManager>
{
    private const string SaveFileName = "SaveFile.es3";
    private const string Key_CurrentStage = "currentStage";
    private const string Key_GeneratedSeed = "generatedSeed";
    private const string Key_InventoryActions = "inventoryActions";
    private const string Key_HasSaveData = "hasSaveData";

    protected override void Awake()
    {
        base.Awake();
        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    public bool HasSaveData()
    {
        return ES3.KeyExists(Key_HasSaveData, SaveFileName);
    }

    public void SaveProgress()
    {
        // 1. Stage Data
        if (StageManager.Instance != null)
        {
            ES3.Save(Key_CurrentStage, StageManager.Instance.currentStage, SaveFileName);
            ES3.Save(Key_GeneratedSeed, StageManager.Instance.GeneratedSeed, SaveFileName);
            Debug.Log($"[SaveManager] 스테이지 저장: {StageManager.Instance.currentStage}, 시드: {StageManager.Instance.GeneratedSeed}");
        }

        // 2. Inventory Data
        if (InventoryManager.Instance != null)
        {
            var actions = InventoryManager.Instance.GetAllActions();
            ES3.Save(Key_InventoryActions, actions, SaveFileName);
            Debug.Log($"[SaveManager] 인벤토리 저장: {actions.Count}개 행동");
        }

        ES3.Save(Key_HasSaveData, true, SaveFileName);
        
        Debug.Log("[SaveManager] 진행 상황이 저장되었습니다.");
        if(TestLogic.Instance != null) TestLogic.Instance.UpdateDebugText("진행 상황 저장 완료!");
    }

    public void LoadProgress()
    {
        if (!HasSaveData())
        {
            Debug.LogWarning("[SaveManager] 저장된 데이터가 없습니다.");
            if(TestLogic.Instance != null) TestLogic.Instance.UpdateDebugText("로드 실패: 저장된 데이터 없음");
            return;
        }

        // 1. Inventory Data
        if (InventoryManager.Instance != null && ES3.KeyExists(Key_InventoryActions, SaveFileName))
        {
            List<InventoryAction> actions = ES3.Load<List<InventoryAction>>(Key_InventoryActions, SaveFileName);
            InventoryManager.Instance.ClearInventory();
            foreach(var action in actions)
            {
                InventoryManager.Instance.AddModifiedAction(action);
            }
            Debug.Log($"[SaveManager] 인벤토리 로드: {actions.Count}개 행동 로드됨");
        }

        // 2. Stage Data
        if (StageManager.Instance != null && ES3.KeyExists(Key_CurrentStage, SaveFileName) && ES3.KeyExists(Key_GeneratedSeed, SaveFileName))
        {
            int savedStage = ES3.Load<int>(Key_CurrentStage, SaveFileName);
            int savedSeed = ES3.Load<int>(Key_GeneratedSeed, SaveFileName);
            
            Debug.Log($"[SaveManager] 스테이지 로드: {savedStage}, 시드: {savedSeed}");
            StageManager.Instance.LoadRun(savedStage, savedSeed);
        }

        Debug.Log("[SaveManager] 진행 상황을 불러왔습니다.");
        if(TestLogic.Instance != null) TestLogic.Instance.UpdateDebugText("진행 상황 로드 완료!");
    }

    public void DeleteSaveData()
    {
        if (ES3.FileExists(SaveFileName))
        {
            ES3.DeleteFile(SaveFileName);
            Debug.Log("[SaveManager] 세이브 데이터가 삭제되었습니다.");
            if(TestLogic.Instance != null) TestLogic.Instance.UpdateDebugText("세이브 데이터 삭제 완료!");
        }
    }
}
