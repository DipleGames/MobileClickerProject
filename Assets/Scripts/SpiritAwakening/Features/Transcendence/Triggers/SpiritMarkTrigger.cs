using System;
using UnityEngine;

/// <summary>평타가 남긴 표식을 다음 용사 직격 또는 마력 방출에 소모한다.</summary>
[Serializable]
public sealed class SpiritMarkTrigger : ISpiritAbilityTrigger
{
    [SerializeField] private bool _consumeOnTap; // 용사와 교대하는 표식이면 한 개만 유지한다.

    /// <summary>적마다 독립적으로 표식을 계산할 상태를 만든다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Marks(_consumeOnTap);
    }

    private sealed class Marks : SpiritAbilityState
    {
        private readonly bool _tap; // 용사 직격으로 소모할지 정한다.
        private int _count; // 연출 한도와 무관한 실제 가시 또는 각인 수다.

        /// <summary>표식의 소모 방식을 고정한다.</summary>
        public Marks(bool tap)
        {
            _tap = tap;
        }

        /// <summary>정령 평타로 새기고 쌍성 각인만 용사 평타로 폭발시킨다.</summary>
        internal override void HandleHit(in DamageRequest request)
        {
            if (request.Source == DamageSource.SpiritBasic)
            {
                _count = _tap ? 1 : _count + 1;
                Owner.Effects?.ShowFocus(Owner.Target, _tap ? SpiritCue.Twin : SpiritCue.Thorn, _count);
            }
            else if (_tap && request.Source == DamageSource.HeroBasic)
            {
                ConsumeMarks();
            }
        }

        /// <summary>마력 방출 직전에 쌓인 가시까지 한 번에 거둔다.</summary>
        internal override void HandleRelease(bool overload)
        {
            if (!_tap)
            {
                ConsumeMarks();
            }
        }

        /// <summary>발동당 피해 요청 한 건으로 합산해 중첩 수에 따라 비용이 늘지 않게 한다.</summary>
        private void ConsumeMarks()
        {
            if (_count > 0)
            {
                QueueStrike(_count, _tap ? SpiritCue.Twin : SpiritCue.Thorn);
                ClearTarget();
            }
        }

        /// <summary>적에게 남은 표식과 표시를 함께 비운다.</summary>
        internal override void ClearTarget()
        {
            _count = 0;
            Owner.Effects?.ClearFocus();
        }
    }
}
