using System;
using System.IO;
using UnityEngine;

public class SaveManager : SingleTon<SaveManager>
{
    public string savePath; // 로컬 저장 파일 경로
    private LocalSaveService _localSaveService; // 로컬 JSON 저장을 담당하는 서비스

    /// <summary>
    /// 로컬 저장 경로와 저장 서비스를 초기화한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        savePath = Path.Combine(Application.persistentDataPath, "save.json");
        _localSaveService = new LocalSaveService(savePath);
    }

    /// <summary>
    /// 게임 종료 시 진행 상태를 저장한다.
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveData();
    }

    /// <summary>
    /// 앱이 백그라운드로 전환될 때 진행 상태를 저장한다.
    /// </summary>
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            SaveData();
        }
    }

    /// <summary>
    /// 저장 데이터를 로컬 JSON 파일에 기록한다.
    /// </summary>
    public void Save(SaveData saveData)
    {
        _localSaveService.Save(saveData);
    }

    /// <summary>
    /// 본 저장 파일과 복구 후보를 검사하고 필요한 경우 복구한다.
    /// </summary>
    public void RecoverSaveFile()
    {
        _localSaveService.RecoverSaveFile();
    }

    /// <summary>
    /// 복구 검사를 거친 로컬 저장 데이터를 반환한다.
    /// </summary>
    public SaveData LoadSaveData()
    {
        return _localSaveService.Load();
    }

    /// <summary>
    /// 초기화가 끝난 게임 상태를 로컬 저장 파일에 기록한다.
    /// </summary>
    public void SaveData()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
        {
            return;
        }

        SaveData saveData = new SaveData()
        {
            currentStage = StageManager.Instance.CurrentStage,
            currentScore = ScoreManager.Instance.CurrentScore,
            currentAttackLevel = AttackManager.Instance.AttackLevel,
            currentAbilityLevel = AbilityManager.Instance.AbilityLevel,
            currentDropLevel = DropManager.Instance.DropLevel,
            currentSpritAttackPowerLevel = SpiritManager.Instance.SpiritAttackPowerLevel,
            currentSpritAttackIntervalLevel = SpiritManager.Instance.SpiritAttackIntervalLevel,
            lastSaveTime = DateTime.UtcNow.ToString("O"),
            skillDatas = SkillManager.Instance.GetSaveSkillDatas(),
            equippedSkillIDs = SkillManagement.Instance.GetEquippedSkillIDs()
        };

        Save(saveData);
    }

    /// <summary>
    /// 본 저장 파일과 복구용 임시 파일 및 백업을 삭제한다.
    /// </summary>
    public void DeleteSave()
    {
        _localSaveService.DeleteSave();
    }

    /// <summary>
    /// 본 저장 파일이 존재하는지 반환한다.
    /// </summary>
    public bool HasSaveData()
    {
        return _localSaveService.HasSaveData();
    }
}
