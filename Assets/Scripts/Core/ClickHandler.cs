using UnityEngine;
using UnityEngine.EventSystems;

public class ClickHandler : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private RectTransform _skillPanel; // 장착 전환 중 레이캐스트가 꺼지는 스킬 목록 영역이다.

    /// <summary>공격 가능한 터치만 처리하고 치명타 봉인 중에는 용사 평타의 치명타 판정을 건너뛴다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (GameManager.Instance.IsPaused || Player.Instance.IsStunned || StageManager.Instance.CurrentMonster.IsDie)
        {
            return;
        }

        // 이동 중인 스킬 목록은 슬롯 입력을 통과시키지만 배경 공격은 막는다.
        if (_skillPanel != null && _skillPanel.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_skillPanel, eventData.position, eventData.pressEventCamera))
        {
            return;
        }

        PlayerStats player = StatManager.Instance.Player;
        bool isCritical = StageManager.Instance.Debuffs?.IsCriticalSealed != true
            && DamageCalculator.RollCriticalChance(player.CriticalChance.CurrentValue);
        double damage = player.CalculateTapDamage(RageClickManager.Instance.RageGaugeMultiplier, isCritical);

        Player.Instance.PlayAttack((RectTransform)StageManager.Instance.CurrentMonster.transform, isCritical, damage);
        ArtifactProgressTracker.Instance.AddTapCount(); // 유물 진행도 갱신
        RageClickManager.Instance.HandleAttackClicked();
        DropManager.Instance.DropGold(damage);
    }
}
