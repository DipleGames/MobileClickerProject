using System;
using UnityEngine;

/// <summary>폭주로 소환한 환영이 본체의 발사 시점에 맞춰 공격한다.</summary>
[Serializable]
public sealed class PhantomTrigger : ISpiritAbilityTrigger, ISpiritDescriptionSource
{
    [SerializeField, Min(0.1f)] private float _duration = 5f; // 본체의 평타를 복제하는 시간이다.

    /// <summary>실제 발동 설정으로 설명에 포함된 수치를 채운다.</summary>
    public string FormatDescription(string template)
    {
        return template.Replace("{duration}", _duration.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>소환 타이머는 장착한 정령만 소유한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Summon(_duration);
    }

    private sealed class Summon : SpiritAbilityState
    {
        private readonly float _duration; // 폭주 한 번의 소환 시간이다.
        private float _left; // 소환이 끝날 때까지의 시간이다.

        /// <summary>환영의 유지 시간을 기록한다.</summary>
        public Summon(float duration)
        {
            _duration = duration;
        }

        /// <summary>폭주 시 양쪽에 환영을 불러낸다.</summary>
        internal override void HandleRelease(bool overload)
        {
            if (overload)
            {
                _left = _duration;
                Owner.Effects?.ShowAura(SpiritCue.Phantom);
            }
        }

        /// <summary>본체 발사 한 번에 양쪽 환영이 한 번씩 따라 쏜다.</summary>
        internal override void HandleLaunch()
        {
            if (_left > 0f)
            {
                QueueStrike();
            }
        }

        /// <summary>대상 공백과 구속 시간도 소환 지속 시간에 포함한다.</summary>
        internal override void Tick(float elapsed, bool canAttack)
        {
            if (_left > 0f)
            {
                _left -= elapsed;
                if (_left <= 0f)
                {
                    Owner.Effects?.ShowAura(SpiritCue.None);
                }
            }
        }
    }
}
