using BreakInfinity;
using UnityEngine;
using UnityEngine.EventSystems;

public class ClickHandler : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private RectTransform _skillPanel; // 장착 전환 중 레이캐스트가 꺼지는 스킬 목록 영역이다.

    public static event System.Action AttackTapped; // 실제로 기본 공격을 시작한 터치만 알린다.

    /// <summary>터치 시점의 전투 상태를 기록하고 기본 공격, 터치 알림, 분노 갱신, 골드 드롭을 순서대로 처리한다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        StageManager stage = StageManager.Instance;
        if (GameManager.Instance.IsPaused || Player.Instance.IsStunned || stage.CurrentMonster.IsDie)
        {
            return;
        }

        if (IsPointerOverSkillPanel(eventData))
        {
            return;
        }

        PlayerStats stats = StatManager.Instance.Player;
        bool isLayerBossAtTap = stage.IsLayerBoss;
        bool isTrainingAtTap = stage.IsTraining;
        int highestStageAtTap = stage.HighestReachedStage;

        StartBasicAttack(stage, stats);
        AttackTapped?.Invoke();
        RageClickManager.Instance.HandleAttackClicked();
        HandleGoldDrop(stats, isLayerBossAtTap, highestStageAtTap, isTrainingAtTap);
    }

    /// <summary>터치가 화면에 열린 스킬 목록 안에 있는지 확인한다.</summary>
    private bool IsPointerOverSkillPanel(PointerEventData eventData)
    {
        if (_skillPanel == null || !_skillPanel.gameObject.activeInHierarchy)
        {
            return false;
        }

        // 이동 중인 스킬 목록은 슬롯 입력을 통과시키지만 배경 공격은 막는다.
        return RectTransformUtility.RectangleContainsScreenPoint(
            _skillPanel, eventData.position, eventData.pressEventCamera);
    }

    /// <summary>치명타 봉인을 확인하고 이번 터치로 분노가 오르기 전의 배율로 검기를 발사한다.</summary>
    private static void StartBasicAttack(StageManager stage, PlayerStats stats)
    {
        bool isCriticalSealed = stage.Debuffs?.IsCriticalSealed ?? false;
        bool isCritical = !isCriticalSealed && CriticalHitChance.Roll(stats.CriticalChance.CurrentValue.ToDouble());

        float rageMultiplier = RageClickManager.Instance.RageGaugeMultiplier;
        BigDouble damage = stats.CalculateTapDamage(rageMultiplier, isCritical);
        RectTransform target = (RectTransform)stage.CurrentMonster.transform;
        Player.Instance.PlayAttack(target, isCritical, damage);
    }

    /// <summary>계층 보스 전투를 제외하고 터치 시점의 최고 도달 기록과 훈련 여부로 골드 드롭을 요청한다.</summary>
    private static void HandleGoldDrop(PlayerStats stats, bool isLayerBoss, int highestStage, bool isTraining)
    {
        if (isLayerBoss)
        {
            return;
        }

        DropManager.Instance.DropGold(stats, highestStage, isTraining);
    }
}
