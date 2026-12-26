using System;
using BreakInfinity;
using UnityEngine;

/// <summary>방출 후 일정 시간 적중한 본체 평타와 마력 공격을 기록한다.</summary>
[Serializable]
public sealed class TimeSealTrigger : ISpiritAbilityTrigger, ISpiritDescriptionSource
{
    [SerializeField, Min(0.1f)] private float _duration = 3f; // 봉인이 유지되는 전투 시간이다.

    /// <summary>실제 발동 설정으로 설명에 포함된 수치를 채운다.</summary>
    public string FormatDescription(string template)
    {
        return template.Replace("{duration}", _duration.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>봉인 하나의 저장소와 만료 시계를 생성한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Seal(_duration);
    }

    private sealed class Seal : SpiritAbilityState
    {
        private readonly float _duration; // 방출부터 폭발까지의 시간이다.
        private float _left; // 현재 적의 봉인 만료까지 남은 시간이다.
        private BigDouble _stored; // 이미 적중한 공격의 방어 적용 전 원본만 모은다.

        /// <summary>발동 시 사용할 시간을 보관한다.</summary>
        public Seal(float duration)
        {
            _duration = duration;
        }

        /// <summary>재방출이 더 빠르면 이전 기록을 먼저 정산하고 새 봉인을 건다.</summary>
        internal override void HandleRelease(bool overload)
        {
            Detonate();
            _left = _duration;
            Owner.Effects?.ShowFocus(Owner.Target, SpiritCue.Seal, 1, _duration);
        }

        /// <summary>폭발 자체와 저주 추가 피해를 제외하고, 방어 보정은 폭발 시 한 번 적용한다.</summary>
        internal override void HandleHit(in DamageRequest request)
        {
            if (_left > 0f && request.Source is DamageSource.SpiritBasic or DamageSource.SpiritMana)
            {
                _stored += request.Amount;
            }
        }

        /// <summary>구속 중 만료된 봉인은 나중에 폭발하지 않게 제거한다.</summary>
        internal override void Tick(float elapsed, bool canAttack)
        {
            if (_left <= 0f)
            {
                return;
            }
            _left -= elapsed;
            if (_left <= 0f)
            {
                if (canAttack)
                {
                    Detonate();
                }
                ClearTarget();
            }
        }

        /// <summary>한 번의 초월 피해로 환산한 후 기록을 비운다.</summary>
        private void Detonate()
        {
            if (_stored > 0d)
            {
                Owner.QueueAttack(_stored * Owner.Rate, SpiritCue.Seal);
                _stored = 0d;
            }
        }

        /// <summary>사망한 적의 기록을 새 적에게 넘기지 않는다.</summary>
        internal override void ClearTarget()
        {
            _left = 0f;
            _stored = 0d;
            Owner.Effects?.ClearFocus();
        }
    }
}
