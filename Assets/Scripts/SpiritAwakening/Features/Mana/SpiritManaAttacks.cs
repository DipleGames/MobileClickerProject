using BreakInfinity;
using UnityEngine;

/// <summary>스킬 장착 및 쿨타임과 무관하게 방출에서 파생되는 분열탄, 공명탄, 강림탄을 관리한다.</summary>
public sealed class SpiritManaAttacks
{
    private bool _useUpperArc; // 공명탄을 발사할 때마다 위아래 궤적을 번갈아 사용한다.
    private int _avatarShots; // 이번 강림에서 남은 초당 발사 횟수다.
    private float _untilNextShot; // 다음 강림 공격까지 남은 전투 시간이다.
    private Vector2 _muzzle; // 화면 흔들림을 함께 따르는 전투 영역 기준 발사점이다.
    private BigDouble _avatarDamage; // 소환 순간에 확정한 강림탄 한 발의 피해다.

    internal SpiritManaSplit Split { get; set; }
    internal SpiritManaResonance Resonance { get; set; }
    internal SpiritManaAvatar Avatar { get; set; }

    /// <summary>방출할 때 분열탄과 강림탄에 각자의 초월 배율을 적용하고 폭주 시에만 강림을 시작한다.</summary>
    internal bool HandleRelease(Monster target, BigDouble attack, bool overload, in SpiritTranscendenceBonuses bonuses)
    {
        if (Split != null)
        {
            BigDouble damage = attack * (Split.DamageMultiplier * bonuses.Split);
            for (int i = 0; i < SpiritManaSplit.ShotCount; i++)
            {
                TryLaunch(target, damage, Split.Visual, i % 2 == 0 ? 175f : -85f);
            }
        }

        _useUpperArc = false;
        if (!overload || Avatar == null)
        {
            return false;
        }

        _muzzle = Avatar.PlaySummon((RectTransform)target.transform);
        _avatarDamage = attack * (Avatar.DamageMultiplier * bonuses.Avatar);
        _avatarShots = Avatar.Seconds;
        _untilNextShot = 0f;
        TickAvatar(target, 0f, true);
        return true;
    }

    /// <summary>공명이 열렸으면 용사 탭마다 초월 보조 배율을 적용한 공명탄을 쏘고 궤적을 바꾼다.</summary>
    internal void FireResonance(Monster target, double resonanceMultiplier)
    {
        if (Resonance == null || target == null || !target.CanTakeDamage)
        {
            return;
        }

        BigDouble damage = Spirit.CalculateBasicAttackPower() * (Resonance.DamageMultiplier * resonanceMultiplier);
        if (TryLaunch(target, damage, Resonance.Visual, _useUpperArc ? 68f : -42f))
        {
            _useUpperArc = !_useUpperArc;
        }
    }

    /// <summary>소환 직후부터 초당 한 번 현재 적을 공격한다. 구속과 대상 공백 중의 타격은 보류하지 않는다.</summary>
    internal void TickAvatar(Monster target, float elapsed, bool canAttack)
    {
        if (_avatarShots <= 0)
        {
            return;
        }

        _untilNextShot -= elapsed;
        while (_avatarShots > 0 && _untilNextShot <= 0f)
        {
            _avatarShots--;
            _untilNextShot += 1f;
            if (canAttack)
            {
                Vector3 origin = target.transform.parent.TransformPoint(_muzzle);
                TryLaunch(target, _avatarDamage, Avatar.Visual, 30f, origin);
            }
        }
    }

    /// <summary>추가 탄도 공용 풀에서 가져와 마력을 다시 얻지 않는 각성 직격으로 발사한다.</summary>
    private static bool TryLaunch(Monster target, BigDouble damage, SpiritManaVisual visual, float arc, Vector3? origin = null)
    {
        SpiritProjectile shot = PoolManager.Instance.Get<SpiritProjectile>();
        if (shot == null)
        {
            return false;
        }

        shot.LaunchMana(target, damage, visual, arc, origin);
        return true;
    }

    /// <summary>독립 전투로 이동하면 공명탄 궤적을 초기화하고 남은 강림탄을 취소한다.</summary>
    internal void ResetCombat()
    {
        _useUpperArc = false;
        _avatarShots = 0;
        _untilNextShot = 0f;
    }

    /// <summary>프로필이 바뀌면 이전 프로필에서 해금한 추가 공격을 해제한다.</summary>
    internal void ReleaseFeatures()
    {
        ResetCombat();
        Split = null;
        Resonance = null;
        Avatar = null;
    }
}
