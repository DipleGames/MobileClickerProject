using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;

public class ClickHandler : MonoBehaviour, IPointerDownHandler
{
    /// <summary>
    /// 플레이어 공격과 기본 검기 연출을 재생하고 몬스터 피해와 보상을 처리한다.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (GameManager.Instance.IsPaused) return;
        
        bool isCritical = CriticalChanceManager.Instance.IsCritical();
        double damage = DamageCalculator.CalculateDamage(AttackManager.Instance.CurrentValue, isCritical, 1f);

        Player.Instance.PlayAttack((RectTransform)StageManager.Instance.CurrentMonster.transform, isCritical, damage);
        ArtifactProgressTracker.Instance.AddTapCount(); // 유물 진행도 갱신
        RageClickManager.Instance.HandleAttackClicked();
        // StageManager.Instance.CurrentMonster.TakeDamage(false, damage);
        DropManager.Instance.DropGold(damage);
    }
}
