using BreakInfinity;
using UnityEngine;

public class MenuView : MonoBehaviour
{
    [SerializeField] private StatUpgradePopup _upgradePopup; // 용사와 정령이 공유하는 강화 단위 선택창이다.
    [SerializeField] private StatUpgradeDisplay _attackRow; // 용사 공격력 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _abilityRow; // 주문력 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _dropRow; // 골드 드롭 확률 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _criticalChanceRow; // 용사 치명타 확률 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _criticalValueRow; // 용사 치명타 피해 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _spiritPowerRow; // 정령 공격력 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _spiritIntervalRow; // 정령 공격 간격 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _spiritCriticalChanceRow; // 정령 치명타 확률 강화 행이다.
    [SerializeField] private StatUpgradeDisplay _spiritCriticalValueRow; // 정령 치명타 피해 강화 행이다.

    private StatUpgradeRow[] _rows; // 씬에 배치된 강화 행과 스탯의 연결이다.
    private GoldManager _goldManager; // 잔액이 바뀌면 일괄 강화 가능 단계를 갱신한다.

    /// <summary>씬에 배치한 용사와 정령 강화 행에 스탯과 표시 형식을 연결한다.</summary>
    private void Awake()
    {
        PlayerStats player = StatManager.Instance.Player;
        SpiritStats spirit = StatManager.Instance.Spirit;

        _rows = new StatUpgradeRow[]
        {
            new(_attackRow, player.Attack, "공격력", NumberFormatter.FormatUpgradeValue),
            new(_abilityRow, player.Ability, "주문력", NumberFormatter.FormatUpgradeValue),
            new(_criticalValueRow, player.CriticalDamage, "치명타 피해", FormatCriticalDamage),
            new(_criticalChanceRow, player.CriticalChance, "치명타 확률", FormatChance),
            new(_dropRow, player.DropChance, "골드 드롭 확률", FormatChance),

            new(_spiritPowerRow, spirit.Attack, "정령 공격력", NumberFormatter.FormatUpgradeValue),
            new(_spiritCriticalValueRow, spirit.CriticalDamage, "정령 치명타 피해", FormatCriticalDamage),
            new(_spiritCriticalChanceRow, spirit.CriticalChance, "정령 치명타 확률", FormatChance),
            new(_spiritIntervalRow, spirit.AttackInterval, "정령 공격 간격", value => $"{value.ToDouble():0.###}초")
        };
    }

    /// <summary>강화 단위와 잔액 변경을 구독하고 각 행을 현재 선택에 맞춰 표시한다.</summary>
    private void OnEnable()
    {
        _goldManager = GoldManager.Instance;
        _goldManager.OnGoldChanged += HandleGoldChanged;
        _upgradePopup.ModeChanged += UpdateUpgradeRows;
        foreach (var row in _rows)
        {
            row.Bind(_upgradePopup.Mode);
        }
    }

    /// <summary>메뉴가 비활성화되면 강화 단위, 잔액과 각 행의 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= HandleGoldChanged;
        }
        if (_upgradePopup != null)
        {
            _upgradePopup.ModeChanged -= UpdateUpgradeRows;
        }
        foreach (var row in _rows)
        {
            row.Unbind();
        }
    }

    /// <summary>현재 강화 단위로 용사와 정령의 예상 수치와 비용을 함께 갱신한다.</summary>
    private void UpdateUpgradeRows()
    {
        foreach (var row in _rows)
        {
            row.UpdatePreview(_upgradePopup.Mode);
        }
    }

    /// <summary>잔액에 따라 구매 수량이 달라지는 일괄 강화만 다시 계산한다.</summary>
    private void HandleGoldChanged()
    {
        if (_upgradePopup.Mode != StatUpgradeMode.Single)
        {
            UpdateUpgradeRows();
        }
    }

    /// <summary>현재와 다음 확률을 구별할 수 있도록 소수 두 자리까지 표시한다.</summary>
    private static string FormatChance(BigDouble value)
    {
        return $"{value.ToDouble():0.##}%";
    }

    /// <summary>복리로 커진 치명타 피해 배율은 다른 강화 수치와 같은 단위로 줄여 표시한다.</summary>
    private static string FormatCriticalDamage(BigDouble value)
    {
        return $"{NumberFormatter.FormatUpgradeValue(value)}배";
    }

    /// <summary>개인정보 처리방침 페이지를 연다.</summary>
    public void OpenPrivacyPolicy()
    {
        PrivacyPolicyService.Open();
    }
}
