using BreakInfinity;
using UnityEngine;
using UnityEngine.Serialization;

public class GameView : MonoBehaviour
{
    [FormerlySerializedAs("topPanelRT")]
    [SerializeField] private RectTransform _topPanelRT;

    [SerializeField] private RectTransform _healthBar;

    private Monster _monster; // 피해량을 표시할 전투 대상이다.

    /// <summary>전투 화면이 열린 동안 피해 숫자를 표시하도록 판정 결과를 구독한다.</summary>
    private void OnEnable()
    {
        _monster = StageManager.Instance.CurrentMonster;
        _monster.DamageResolved += HandleDamageResolved;
    }

    /// <summary>전투 화면을 닫을 때 피해 판정 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_monster != null)
        {
            _monster.DamageResolved -= HandleDamageResolved;
        }
    }

    /// <summary>한 번의 판정에서 기존 순서대로 저주 추가 피해와 본 피해를 각각 표시한다.</summary>
    private void HandleDamageResolved(DamageResult result)
    {
        if (result.BonusDamage > 0d)
        {
            ShowDamageText(result.BonusDamage, DamageType.Skill);
        }
        ShowDamageText(result.Damage, result.Request.Type);
    }

    /// <summary>
    /// 몬스터 주변에 피해량을 띄우고 체력바 하단을 이동 한계로 전달한다.
    /// </summary>
    private void ShowDamageText(BigDouble amount, DamageType damageType)
    {
        DamageText text = PoolManager.Instance.Get<DamageText>();
        Vector3 healthBarBottom = _healthBar.TransformPoint(new Vector3(0f, _healthBar.rect.yMin));
        text.SetText(amount, healthBarBottom, damageType);
    }
}
