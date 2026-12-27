using UnityEngine;

/// <summary>훈련장의 직렬화된 화면과 입력 대상을 안내 프리팹에 연결한다.</summary>
public sealed class TutorialStage : MonoBehaviour
{
    [SerializeField] private RectTransform _safeArea; // MobileHudScaler가 맞추는 정령 안내 영역
    [SerializeField] private TutorialManager _guidePrefab; // 첫 전투 안내 프리팹
    [SerializeField] private TutorialTargetRegistry _targets; // 단계별 입력 대상
    [SerializeField] private TutorialBattle _battle; // 전투 동작과 상단 수치
    [SerializeField] private TutorialMenuView _menu; // 하단 메뉴와 강화·스킬 화면
    [SerializeField] private TutorialGrowthView _growth; // 재련·정령 각성 예시
    [SerializeField] private TutorialTransition _transition; // 입장 정보와 종료 명패

    internal TutorialGrowthView Growth => _growth;
    internal TutorialMenuView Menu => _menu;
    internal TutorialTargetRegistry Targets => _targets;
    internal TutorialBattle Battle => _battle;
    internal TutorialTransition Transition => _transition;

    /// <summary>로비에서 선택한 프로필과 실전 목적지를 훈련장에 전달한다.</summary>
    internal static void EnterFromLobby(LocalSaveService profile, string nextScene)
    {
        TutorialTransition.EnterFromLobby(profile, nextScene);
    }

    /// <summary>입장 정보를 한 번만 받아 안전 영역에 안내를 시작한다.</summary>
    private void Start()
    {
        _transition.ConsumeEntry();
        Instantiate(_guidePrefab, _safeArea, false).Begin(this);
    }
}
