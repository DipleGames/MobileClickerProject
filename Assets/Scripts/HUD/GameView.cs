using BreakInfinity;
using UnityEngine;
using UnityEngine.Serialization;

public class GameView : MonoBehaviour
{
    [FormerlySerializedAs("topPanelRT")]
    [SerializeField] private RectTransform _topPanelRT;

    [SerializeField] private RectTransform _healthBar;

    private Monster _monster; // 피해량을 표시할 전투 대상이다.
    private DropManager _dropManager; // 이번 정산에서 실제로 지급된 골드를 알린다.

    /// <summary>전투 화면이 열린 동안 피해량과 골드 획득량을 표시한다.</summary>
    private void OnEnable()
    {
        _monster = StageManager.Instance.CurrentMonster;
        _dropManager = DropManager.Instance;
        _monster.DamageTaken += ShowDamageText;
        _dropManager.OnGoldSettled += ShowGoldGainText;
    }

    /// <summary>전투 화면을 닫을 때 피해와 골드 정산 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_monster != null)
        {
            _monster.DamageTaken -= ShowDamageText;
        }
        if (_dropManager != null)
        {
            _dropManager.OnGoldSettled -= ShowGoldGainText;
        }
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

    /// <summary>
    /// 전투 영역에 골드 획득량을 표시한다.
    /// </summary>
    private void ShowGoldGainText(BigDouble amount)
    {
        GoldGainText text = PoolManager.Instance.Get<GoldGainText>();
        text.SetText(amount);
    }
}
