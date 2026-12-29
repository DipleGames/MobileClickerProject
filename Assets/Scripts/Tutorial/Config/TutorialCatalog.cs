using System;
using UnityEngine;

internal enum TutorialMenu
{
    None = -1,
    Upgrade,
    Skills,
    Artifacts,
    Forge,
    Awakening
}

internal enum TutorialStep
{
    None = 0,
    Attack = 1,
    OpenUpgrade = 2,
    CloseUpgrade = 3,
    Upgrade = 4,
    UpgradeResult = 5,
    SecondAttack = 7,
    OpenSkills = 8,
    SelectCard = 10,
    Purchase = 11,
    Equip = 12,
    ChooseSlot = 13,
    OpenArtifacts = 14,
    Cast = 15,
    Finish = 16,
    OpenForge = 17,
    Refine = 18,
    OpenAwakening = 19,
    Feed = 20,
    CloseAwakening = 21,
    RageGauge = 22
}

/// <summary>훈련 단계별 정령 문구와 강조 위치, 명패 유지 시간이다.</summary>
[Serializable]
internal sealed class TutorialStepDefinition
{
    public TutorialStep step; // 표시할 안내의 고정 ID
    [TextArea(1, 3)] public string message; // 대상 스킬 이름을 채울 문장
    [Range(0f, 1f)] public float height; // 화면 위에서 아래로 잰 안내창 중심 위치
    [Range(0f, 0.8f)] public float dim; // 안내창 뒤 암전 강도
    public bool pointer; // 대상에 터치 손가락을 표시할지 여부
    [Min(0f)] public float seconds; // 자동 종료 시간이며 0이면 행동을 기다린다.
}

/// <summary>첫 전투 안내의 구간과 대상 스킬, 명패와 정령의 표시 설정을 묶는다.</summary>
[CreateAssetMenu(menuName = "Tutorial/First Battle")]
public sealed class TutorialCatalog : ScriptableObject
{
    [SerializeField] private SkillConfig _skill; // 첫 장착과 시전 안내를 제공할 스킬
    [SerializeField] private string _completed = "훈련 완료"; // 마지막 명패의 보조 문구
    [SerializeField] private TutorialStepDefinition[] _steps; // ID로 찾는 표시 설정

    internal SkillConfig Skill => _skill;
    internal string Completed => _completed;

#if UNITY_EDITOR
    /// <summary>편집 중 단계 누락과 중복, 잘못 연결된 시전 리소스를 훈련 시작 전에 알린다.</summary>
    private void OnValidate()
    {
        if (_skill == null || _skill.skillIcon == null || _skill.skillEffect == null ||
            _skill.skillEffect.effectClip == null)
        {
            Debug.LogError("훈련 스킬의 아이콘과 이펙트 클립을 연결해 주세요.", this);
        }
        var pending = new System.Collections.Generic.HashSet<TutorialStep>(
            (TutorialStep[])Enum.GetValues(typeof(TutorialStep)));
        pending.Remove(TutorialStep.None);
        foreach (TutorialStepDefinition entry in _steps ?? Array.Empty<TutorialStepDefinition>())
        {
            if (entry == null || !pending.Remove(entry.step) || string.IsNullOrWhiteSpace(entry.message))
            {
                Debug.LogError($"훈련 단계에 중복 또는 빈 안내가 있습니다. {entry?.step}", this);
            }
        }
        if (pending.Count > 0)
        {
            Debug.LogError($"누락된 훈련 단계 {string.Join(", ", pending)}", this);
        }
    }
#endif

    /// <summary>설정 순서가 바뀌어도 같은 ID의 안내를 가져온다.</summary>
    internal TutorialStepDefinition GetStep(TutorialStep id)
    {
        foreach (TutorialStepDefinition entry in _steps)
        {
            if (entry.step == id)
            {
                return entry;
            }
        }
        throw new InvalidOperationException($"훈련 안내 설정이 없습니다. {id}");
    }
}
