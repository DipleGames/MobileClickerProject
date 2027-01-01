using BreakInfinity;
using UnityEngine;
using UnityEngine.EventSystems;

public class ClickHandler : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private RectTransform _skillPanel; // 장착 전환 중 레이캐스트가 꺼지는 스킬 목록 영역이다.

    internal static event System.Action<PointerEventData, float> BattleTapped; // 한 번 발사한 평타의 위치와 충전 직전 분노 배율
    public static event System.Action AttackTapped; // 실제로 기본 공격을 시작한 터치만 알린다.

    /// <summary>터치 시 검기를 발사하고 터치 횟수를 알리며 던전 밖에서만 분노를 충전한다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        StageManager stage = StageManager.Instance;
        if (GameManager.Instance.IsPaused || Player.Instance.IsStunned || !stage.CurrentMonster.CanTakeDamage)
        {
            return;
        }

        if (IsPointerOverSkillPanel(eventData))
        {
            return;
        }

        bool isDungeonAtTap = stage.IsInDungeon;
        float rageMultiplier = RageClickManager.Instance.RageGaugeMultiplier;
        StartBasicAttack(stage, StatManager.Instance.Player, rageMultiplier);
        AttackTapped?.Invoke();
        if (!isDungeonAtTap)
        {
            RageClickManager.Instance.HandleAttackClicked();
            BattleTapped?.Invoke(eventData, rageMultiplier);
        }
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

    /// <summary>봉인되지 않은 용사의 최종 치명타 확률을 판정하고 분노가 오르기 전 배율로 검기를 발사한다.</summary>
    private static void StartBasicAttack(StageManager stage, PlayerStats stats, float rageMultiplier)
    {
        bool isCriticalSealed = stage.Debuffs?.IsCriticalSealed ?? false;
        bool isCritical = !isCriticalSealed && Probability.RollPercent(stats.CriticalChance.CurrentValue.ToDouble());

        BigDouble damage = stats.CalculateTapDamage(rageMultiplier, isCritical);
        RectTransform target = (RectTransform)stage.CurrentMonster.transform;
        Player.Instance.PlayAttack(target, isCritical, damage);
    }
}
