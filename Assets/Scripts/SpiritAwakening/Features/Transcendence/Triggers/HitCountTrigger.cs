using System;
using UnityEngine;

/// <summary>정령 평타 직격을 세고 지정한 횟수마다 초월 공격을 요청한다.</summary>
[Serializable]
public sealed class HitCountTrigger : ISpiritAbilityTrigger, ISpiritDescriptionSource
{
    [SerializeField, Min(1)] private int _requiredHits = 3; // 한 번 발동하기 위해 필요한 정령 평타 적중 횟수다.

    /// <summary>실제 발동 설정으로 설명에 포함된 수치를 채운다.</summary>
    public string FormatDescription(string template)
    {
        return template.Replace("{hits}", _requiredHits.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>발동에 필요한 평타 수를 장착 상태에 전달한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Counter(_requiredHits);
    }

    private sealed class Counter : SpiritAbilityState
    {
        private readonly int _threshold; // 관통탄 한 발에 필요한 직격 수다.
        private int _hits; // 이 표적에서 쌓은 평타 수다.

        /// <summary>목표 타수를 보관한다.</summary>
        public Counter(int threshold)
        {
            _threshold = threshold;
        }

        /// <summary>평타 직격마다 현재 표식을 알리고 마지막 표식에서 발동한다.</summary>
        internal override void HandleHit(in DamageRequest request)
        {
            if (request.Source != DamageSource.SpiritBasic)
            {
                return;
            }
            _hits++;
            Owner.Effects?.ShowMarks(Owner.Target, _hits);
            if (_hits >= _threshold)
            {
                _hits = 0;
                QueueStrike();
            }
        }

        /// <summary>다른 적에게 표식이 옮겨가지 않게 한다.</summary>
        internal override void ClearTarget()
        {
            _hits = 0;
        }
    }
}
