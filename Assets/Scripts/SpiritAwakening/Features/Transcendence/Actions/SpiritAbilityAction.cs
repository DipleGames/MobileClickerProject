using System;
using BreakInfinity;
using UnityEngine;

/// <summary>초월 공격의 반복 일정과 한 타를 실행하는 규약이다. 남은 시간은 전투 정령이 보관한다.</summary>
[Serializable]
public abstract class SpiritAbilityAction
{
    [SerializeField, Min(0f)] private float _delay; // 발동에서 첫 공격까지의 전투 시간이다.
    [SerializeField, Range(1, 30)] private int _count = 1; // 발동 한 번에 실행하는 공격 횟수다.
    [SerializeField, Min(0f)] private float _interval = 0.1f; // 연속 공격 사이의 전투 시간이다.
    [SerializeField] private AudioClip _chargeSound; // 발동 시 한 번 재생할 준비음이다.
    [SerializeField] private AudioClip _strikeSound; // 발사 또는 타격마다 재생할 짧은 효과음이다.

    public float Delay => _delay;
    public int Count => _count;
    public float Interval => _interval;
    internal virtual bool IsDirectHit => true;

    /// <summary>발동 피해 중 이번 타격에 적용할 배율을 구한다. 일반 투사체는 발마다 전량 적용한다.</summary>
    internal virtual double CalculateHitMultiplier(int index, float missingHealth)
    {
        return 1d;
    }

    /// <summary>설명의 공격 횟수를 실제 반복 횟수와 일치시킨다.</summary>
    public virtual string FormatDescription(string template)
    {
        return template.Replace("{count}", Count.ToString());
    }

    /// <summary>발동 시 첫 공격까지의 준비음을 한 번만 재생한다.</summary>
    public virtual void Prepare(Monster target, SpiritAbilityGraphic effects)
    {
        if (_chargeSound != null)
        {
            AudioManager.Instance?.PlaySoundEffect(_chargeSound);
        }
    }

    /// <summary>타격음을 재생한다. 마무리 전용음이 없으면 공통 타격음을 사용한다.</summary>
    protected void PlayStrike(AudioClip finisher = null)
    {
        AudioManager.Instance?.PlaySoundEffect(finisher != null ? finisher : _strikeSound);
    }

    /// <summary>발동 시 계산한 기준 피해량과 순번으로 이번 공격을 실행한다.</summary>
    public abstract void Execute(Monster target, BigDouble damage, int index, SpiritAbilityGraphic effects);
}
