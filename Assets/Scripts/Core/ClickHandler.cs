using UnityEngine;
using UnityEngine.EventSystems;

public class ClickHandler : MonoBehaviour, IPointerDownHandler
{
    /// <summary>터치마다 치명타를 한 번 판정하고 분노 갱신 전 계산한 피해를 검기와 골드 드롭에 전달한다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (GameManager.Instance.IsPaused)
        {
            return;
        }

        bool isCritical = CriticalChanceManager.Instance.IsCritical();
        double damage = DamageCalculator.CalculateBasicAttackDamage
        (
            AttackManager.Instance.CurrentValue,
            RageClickManager.Instance.RageGaugeMultiplier,
            defense: 1d,
            criticalMultiplier: isCritical ? CriticalValueManager.Instance.CurrentValue : 1d
        );

        Player.Instance.PlayAttack((RectTransform)StageManager.Instance.CurrentMonster.transform, isCritical, damage);
        ArtifactProgressTracker.Instance.AddTapCount(); // 유물 진행도 갱신
        RageClickManager.Instance.HandleAttackClicked();
        DropManager.Instance.DropGold(damage);
    }
}
