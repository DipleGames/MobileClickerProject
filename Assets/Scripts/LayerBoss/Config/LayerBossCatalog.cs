using System;
using UnityEngine;
using UnityEngine.Video;

public enum LayerBossStyle
{
    Selene,
    Volkarn,
    Nereia,
    Erdanok,
    Chronos
}

/// <summary>한 보스의 기본 능력치와 원화에 맞춘 구도, 등장 연출을 보관한다.</summary>
[Serializable]
public sealed class LayerBossDefinition
{
    public LayerBossStyle style; // 원화 전용 대기 동작과 전투 방식
    public string name; // 등급을 제외한 이름
    public string epithet; // 등장 명패의 칭호
    public VideoClip intro; // 명패와 소리를 제외한 보스 전용 등장 영상
    public MonsterData monster; // 원본 ID, 체력과 후광 애니메이터
    [Min(1f)] public float healthMultiplier = 100f; // 스테이지 체력에 곱할 계층 보스의 기본 배율
    public Sprite portrait; // 등장과 전투에 공유할 원화
    public float size; // 후경 한 변의 길이
    public Vector2 position; // 지면 중앙에서 후경 하단까지의 거리
    public Vector2 target; // 원화 왼쪽 아래 기준 피격 중심
    public Vector2 detail; // 등장 첫 장면에서 비출 지점
    public Vector2 eyes; // 등장 카메라가 멈추는 지점
    public Color accent; // 섬광과 소멸 입자의 색
    public AudioClip music; // 등장 전주를 포함한 전투곡
    public AudioClip cue; // 보스의 상징음
    [Tooltip("높은 체력 구간부터 도전당 한 번씩 시전합니다. 보스 강화 에셋만 지정할 수 있습니다.")]
    public HealthPattern[] healthPatterns; // 체력 구간에 따라 한 번씩 사용하는 강화 효과

    public bool IsReady => portrait != null && size > 0f && monster != null && monster.monsterHP > 0d
        && monster.monsterAOC != null && !string.IsNullOrWhiteSpace(name) && healthMultiplier > 0f;
}

/// <summary>등급 전용 원화가 있는 보스만 ID로 지정한다. 관절과 피격 위치는 기본 원화와 공유한다.</summary>
[Serializable]
public sealed class LayerBossAppearance
{
    public int monsterID; // 보스 등장 순서와 무관한 ID
    public Sprite portrait; // 같은 구도의 등급별 원화
}

/// <summary>다섯 계층이 지날 때마다 공통으로 적용할 변경 사항이다.</summary>
[Serializable]
public sealed class LayerBossRank
{
    public string prefix; // 일반 등급에서는 비워 두는 수식어
    [Min(0.01f)] public float healthMultiplier = 1f; // 보스 기본 배율에 곱할 등급 배율
    [Tooltip("이 등급에서 받는 용사 평타와 평타 치명타 피해를 줄입니다. 단위는 %입니다.")]
    [Range(0, 100)] public int defensePercent = StageDefense.BaseLayerDefensePercent; // 등급별 방어력의 최종값이다.
    public Color color = Color.white; // 등급별 칭호와 후광의 강조색
    public LayerBossAppearance[] appearances; // 전용 외형을 제작한 보스 목록
    [Min(0f)] public float commonInterval; // 0이면 공통 디버프의 기본 주기를 유지
    [Tooltip("몬스터 ID가 일치하는 보스만 전용 패턴 목록을 교체합니다. 비워 두면 기본 구성을 사용합니다.")]
    public RankedHealthPatterns[] healthPatterns; // 전용 패턴 구성을 바꾸는 보스만 등록

    /// <summary>해당 등급의 전용 구성이 비어 있으면 보스 기본 구성을 사용한다.</summary>
    public HealthPattern[] GetHealthPatterns(LayerBossDefinition boss)
    {
        if (healthPatterns != null)
        {
            foreach (RankedHealthPatterns entry in healthPatterns)
            {
                if (entry == null || entry.monsterID != boss.monster.monsterID)
                {
                    continue;
                }
                if (entry.patterns != null && Array.Exists(entry.patterns, pattern => pattern?.IsReady == true))
                {
                    return entry.patterns;
                }
            }
        }
        return boss.healthPatterns;
    }

    /// <summary>현재 보스의 등급별 원화가 없으면 기본 원화를 유지한다.</summary>
    public Sprite GetPortrait(LayerBossDefinition boss)
    {
        if (appearances != null)
        {
            foreach (LayerBossAppearance entry in appearances)
            {
                if (entry != null && entry.monsterID == boss.monster.monsterID && entry.portrait != null)
                {
                    return entry.portrait;
                }
            }
        }
        return boss.portrait;
    }
}

/// <summary>도전 대기부터 격파 명패까지 같은 스테이지와 보스 정보를 사용한다.</summary>
public readonly struct LayerBossChallenge
{
    public readonly int Stage; // 문이 열린 스테이지
    public readonly int Layer; // 계층 번호
    public readonly LayerBossDefinition Boss; // 실제로 배정된 보스
    public readonly string Name; // 등급을 붙인 표시 이름
    public readonly Color RankColor; // 등급별 강조색
    public readonly Sprite Portrait; // 전투와 컷신에 함께 사용하는 원화
    public readonly double HealthMultiplier; // 전투 데이터 생성에 사용할 최종 배율
    public readonly int DefensePercent; // 이번 계층 보스의 방어력(%)이다.
    public readonly CommonPatternSet CommonPatterns; // 모든 계층이 공유하는 디버프
    public readonly float CommonInterval; // 이번 등급의 공통 패턴 간격
    public readonly HealthPattern[] HealthPatterns; // 이번 보스와 등급의 체력 패턴

    /// <summary>도전 시작 시 등급을 반영한 이름, 원화, 체력, 방어력과 패턴 구성을 정한다.</summary>
    public LayerBossChallenge(int stage, int layer, LayerBossDefinition boss, LayerBossRank rank,
        CommonPatternSet commonPatterns)
    {
        Stage = stage;
        Layer = layer;
        Boss = boss;
        Name = string.IsNullOrWhiteSpace(rank?.prefix) ? boss.name : $"{rank.prefix} {boss.name}";
        RankColor = rank?.color ?? Color.white;
        Portrait = rank != null ? rank.GetPortrait(boss) : boss.portrait;
        HealthMultiplier = (double)boss.healthMultiplier * (rank?.healthMultiplier ?? 1f);
        DefensePercent = rank?.defensePercent ?? StageDefense.BaseLayerDefensePercent;
        CommonPatterns = commonPatterns;
        CommonInterval = commonPatterns != null ? commonPatterns.interval : 0f;
        if (rank != null && rank.commonInterval > 0f)
        {
            CommonInterval = rank.commonInterval;
        }
        HealthPatterns = rank != null ? rank.GetHealthPatterns(boss) : boss.healthPatterns;
    }
}

/// <summary>저장된 스테이지로 보스 순번과 등급을 각각 결정한다.</summary>
[CreateAssetMenu(menuName = "Config/LayerBossCatalog")]
public sealed class LayerBossCatalog : ScriptableObject
{
    private const int CycleLength = 5; // 빈 슬롯이 있어도 유지할 계층 수
    [SerializeField] private LayerBossDefinition[] _bosses = new LayerBossDefinition[CycleLength]; // 등장 순서
    [SerializeField] private LayerBossRank[] _ranks; // 일반 등급부터 순서대로 적용할 설정
    [SerializeField] private CommonPatternSet _commonPatterns; // 전체 보스가 공유하는 디버프 설정

    /// <summary>계층 마지막 스테이지에서만 도전 정보를 만든다. 빈 순번은 준비된 첫 보스로 대체한다.</summary>
    public bool TryGetChallenge(int stage, out LayerBossChallenge challenge)
    {
        challenge = default;
        if (_bosses == null || !StageProgression.IsLayerEntrance(stage))
        {
            return false;
        }

        int clearedLayers = StageProgression.GetClearedLayerCount(stage);
        int index = clearedLayers % CycleLength;
        LayerBossDefinition boss = index < _bosses.Length ? _bosses[index] : null;
        if (boss?.IsReady != true)
        {
            boss = Array.Find(_bosses, candidate => candidate?.IsReady == true);
            if (boss == null)
            {
                return false;
            }
        }

        int cycle = clearedLayers / CycleLength;
        challenge = new LayerBossChallenge(stage, clearedLayers + 1, boss, GetRank(cycle), _commonPatterns);
        return true;
    }

    /// <summary>해당 순환까지 준비된 가장 높은 등급을 찾고 누락된 등급은 건너뛴다.</summary>
    private LayerBossRank GetRank(int cycle)
    {
        for (int i = Mathf.Min(cycle, (_ranks?.Length ?? 0) - 1); i >= 0; i--)
        {
            LayerBossRank rank = _ranks[i];
            if (rank != null && rank.healthMultiplier > 0f && (i == 0 || !string.IsNullOrWhiteSpace(rank.prefix)))
            {
                return rank;
            }
        }
        return null;
    }
}
