using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillInfoPopup : Popup
{
    [SerializeField] private Image _icon; // 선택한 스킬의 아이콘이다.
    [SerializeField] private TextMeshProUGUI _title; // 스킬 이름이다.
    [SerializeField] private TextMeshProUGUI _level; // 습득 상태와 표시 기준 레벨이다.
    [SerializeField] private TextMeshProUGUI _description; // 설정에 작성된 스킬 효과 설명이다.
    [SerializeField] private TextMeshProUGUI _cooldown; // 유물과 축복을 적용한 재사용 시간이다.
    [SerializeField] private TextMeshProUGUI _damageLabel; // 계열에 따라 피해의 기준 능력치를 표시한다.
    [SerializeField] private TextMeshProUGUI _damage; // 현재 레벨의 피해 계수다.
    [SerializeField] private TextMeshProUGUI _nextDamage; // 다음 레벨의 계수 또는 강화 제한 안내다.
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

    /// <summary>재사용 시간과 주문력 기준의 현재·다음 피해를 표시하며 미습득 스킬은 1레벨로 안내한다.</summary>
    public void Show(SkillRuntime skill)
    {
        SkillConfig config = skill.Config;
        int level = skill.Data.isUnlocked ? skill.Data.skillLevel : 1;
        _icon.sprite = config.skillIcon;
        _title.text = config.skillName;
        _level.text = skill.Data.isUnlocked ? $"Lv.{level}" : "미습득 · Lv.1 미리보기";
        _description.text = config.skillDesc;
        RefreshCooldown(skill);
        _damageLabel.text = "주문력 대비 피해";
        _damage.text = FormatDamage(config, level);

        SkillUpgradeSettings settings = config.upgradeSettings;
        if (settings != null && settings.TryGetUpgradeCost(level, out _))
        {
            _nextDamage.text = FormatDamage(config, level + 1);
        }
        else
        {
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

    /// <summary>공격과 저주의 레벨별 계수를 발동 단위와 타격 수에 맞춰 표시한다.</summary>
    private static string FormatDamage(SkillConfig config, int level)
    {
        double factor = config.CalculateDamageMultiplier(level).ToDouble();
        return config.skillEffect switch
        {
            CurseEffect curse => curse.Kind switch
            {
                CurseKind.Poison => $"초당 {factor:0.##}배",
                CurseKind.Bleed => $"중첩당 초당 {factor:0.##}배",
                CurseKind.Mark => $"폭발 {factor:0.##}배",
                CurseKind.Shock => $"감전당 {factor:0.##}배",
                CurseKind.Death => $"다음 적 {factor:0.##}배",
                _ => $"{factor:0.##}배"
            },
            BladeRain rain => $"한 타 {factor:0.##}배 · 총 {factor * rain.HitCount:0.##}배",
            Execution execution => $"기본 {factor:0.##}배 · 처형 {factor * execution.DamageMultiplier:0.##}배",
            RageBurst => $"기본 {factor:0.##}배 · 최대 {factor * RageClickManager.MaxRageMultiplier:0.##}배",
            _ => $"{factor:0.##}배"
        };
    }
}
