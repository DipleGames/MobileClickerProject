using System;

/// <summary>태양은 즉시 추가타를 주고 달은 정령에 축적한 빛을 다음 방출에 소모한다.</summary>
[Serializable]
public sealed class EclipseTrigger : ISpiritAbilityTrigger
{
    /// <summary>첫 방출은 태양으로 시작한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Cycle();
    }

    private sealed class Cycle : SpiritAbilityState
    {
        private SpiritCue _phase; // 현재 정령의 천체다.
        private int _moonlight; // 달이 뜬 동안 모은 정령 평타 수다.

        /// <summary>달빛을 현재 적에게 쏟은 뒤 태양과 달을 교대한다.</summary>
        internal override void HandleRelease(bool overload)
        {
            QueueStrike(_moonlight, SpiritCue.Moon);
            _moonlight = 0;
            _phase = _phase == SpiritCue.Sun ? SpiritCue.Moon : SpiritCue.Sun;
            Owner.Effects?.ShowAura(_phase);
        }

        /// <summary>태양은 직격마다 타오르고 달빛은 적이 바뀌어도 정령에 남는다.</summary>
        internal override void HandleHit(in DamageRequest request)
        {
            if (request.Source != DamageSource.SpiritBasic)
            {
                return;
            }
            if (_phase == SpiritCue.Sun)
            {
                QueueStrike(1, SpiritCue.Sun);
            }
            else if (_phase == SpiritCue.Moon)
            {
                _moonlight++;
                Owner.Effects?.ShowAura(_phase, _moonlight);
            }
        }
    }
}
