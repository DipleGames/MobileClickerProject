using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillInfoPopup : Popup
{
    [SerializeField] private Image _icon; // 선택한 스킬의 아이콘이다.
    [SerializeField] private TextMeshProUGUI _title; // 스킬 이름이다.
    [SerializeField] private TextMeshProUGUI _description; // 설정에 작성된 스킬 효과 설명이다.
    [SerializeField] private TextMeshProUGUI _cooldown; // 유물과 축복을 적용한 재사용 시간이다.
    [SerializeField] private TMP_Text _currentLevel; // 첫 행에 보유 레벨을 표시하고 미습득 시 1레벨을 표시한다.
    [SerializeField] private TMP_Text _nextLevel; // 강화 가능한 경우에만 다음 레벨을 표시한다.
    [SerializeField] private TMP_Text _baseDamage; // 두 계수를 비교할 때 현재 한 타 또는 기본 피해를 표시한다.
    [SerializeField] private TMP_Text _damage; // 현재 레벨의 단일·총합·조건부 피해 계수다.
    [SerializeField] private TMP_Text _nextBaseDamage; // 다음 레벨의 한 타 또는 기본 피해다.
    [SerializeField] private TMP_Text _nextDamage; // 다음 레벨의 계수 또는 강화 제한 안내다.
    [SerializeField] private Button _closeButton; // 팝업 하단의 닫기 버튼이다.
    [SerializeField] private Button _backdropButton; // 팝업 뒤의 입력을 막고 바깥 터치로 닫는 버튼이다.

    /// <summary>공용 팝업의 닫기 동작을 버튼과 배경에 연결한다.</summary>
    private void OnEnable()
    {
        _closeButton.onClick.AddListener(Close);
        _backdropButton.onClick.AddListener(Close);
    }

    /// <summary>팝업 컨트롤러가 비활성화될 때 닫기 입력을 해제한다.</summary>
    private void OnDisable()
    {
        _closeButton.onClick.RemoveListener(Close);
        _backdropButton.onClick.RemoveListener(Close);
    }

    /// <summary>스킬 설명과 레벨별 피해를 표시하고 강화할 수 없으면 두 번째 행에 사유만 표시한다.</summary>
    public void Show(SkillRuntime skill)
    {
        SkillConfig config = skill.Config;
        int level = SkillDisplay.GetLevel(skill);
        _icon.sprite = config.skillIcon;
        _title.text = config.skillName;
        _description.text = SkillDisplay.FormatDescription(config);
        RefreshCooldown(skill);
        _currentLevel.text = $"Lv.{level}";
        (_baseDamage.text, _damage.text) = FormatDamage(config, level);

        SkillUpgradeSettings settings = config.upgradeSettings;
        if (settings != null && settings.TryGetUpgradeCost(level, out _))
        {
            _nextLevel.text = $"Lv.{level + 1}";
            (_nextBaseDamage.text, _nextDamage.text) = FormatDamage(config, level + 1);
        }
        else
        {
            _nextLevel.text = string.Empty;
            _nextBaseDamage.text = string.Empty;
            _nextDamage.text = SkillDisplay.IsMaxLevel(settings, level) ? "최대 레벨" : "강화 불가";
        }

        Open();
    }

    /// <summary>팝업을 다시 열지 않고 다음 시전의 재사용 시간만 초 단위로 갱신한다.</summary>
    internal void RefreshCooldown(SkillRuntime skill)
    {
        _cooldown.text = SkillDisplay.FormatCooldown(skill);
    }

    /// <summary>기본 계수에 피해 단위를 붙이고 다단·조건부 공격은 추가 계수를 오른쪽 열에 표시한다.</summary>
    private static (string BaseDamage, string Damage) FormatDamage(SkillConfig config, int level)
    {
        double factor = config.CalculateDamageMultiplier(level).ToDouble();
        string unit = SkillDisplay.GetDamageUnit(config.skillEffect);
        string damage = unit.Length == 0 ? $"{factor:0.##}배" : $"{unit} {factor:0.##}배";
        return config.skillEffect switch
        {
            BladeRain rain => (damage, $"총 {factor * rain.HitCount:0.##}배"),
            Execution execution => (damage, $"처형 {factor * execution.DamageMultiplier:0.##}배"),
            RageBurst => (damage, $"최대 {factor * RageClickManager.MaxRageMultiplier:0.##}배"),
            _ => (string.Empty, damage)
        };
    }
}
