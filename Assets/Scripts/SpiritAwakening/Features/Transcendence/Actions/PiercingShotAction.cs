using System;
using BreakInfinity;
using UnityEngine;

/// <summary>표식을 조준점으로 모으고 준비가 끝나는 순간 직선으로 관통한다.</summary>
[Serializable]
public sealed class PiercingShotAction : SpiritAbilityAction
{
    [SerializeField] private AnimationClip _impact; // 관통 순간 중심에서 재생할 타격 클립이다.
    [SerializeField] private Vector2 _size = new(180f, 180f); // 중심 타격 크기다.
    [SerializeField, Min(0f)] private float _extension = 170f; // 적 너머까지 뻗는 잔상의 길이다.

    [SerializeField, Min(0f)] private float _missingHealthBonus; // 적의 체력이 거의 없을 때 더하는 기본 위력의 배수다.

    /// <summary>관통 직전 대상이 잃은 체력 비율만큼 추가 위력을 적용한다.</summary>
    internal override double CalculateHitMultiplier(int index, float missingHealth)
    {
        return 1d + missingHealth * _missingHealthBonus;
    }

    /// <summary>잃은 체력에 비례하는 추가 피해의 최대 배수를 표시한다.</summary>
    public override string FormatDescription(string template)
    {
        return base.FormatDescription(template).Replace("{max}", (1d + _missingHealthBonus).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>평타 표식을 수렴시키고 발사 직전까지 정령의 빛을 모은다.</summary>
    public override void Prepare(Monster target, SpiritAbilityGraphic effects)
    {
        base.Prepare(target, effects);
        if (effects != null)
        {
            effects.Aim(target, Delay);
        }
    }

    /// <summary>조준이 끝난 대상에게 남은 체력 비율에 따른 피해를 주고 관통 경로의 빛을 남긴다.</summary>
    public override void Execute(Monster target, BigDouble damage, int index, SpiritAbilityGraphic effects)
    {
        RectTransform body = (RectTransform)target.transform;
        BigDouble maximum = target.currentMonsterData.MaxHealth;
        float lost = maximum > 0d ? 1f - Mathf.Clamp01((float)(target.CurrentMonsterHP / maximum).ToDouble()) : 0f;
        damage *= CalculateHitMultiplier(index, lost);
        if (effects != null)
        {
            effects.PlayPierce(target, _extension * (1f + 0.45f * lost));
        }
        PlayStrike();
        SkillEffectPlayer.PlayStrike(_impact, body, body.rect.center, _size, 2f);
        target.ApplyDamage(DamageRequest.CreateSpiritAbility(damage));
    }
}
