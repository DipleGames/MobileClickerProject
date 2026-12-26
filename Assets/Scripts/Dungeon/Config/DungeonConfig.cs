using UnityEngine;

public enum DungeonPeriod
{
    [InspectorName("일일")] Daily = 0,
    [InspectorName("주간")] Weekly = 1
}

/// <summary>던전 목록과 전투가 공유하는 진행 조건, 지급 아이템과 사운드 설정이다.</summary>
[CreateAssetMenu(fileName = "DungeonConfig", menuName = "Dungeon/Dungeon Config")]
public sealed class DungeonConfig : ScriptableObject
{
    [SerializeField, Min(1)] private int _dungeonId; // 배포 후에는 변경하거나 다른 던전에 재사용하지 않는 저장용 고유 번호다.
    [SerializeField] private DungeonPeriod _period; // 던전 목록 탭과 입장 횟수 초기화에 공통으로 쓰는 주기다.
    [SerializeField, Min(1)] private int _entryLimit = 1; // 한 주기 동안 사용할 수 있는 기본 입장 횟수다.
    [SerializeField] private string _displayName; // 목록과 입장 준비 화면에 표시할 던전 이름이다.
    [SerializeField] private Sprite _icon; // 던전을 대표하는 그림이다.
    [SerializeField] private ItemConfig _rewardItem; // 목록과 결과 화면에 표시하고 종료 시 인벤토리에 지급할 아이템이다.
    [SerializeField, Min(1)] private int _durationSeconds = 30; // 도전 제한 시간(초)이다.
    [SerializeField, Min(1)] private int _maxReward = 10; // 한 번의 도전으로 얻을 수 있는 최대 보상 수량이다.
    [SerializeField, TextArea] private string _instructions; // 입장 전에 안내할 진행 방식과 보상 조건이다.

    [Header("전투 사운드")]
    [SerializeField] private AudioClip _music; // 입장 성공부터 원래 스테이지 복귀까지 반복할 던전 전용곡이다.
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.3f; // 사용자 배경음 설정을 곱하기 전의 기본 음량이다.
    [SerializeField] private AudioClip _impactSound; // 던전 대상의 직접 피격음이며 비우면 기본 공격음을 유지한다.
    [SerializeField] private AudioClip _defeatSound; // 던전 대상이 완전히 파괴될 때 한 번 재생할 효과음이다.

    public AudioClip Music => _music;
    public float MusicVolume => _musicVolume;
    public AudioClip ImpactSound => _impactSound;
    public AudioClip DefeatSound => _defeatSound;
    public int DungeonId => _dungeonId;
    public int EntryLimit => _entryLimit;
    public DungeonPeriod Period => _period;
    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public ItemConfig RewardItem => _rewardItem;
    public string RewardName => _rewardItem != null ? _rewardItem.DisplayName : "보상 미설정";
    public int DurationSeconds => _durationSeconds;
    public int MaxReward => _maxReward;
    public string Instructions => _instructions;
}
