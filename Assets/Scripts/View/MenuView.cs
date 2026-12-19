using UnityEngine;

public class MenuView : MonoBehaviour
{
    [SerializeField] private ActionRowUI _attackRow; // 용사 공격력 강화 행이다.
    [SerializeField] private ActionRowUI _abilityRow; // 주문력 강화 행이다.
    [SerializeField] private ActionRowUI _dropRow; // 골드 드롭 확률 강화 행이다.
    [SerializeField] private ActionRowUI _criticalChanceRow; // 용사 치명타 확률 강화 행이다.
    [SerializeField] private ActionRowUI _criticalValueRow; // 용사 치명타 피해 강화 행이다.
    [SerializeField] private ActionRowUI _spiritPowerRow; // 정령 공격력 강화 행이다.
    [SerializeField] private ActionRowUI _spiritIntervalRow; // 정령 공격 간격 강화 행이다.
    [SerializeField] private ActionRowUI _spiritCriticalChanceRow; // 정령 치명타 확률 강화 행이다.
    [SerializeField] private ActionRowUI _spiritCriticalValueRow; // 정령 치명타 피해 강화 행이다.

    private StatUpgradeRow[] _rows; // 씬에 배치된 강화 행과 스탯의 연결이다.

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
            new(_spiritIntervalRow, spirit.AttackInterval, "정령 공격 간격", value => $"{value:0.###}초")
        };
    }

    /// <summary>강화 버튼과 레벨 변경을 연결하고 현재 수치를 표시한다.</summary>
    private void OnEnable()
    {
        foreach (var row in _rows)
        {
            row.Bind();
        }
    }

    /// <summary>메뉴가 비활성화되면 강화 행의 구독을 정리한다.</summary>
    private void OnDisable()
    {
        foreach (var row in _rows)
        {
            row.Unbind();
        }
    }

    /// <summary>현재와 다음 확률을 구별할 수 있도록 소수 두 자리까지 표시한다.</summary>
    private static string FormatChance(double value)
    {
        return $"{value:0.##}%";
    }

    /// <summary>치명타 피해를 배율로 표시한다.</summary>
    private static string FormatCriticalDamage(double value)
    {
        return $"{value:0.##}배";
    }

    /// <summary>스킬 전용 View에 목록 생성을 요청한다.</summary>
    public void CreateSkillButtons()
    {
        ViewContainer.Instance.skillView.CreateSkillButtons();
    }

    /// <summary>개인정보 처리방침 페이지를 연다.</summary>
    public void OpenPrivacyPolicy()
    {
        PrivacyPolicyService.Open();
    }
}
