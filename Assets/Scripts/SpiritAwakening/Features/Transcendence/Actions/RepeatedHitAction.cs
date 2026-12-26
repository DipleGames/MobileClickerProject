using System;
using BreakInfinity;
using UnityEngine;

/// <summary>투사체 없이 대상 위에 타격 클립과 피해를 함께 재생한다.</summary>
[Serializable]
public sealed class RepeatedHitAction : SpiritAbilityAction
{
    [SerializeField] private AnimationClip _impact; // 한 타마다 재생할 타격 클립이다.
    [SerializeField] private Vector2 _size = new(260f, 260f); // 타격 클립의 표시 크기다.
    [SerializeField, Min(0.01f)] private float _speed = 1f; // 타격 클립의 재생 속도다.

    [SerializeField] private int[] _weights = Array.Empty<int>(); // 타수와 같은 개수로 지정하면 총 피해를 순번별 비율로 나눈다.
    [SerializeField] private bool _useSigil; // 타격 전 마법진과 폭발 파동을 표시할지 정한다.
    [SerializeField] private AudioClip _finisherSound; // 마지막 폭발에만 사용하는 효과음이다.
    [SerializeField, Range(0f, 1f)] private float _finisherShake; // 마지막 타격의 화면 흔들림 강도다.

    /// <summary>전투와 전투력 계산 모두 같은 순번별 피해 분배를 사용한다.</summary>
    internal override double CalculateHitMultiplier(int index, float missingHealth)
    {
        return CalculateShare(index);
    }

    /// <summary>지정한 타격 비율이 모두 유효할 때만 총 피해를 배분한다.</summary>
    public double CalculateShare(int index)
    {
        if (_weights == null || _weights.Length != Count)
        {
            return 1d / Count;
        }
        double total = 0d;
        foreach (int weight in _weights)
        {
            if (weight <= 0)
            {
                return 1d / Count;
            }
            total += weight;
        }
        return _weights[index] / total;
    }

    /// <summary>마법진으로 입자를 모으고 연타가 끝날 때까지 문양을 유지한다.</summary>
    public override void Prepare(Monster target, SpiritAbilityGraphic effects)
    {
        base.Prepare(target, effects);
        if (effects != null && _useSigil)
        {
            effects.FormSigil(target, Delay, Interval * (Count - 1));
        }
    }

    /// <summary>총 피해를 순번에 맞게 분배하고 마지막 타격에 충격파와 흔들림을 더한다.</summary>
    public override void Execute(Monster target, BigDouble damage, int index, SpiritAbilityGraphic effects)
    {
        bool final = index == Count - 1;
        float progress = Count > 1 ? index / (Count - 1f) : 1f;
        RectTransform body = (RectTransform)target.transform;
        float scale = _useSigil ? Mathf.Lerp(0.5f, 1.15f, progress * progress) : 1f;
        SkillEffectPlayer.PlayStrike(_impact, body, body.rect.center, _size * scale, _speed);
        PlayStrike(final ? _finisherSound : null);
        if (effects != null && _useSigil)
        {
            effects.PlayBlast(target, progress);
        }
        if (final && _finisherShake > 0f)
        {
            ScreenShakeManager.Instance?.ShakeSkill(_finisherShake);
        }
        target.ApplyDamage(DamageRequest.CreateSpiritAbility(damage * CalculateHitMultiplier(index, 0f)));
    }
}
