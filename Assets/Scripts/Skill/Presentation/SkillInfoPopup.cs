using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillInfoPopup : Popup
{
    [SerializeField] private Image _icon; // 선택한 스킬의 아이콘이다.
    [SerializeField] private TextMeshProUGUI _title; // 스킬 이름이다.
    [SerializeField] private TextMeshProUGUI _description; // 설정에 작성된 스킬 효과 설명이다.
    [SerializeField] private TextMeshProUGUI _cooldown; // 유물과 축복을 적용한 재사용 시간이다.
    [SerializeField] private TMP_Text _currentLevel; // 현재 피해 행의 레벨 또는 미습득 미리보기다.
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

    /// <summary>스킬 이름과 설명을 표시하고 피해 비교표에서 현재 레벨 또는 미습득 시 1레벨을 안내한다.</summary>
    public void Show(SkillRuntime skill)
    {
        SkillConfig config = skill.Config;
        int level = skill.Data.isUnlocked ? skill.Data.skillLevel : 1;
        _icon.sprite = config.skillIcon;
        _title.text = config.skillName;
        _description.text = config.skillDesc;
        RefreshCooldown(skill);
        _currentLevel.text = skill.Data.isUnlocked ? $"현재  Lv.{level}" : "미리보기  Lv.1";
        (_baseDamage.text, _damage.text) = FormatDamage(config, level);

        SkillUpgradeSettings settings = config.upgradeSettings;
        if (settings != null && settings.TryGetUpgradeCost(level, out _))
        {
            _nextLevel.text = $"다음  Lv.{level + 1}";
            (_nextBaseDamage.text, _nextDamage.text) = FormatDamage(config, level + 1);
        }
        else
        {
            _nextLevel.text = "다음 단계";
            _nextBaseDamage.text = string.Empty;
            _nextDamage.text = settings != null && settings.maxLevel > 0 && level >= settings.maxLevel
                ? "최대 레벨"
                : "강화 불가";
        }

        Open();
    }

    /// <summary>팝업을 다시 열지 않고 다음 시전에 적용할 재사용 시간을 표시한다.</summary>
    internal void RefreshCooldown(SkillRuntime skill)
    {
        _cooldown.text = $"{skill.CalculateCooldown(SkillManager.GetCooldownMultiplier()):0.##}초";
    }

    /// <summary>다단·조건부 피해는 두 열로 나누고 단일 공격과 저주는 발동 단위를 포함해 오른쪽에 표시한다.</summary>
    private static (string BaseDamage, string Damage) FormatDamage(SkillConfig config, int level)
    {
        double factor = config.CalculateDamageMultiplier(level).ToDouble();
        return config.skillEffect switch
        {
            CurseEffect curse => (string.Empty, curse.Kind switch
            {
                CurseKind.Poison => $"초당 {factor:0.##}배",
                CurseKind.Bleed => $"중첩당 초당 {factor:0.##}배",
                CurseKind.Mark => $"폭발 {factor:0.##}배",
                CurseKind.Shock => $"감전당 {factor:0.##}배",
                CurseKind.Death => $"다음 적 {factor:0.##}배",
                _ => $"{factor:0.##}배"
            }),
            BladeRain rain => ($"한 타 {factor:0.##}배", $"총 {factor * rain.HitCount:0.##}배"),
            Execution execution => ($"기본 {factor:0.##}배", $"처형 {factor * execution.DamageMultiplier:0.##}배"),
            RageBurst => ($"기본 {factor:0.##}배", $"최대 {factor * RageClickManager.MaxRageMultiplier:0.##}배"),
            _ => (string.Empty, $"{factor:0.##}배")
        };
    }
}
