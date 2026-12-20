using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArtifactInfoPanel : MonoBehaviour
{
    [SerializeField] private Image _icon; // 선택한 유물의 아이콘이다.
    [SerializeField] private TextMeshProUGUI _name; // 유물 이름이다.
    [SerializeField] private TextMeshProUGUI _description; // 유물 설정에 작성된 설명이다.
    [SerializeField] private TextMeshProUGUI _effect; // 유물의 보유 효과와 수치다.
    [SerializeField] private TextMeshProUGUI _condition; // 하단에 표시할 해금 조건이다.

    /// <summary>선택한 유물의 아이콘, 이름, 설명, 보유 효과와 해금 조건을 표시한다.</summary>
    public void SetArtifactInfoPanel(int artifactId)
    {
        ArtifactConfig artifactConfig = ArtifactManager.Instance.Artifacts[artifactId].Config;

        _icon.sprite = artifactConfig.icon;
        _icon.enabled = artifactConfig.icon != null;
        _name.text = artifactConfig.artifactName;
        _description.text = artifactConfig.description;
        _effect.text = CreateEffectText(artifactConfig);
        _condition.text = $"<color=#FFDA89>해금 조건</color>   {CreateConditionText(artifactConfig)}";
    }

    /// <summary>해금 조건의 종류에 맞춰 목표 수치와 단위를 표시한다.</summary>
    private string CreateConditionText(ArtifactConfig artifactConfig)
    {
        var condition = artifactConfig.condition;
        string value = condition.requiredValue.ToString("N0");

        return condition.conditionType switch
        {
            ArtifactConditionType.TapCount => $"누적 터치 {value}회 달성",
            ArtifactConditionType.BossKillCount => $"보스 {value}회 처치",
            ArtifactConditionType.AdWatchCount => $"광고 {value}회 시청",
            ArtifactConditionType.HighestStage => $"스테이지 {value} 도달",
            ArtifactConditionType.SkillUseCount => $"스킬 {value}회 사용",
            _ => "알 수 없는 해금 조건"
        };
    }

    /// <summary>보유 효과를 한 줄씩 나열하고 증감 부호와 수치를 강조한다.</summary>
    private string CreateEffectText(ArtifactConfig artifactConfig)
    {
        if (artifactConfig.effects == null || artifactConfig.effects.Count == 0)
        {
            return "보유 효과 없음";
        }

        List<string> effectTexts = new();

        foreach (var effect in artifactConfig.effects)
        {
            if (effect == null)
            {
                continue;
            }

            string label = effect.effectType switch
            {
                ArtifactEffectType.AttackPower => "공격력",
                ArtifactEffectType.CriticalChance => "치명타 확률",
                ArtifactEffectType.CriticalValue => "치명타 피해량",
                ArtifactEffectType.GoldGain => "골드 획득량",
                ArtifactEffectType.SpiritDamage => "정령 공격력",
                ArtifactEffectType.SkillDamage => "스킬 피해량",
                ArtifactEffectType.SkillCooldown => "스킬 쿨타임",
                ArtifactEffectType.OfflineReward => "오프라인 보상",
                _ => null
            };

            if (label == null)
            {
                effectTexts.Add("알 수 없는 효과");
                continue;
            }

            string sign = effect.effectType == ArtifactEffectType.SkillCooldown ? "-" : "+";
            string unit = effect.effectType == ArtifactEffectType.CriticalChance ? "%p" : "%";
            effectTexts.Add($"{label}  <color=#BBEF91>{sign}{effect.value * 100:0.##}{unit}</color>");
        }

        return effectTexts.Count == 0 ? "보유 효과 없음" : string.Join("\n", effectTexts);
    }

    /// <summary>확인 버튼을 누르면 유물 정보 패널을 닫는다.</summary>
    public void HidePanel()
    {
        gameObject.SetActive(false);
    }
}
