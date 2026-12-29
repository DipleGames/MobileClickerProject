using BreakInfinity;
using UnityEngine;
using UnityEngine.Serialization;

public class GameView : MonoBehaviour
{
    [FormerlySerializedAs("topPanelRT")]
    [SerializeField] private RectTransform _topPanelRT;

    [SerializeField] private RectTransform _healthBar;

    private Monster _monster; // 피해량을 표시할 전투 대상이다.
    private int _heroSlot; // 용사 평타와 치명타가 공유하는 표시 순번이다.
    private int _spiritSlot; // 정령 피해의 표시 순번이다.
    private int _skillSlot; // 공격 스킬의 표시 순번이다.
    private int _curseSlot; // 저주와 추가 피해의 표시 순번이다.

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

    /// <summary>저주 추가 피해와 본 피해를 순서대로 표시하고 같은 타격의 체력바 기준점을 공유한다.</summary>
    private void HandleDamageResolved(DamageResult result)
    {
        Vector3 healthBarBottom = _healthBar.TransformPoint(new Vector3(0f, _healthBar.rect.yMin));
        if (result.BonusDamage > 0d)
        {
            ShowDamageText(result.BonusDamage, DamageType.Skill, healthBarBottom, true);
        }
        ShowDamageText(result.Damage, result.Request.Type, healthBarBottom, result.Request.Source == DamageSource.Curse);
    }

    /// <summary>공격 종류별 순번을 배정하고 계층 보스는 얼굴을 가리지 않게 타격 기준점 가까이 표시한다.</summary>
    private void ShowDamageText(BigDouble amount, DamageType damageType, Vector3 healthBarBottom, bool isCurse)
    {
        int slot = damageType switch
        {
            DamageType.SpiritAttack or DamageType.SpiritCriticalAttack => _spiritSlot++,
            DamageType.Skill => isCurse ? _curseSlot++ : _skillSlot++,
            _ => _heroSlot++
        };
        DamageText text = PoolManager.Instance.Get<DamageText>();
        float offsetY = StageManager.Instance.IsLayerBoss ? -140f : 0f;
        text.SetText(amount, healthBarBottom, damageType, slot, isCurse, offsetY);
    }
}
