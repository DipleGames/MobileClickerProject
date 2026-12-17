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

    /// <summary>강화 행마다 표시할 스탯과 수치 형식을 지정한다.</summary>
    private void Awake()
    {
        PlayerStats player = StatManager.Instance.Player;
        SpiritStats spirit = StatManager.Instance.Spirit;

        _rows = new StatUpgradeRow[]
        {
            new(_attackRow, player.Attack, "공격력 강화", FormatAttack),
            new(_abilityRow, player.Ability, "주문력 강화", value => $"강화 주문력 {NumberFormatter.Format(value)}"),
            new(_dropRow, player.DropChance, "드롭 확률 강화", value => $"드롭 확률 {NumberFormatter.FormatPercent(value)}"),
            new(_criticalChanceRow, player.CriticalChance, "치명타 확률 강화", FormatCriticalChance),
            new(_criticalValueRow, player.CriticalDamage, "치명타 데미지 강화", FormatCriticalDamage),
            new(_spiritPowerRow, spirit.Attack, "정령 공격력 강화", FormatAttack),
            new(_spiritIntervalRow, spirit.AttackInterval, "정령 공격 간격 강화", value => $"공격 간격 {value:0.###}초"),
            new(_spiritCriticalChanceRow, spirit.CriticalChance, "정령 치명타 확률 강화", FormatCriticalChance),
            new(_spiritCriticalValueRow, spirit.CriticalDamage, "정령 치명타 데미지 강화", FormatCriticalDamage)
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

    /// <summary>용사와 정령의 강화 공격력을 공통 단위로 표시한다.</summary>
    private static string FormatAttack(double value)
    {
        return $"강화 공격력 {NumberFormatter.Format(value)}";
    }

    /// <summary>강화로 얻은 치명타 확률을 백분율로 표시한다.</summary>
    private static string FormatCriticalChance(double value)
    {
        return $"치명타 확률 {NumberFormatter.FormatPercent(value)}";
    }

    /// <summary>치명타 피해 배율을 소수 둘째 자리까지 표시한다.</summary>
    private static string FormatCriticalDamage(double value)
    {
        return $"치명타 피해 {value:0.##}배";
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
