using System;
using System.IO;
using UnityEngine;

public class SaveManager : SingleTon<SaveManager>
{
    public string savePath; // 로컬 저장 파일 경로
    private LocalSaveService _localSaveService; // 로컬 JSON 저장을 담당하는 서비스
    private CloudSaveService _cloudSaveService; // 클라우드 저장 및 동기화를 담당하는 서비스

    public LocalSaveService LocalSaveService => _localSaveService;
    public CloudSaveService CloudSaveService => _cloudSaveService;

    /// <summary>
    /// 로비 진입 전 저장 매니저를 준비한다.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateManager()
    {
        if (Instance != null)
        {
            return;
        }
        GameObject managerObject = new GameObject(nameof(SaveManager));
        managerObject.AddComponent<SaveManager>();
    }

    /// <summary>
    /// 로컬 및 클라우드 저장 서비스를 초기화하고 씬 이동 후에도 유지한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }
        savePath = Path.Combine(Application.persistentDataPath, "save.json");
        _localSaveService = new LocalSaveService(savePath);
        _cloudSaveService = new CloudSaveService(() => GooglePlayManager.Instance != null && GooglePlayManager.Instance.IsAuthenticated);
        DontDestroyOnLoad(gameObject);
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
    /// 같은 진행 데이터를 로컬에 기록하고 클라우드 저장을 요청한다.
    /// </summary>
    public void Save(SaveData saveData)
    {
        _localSaveService.Save(saveData);
        _cloudSaveService.Save(saveData);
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
    /// 초기화가 끝난 게임 상태를 만들어 로컬 및 클라우드 저장 서비스에 전달한다.
    /// </summary>
    public void SaveData()
    {
        if (Instance != this || GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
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
    /// 클라우드 업로드를 중단하고 로컬 저장 파일과 복구용 파일을 삭제한다.
    /// </summary>
    public void DeleteSave()
    {
        _cloudSaveService.DisableUploads();
        _localSaveService.DeleteSave();
    }

    /// <summary>
    /// 진행 중인 클라우드 업로드의 응답 제한 시간만 확인한다.
    /// </summary>
    private void Update()
    {
        _cloudSaveService?.Tick();
    }

    /// <summary>
    /// 본 저장 파일이 존재하는지 반환한다.
    /// </summary>
    public bool HasSaveData()
    {
        return _localSaveService.HasSaveData();
    }
}
