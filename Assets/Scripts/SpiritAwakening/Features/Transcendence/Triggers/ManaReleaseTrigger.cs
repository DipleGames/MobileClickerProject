using System;
using UnityEngine;

/// <summary>실제 마력 방출을 기준으로 전체 방출 또는 폭주만 선택한다.</summary>
[Serializable]
public sealed class ManaReleaseTrigger : ISpiritAbilityTrigger
{
    [SerializeField] private bool _overloadOnly; // 켜면 일반 방출은 건너뛰고 폭주할 때만 발동한다.

    /// <summary>발동할 방출의 종류만 장착 상태에 전달한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Release(_overloadOnly);
    }

    private sealed class Release : SpiritAbilityState
    {
        private readonly bool _onlyOverload; // 폭주만 선택할지 나타낸다.

        /// <summary>방출 종류 필터를 저장한다.</summary>
        public Release(bool onlyOverload)
        {
            _onlyOverload = onlyOverload;
        }

        /// <summary>조건에 맞는 방출당 한 번만 공격을 요청한다.</summary>
        internal override void HandleRelease(bool overload)
        {
            if (!_onlyOverload || overload)
            {
                QueueStrike();
            }
        }
    }
}
