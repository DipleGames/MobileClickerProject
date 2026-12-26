using System;
using UnityEngine;

/// <summary>평타마다 독립된 만료 시각을 가진 화상을 한 겹 쌓는다.</summary>
[Serializable]
public sealed class EmberTrigger : ISpiritAbilityTrigger, ISpiritDescriptionSource
{
    [SerializeField, Range(1, 12)] private int _limit = 5; // 동시에 타오르는 화상의 최대 수다.
    [SerializeField, Min(0.1f)] private float _interval = 0.5f; // 화상의 공통 피해 주기다.
    [SerializeField, Min(1)] private int _ticks = 8; // 각 화상이 참여할 피해 판정 횟수다.

    /// <summary>실제 발동 설정으로 설명에 포함된 수치를 채운다.</summary>
    public string FormatDescription(string template)
    {
        return template.Replace("{limit}", _limit.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Replace("{interval}", _interval.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Replace("{ticks}", _ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>장착할 때만 고정 크기의 중첩 저장소를 준비한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Burn(_limit, _interval, _ticks);
    }

    private sealed class Burn : SpiritAbilityState
    {
        private readonly SpiritEmberArt _art = new(); // 전투 시간에 맞춰 대상 자체에 화상을 표시한다.
        private readonly int[] _remaining; // 각 화상의 남은 피해 횟수다.
        private readonly int _ticks; // 새 화상이 유지되는 횟수다.
        private readonly float _interval; // 공통 판정 사이의 간격이다.
        private float _elapsed; // 직전 틱부터 흐른 전투 시간이다.
        private int _count; // 아직 만료되지 않은 화상 수다.

        /// <summary>한 적의 화상 묶음을 준비한다.</summary>
        public Burn(int limit, float interval, int ticks)
        {
            _remaining = new int[limit];
            _ticks = ticks;
            _interval = Mathf.Max(0.1f, interval);
        }

        /// <summary>가장 먼저 만료될 화상을 갱신하고 설정의 최대 중첩에 맞춰 연소 강도를 전달한다.</summary>
        internal override void HandleHit(in DamageRequest request)
        {
            if (request.Source != DamageSource.SpiritBasic)
            {
                return;
            }
            int oldest = 0;
            for (int i = 1; i < _remaining.Length; i++)
            {
                if (_remaining[i] < _remaining[oldest])
                {
                    oldest = i;
                }
            }
            if (_remaining[oldest] == 0)
            {
                _count++;
            }
            _remaining[oldest] = _ticks;
            _art.SetLayers(_count, _remaining.Length);
        }

        /// <summary>건너뛴 틱은 한 번의 피해로 합치고 피해 주기에 맞춰 몬스터의 연소 표시를 갱신한다.</summary>
        internal override void Tick(float elapsed, bool canAttack)
        {
            if (_count == 0)
            {
                return;
            }
            _elapsed += elapsed;
            int total = 0;
            int previous = _count;
            while (_elapsed >= _interval && _count > 0)
            {
                _elapsed -= _interval;
                total += _count;
                for (int i = 0; i < _remaining.Length; i++)
                {
                    if (_remaining[i] > 0 && --_remaining[i] == 0)
                    {
                        _count--;
                    }
                }
            }
            if (canAttack && total > 0)
            {
                QueueStrike(total);
            }
            if (_count == 0)
            {
                ClearTarget();
                return;
            }
            if (_count != previous)
            {
                _art.SetLayers(_count, _remaining.Length);
            }
            if (Owner.Target != null)
            {
                _art.Tick(Owner.Target, elapsed, canAttack && total > 0);
            }
        }

        /// <summary>화상과 피격 셰이더의 연소 표시를 지우고 다음 적의 첫 평타부터 다시 센다.</summary>
        internal override void ClearTarget()
        {
            Array.Clear(_remaining, 0, _remaining.Length);
            _count = 0;
            _elapsed = 0f;
            _art.Clear(Owner.Target);
        }
    }
}
