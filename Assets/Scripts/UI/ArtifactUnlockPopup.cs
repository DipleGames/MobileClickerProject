using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ArtifactUnlockPopup : Popup
{
    [SerializeField] private GameObject _overlay;
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private TextMeshProUGUI _condition;
    [SerializeField] private TextMeshProUGUI _effect;
    [SerializeField] private ParticleSystem _unlockParticle;

    public GameObject Overlay => _overlay;

    public override void Open()
    {
        base.Open();

        _unlockParticle.Play();
    }

    public override void Close()
    {
        base. Close();

        _unlockParticle.Stop();
        _overlay.SetActive(false);
    }

    public void SetArtifactUnlockPopup(int artifactId)
    {
        ArtifactConfig artifactConfig = ArtifactManager.Instance.Artifacts[artifactId].Config;

        _icon.sprite = artifactConfig.icon;
        _name.text = artifactConfig.artifactName;
        _condition.text = CreateConditionText(artifactConfig);
        _effect.text = CreateEffectText(artifactConfig);
    }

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

    private string CreateEffectText(ArtifactConfig artifactConfig)
    {
        List<string> effectTexts = new();

        foreach (var effect in artifactConfig.effects)
        {
            string value = $"{effect.value * 100:0.##}%";

            string text = effect.effectType switch
            {
                ArtifactEffectType.AttackPower => $"공격력 +{value}",
                ArtifactEffectType.CriticalChance => $"치명타 확률 +{value}",
                ArtifactEffectType.CriticalDamage => $"치명타 피해량 +{value}",
                ArtifactEffectType.GoldGain => $"골드 획득량 +{value}",
                ArtifactEffectType.SpiritDamage => $"정령 공격력 +{value}",
                ArtifactEffectType.SkillDamage => $"스킬 피해량 +{value}",
                ArtifactEffectType.SkillCooldown => $"스킬 쿨타임 -{value}",
                ArtifactEffectType.OfflineReward => $"오프라인 보상 +{value}",
                _ => "알 수 없는 효과"
            };

            effectTexts.Add(text);
        }

        return string.Join("\n", effectTexts);
    }
}
