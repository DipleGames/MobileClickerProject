using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>훈련장에 배치한 입력 대상만 한 단계씩 개방한다.</summary>
[Serializable]
internal sealed class TutorialTargetRegistry
{
    [SerializeField] private TutorialAttackArea _attackArea; // 빈 공간과 몬스터를 함께 누를 수 있는 전투 배경
    [SerializeField] private Button[] _menus; // 하단 메뉴의 실전 순서와 동일한 훈련 대상
    [SerializeField] private Button _refine; // 모의 재련 실행
    [SerializeField] private Button _feed; // 연습용 정수 주기
    [SerializeField] private Button _upgrade; // 공격력 1회 강화
    [SerializeField] private Button _card; // 급소 강타 카드
    [SerializeField] private Button _purchase; // 습득 비용 버튼
    [SerializeField] private Button _equip; // 장착 위치 선택 시작
    [SerializeField] private Button[] _slots; // 왼쪽부터 순서대로 배치한 장착 버튼
    [SerializeField] private RectTransform _slotRow; // 자유 선택 시 모든 슬롯을 둘러싸는 강조 영역

    /// <summary>기본 공격에는 전투 배경을 열고 그 외에는 해당 버튼이나 장착 후보만 연결한다.</summary>
    internal RectTransform EnableStep(TutorialStep step, int slot, TutorialEventListener input)
    {
        if (step is TutorialStep.Attack or TutorialStep.SecondAttack)
        {
            input.ListenForAttack(_attackArea);
            return _attackArea.SafeArea;
        }
        if (step == TutorialStep.ChooseSlot)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                input.Listen(_slots[i], i);
            }
            return _slotRow;
        }
        Button target = step switch
        {
            TutorialStep.OpenUpgrade or TutorialStep.CloseUpgrade => _menus[(int)TutorialMenu.Upgrade],
            TutorialStep.Upgrade => _upgrade,
            TutorialStep.OpenSkills => _menus[(int)TutorialMenu.Skills],
            TutorialStep.OpenArtifacts => _menus[(int)TutorialMenu.Artifacts],
            TutorialStep.OpenForge => _menus[(int)TutorialMenu.Forge],
            TutorialStep.Refine => _refine,
            TutorialStep.OpenAwakening or TutorialStep.CloseAwakening => _menus[(int)TutorialMenu.Awakening],
            TutorialStep.Feed => _feed,
            TutorialStep.SelectCard => _card,
            TutorialStep.Purchase => _purchase,
            TutorialStep.Equip => _equip,
            TutorialStep.Cast => _slots[slot],
            _ => throw new ArgumentOutOfRangeException(nameof(step))
        };
        input.Listen(target, -1);
        return (RectTransform)target.transform;
    }
}
