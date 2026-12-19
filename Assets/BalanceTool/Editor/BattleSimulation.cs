using System;
using System.Threading;

namespace BalanceTool
{
    internal sealed class BattleSimulation
    {
        private readonly Scenario _options; // 이번 실행의 입력값이다.
        private readonly BalanceData _data; // 게임 설정 복사본이다.
        private readonly RunResult _result; // 현재 반복에서 누적할 기록이다.
        private readonly Random _random; // Unity 난수와 독립된 시드 난수다.
        private readonly double[] _ready = new double[6]; // 각 스킬의 다음 시전 시각이다.
        private readonly double[] _stats = new double[9]; // 레벨 변경 시 갱신하는 수치다.
        private double _time, _entered, _health, _maxHealth, _pending; // 경과 시간, 진입 시각, 체력과 정산 대기 골드다.
        private double _rage, _lastTap = double.NegativeInfinity; // 분노 게이지와 직전 터치 시각이다.
        private double _rainTime = double.PositiveInfinity, _rainDamage; // 다음 낙검 시각과 시전 시점의 피해다.
        private int _remainingHits; // 아직 떨어지지 않은 검의 개수다.

        public string LimitReason { get; private set; }
        public double Elapsed => _time;
        public string Position => $"스테이지 {_result.Stage}, 공격력 Lv.{_result.Levels[0]}, 드롭 {_stats[2]:0.#}%";

        private double Attack => _stats[0] * (1 + _result.Refine * _data.RefineBonus) * _options.AttackFactor;
        private double Rage => double.IsNegativeInfinity(_lastTap) ? 1 :
            1 + 2 * Math.Max(0, _rage - (_time - _lastTap) * _options.RageLoss);

        /// <summary>독립된 플레이어와 난수 상태로 첫 몬스터를 생성한다.</summary>
        public BattleSimulation(Scenario options, int seed)
        {
            _options = options;
            _data = options.Data;
            _random = new Random(seed);
            _result = new RunResult(options);
            Array.Fill(_ready, double.PositiveInfinity);
            for (int i = 0; i < _stats.Length; i++)
            {
                _stats[i] = options.CalculateStat(i, _result.Levels[i]);
            }

            _health = _maxHealth = options.CalculateHealth(_result.Stage);
        }

        /// <summary>시작 체력과 스탯 범위를 확인한 뒤 지정 시간 또는 계산 한계까지 전투를 진행한다.</summary>
        public RunResult Run(double duration, CancellationToken token)
        {
            if (_health >= double.MaxValue)
            {
                throw new InvalidOperationException("시작 체력이 double 범위를 넘습니다. 시작 스테이지나 체력 증가율을 낮춰 주세요.");
            }

            if (_stats[6] <= 0 || Array.Exists(_stats, value => !IsFinite(value)) || !IsFinite(Attack))
            {
                throw new InvalidOperationException("시작 스탯이 계산 범위를 벗어났습니다. 시작 레벨과 성장률을 확인하세요.");
            }

            double tap = _options.Taps > 0 ? 1d / _options.Taps : double.PositiveInfinity;
            double spirit = _options.Spirit ? _stats[6] : double.PositiveInfinity;
            int tapCount = 1;
            int sample = 0;
            while (sample < _result.PeakHistory.Length && LimitReason == null)
            {
                token.ThrowIfCancellationRequested();
                double timeout = _result.Stage % 5 == 0 ? _entered + _options.BossSeconds : double.PositiveInfinity;
                double next = Math.Min(Math.Min(tap, spirit), Math.Min(timeout, _rainTime));
                int skill = -1;
                for (int i = 0; i < _ready.Length; i++)
                {
                    if (_ready[i] < next)
                    {
                        next = _ready[i];
                        skill = i;
                    }
                }

                double checkpoint = duration * sample / (_result.PeakHistory.Length - 1);
                if (next > checkpoint)
                {
                    _result.PeakHistory[sample] = _result.Peak;
                    _result.AttackHistory[sample] = _result.Levels[0];
                    _result.GoldHistory[sample++] = _result.Earned;
                    continue;
                }

                _time = next;
                if (skill >= 0)
                {
                    UseSkill(skill);
                }
                else if (next == timeout)
                {
                    _result.Failures++;
                    ChangeStage(_result.Stage - 4);
                }
                else if (next == tap)
                {
                    ApplyTap();
                    tap = (double)++tapCount / _options.Taps;
                }
                else if (next == spirit)
                {
                    ApplyHit(1, _stats[5] * RollCritical(7));
                    spirit = _time + Math.Max(0.01, _stats[6]);
                }
                else
                {
                    ApplyHit(6, _rainDamage);
                    _rainTime = --_remainingHits > 0 ? _time + _data.HitInterval : double.PositiveInfinity;
                }
            }

            if (LimitReason != null)
            {
                return null;
            }

            _result.Duration = duration;
            _result.StageSeconds[_result.Stage] += duration - _entered;
            return _result;
        }

        /// <summary>기록과 다음 계산에 사용할 수 있는 유한한 값인지 판별한다.</summary>
        private static bool IsFinite(double value)
        {
            return !double.IsInfinity(value) && !double.IsNaN(value);
        }

        /// <summary>터치 피해와 드롭을 계산하고 누적 골드가 표현 범위를 벗어나기 전에 중단한다.</summary>
        private void ApplyTap()
        {
            double damage = Math.Max(1, Attack * Rage) * RollCritical(3);
            double elapsed = _time - _lastTap;
            _rage = (Rage - 1) / 2;
            if (elapsed <= _options.FastSeconds + 1e-9)
            {
                _rage = Math.Min(1, _rage + _options.RageGain);
            }

            _lastTap = _time;
            if (_random.NextDouble() * 100 < _stats[2])
            {
                double pending = _pending + damage * _options.GoldFactor;
                if (!IsFinite(pending) || !IsFinite(_result.Earned + pending) || !IsFinite(_result.Gold + pending))
                {
                    LimitReason = "골드 누적 한계";
                    return;
                }

                _pending = pending;
            }

            ApplyHit(0, damage);
        }

        /// <summary>용사 또는 정령의 확률과 해당 치명타 배율을 적용한다.</summary>
        private double RollCritical(int index)
        {
            return _random.NextDouble() * 100 < _stats[index] ? _stats[index + 1] : 1;
        }

        /// <summary>시전 시 피해를 확정하고 분노, 처형, 연속 타격과 쿨타임 단축을 처리한다.</summary>
        private void UseSkill(int id)
        {
            SkillData skill = _data.Skills[id];
            _ready[id] = _time + Math.Max(0.1, skill.Cooldown);
            double damage = skill.Power * _stats[1] * _result.Skills[id];
            if (id == 2)
            {
                damage *= Rage;
            }
            else if (id == 3 && _health <= _maxHealth * _data.Threshold)
            {
                damage *= _data.ExecutionFactor;
            }
            else if (id == 4)
            {
                _rainDamage = damage;
                _remainingHits = _data.Hits - 1;
                _rainTime = _remainingHits > 0 ? _time + _data.HitInterval : double.PositiveInfinity;
            }
            else if (id == 5)
            {
                for (int i = 0; i < id; i++)
                {
                    _ready[i] = Math.Max(_time, _ready[i] - _data.Reduction);
                }
            }

            ApplyHit(id + 2, damage);
        }

        /// <summary>유효 피해량을 기록하고 배정밀도로 체력을 차감해 처치 시 다음 대상으로 전환한다.</summary>
        private void ApplyHit(int source, double damage)
        {
            if (!IsFinite(damage))
            {
                LimitReason = "피해량 계산 한계";
                return;
            }

            double total = _result.Damage[source] + Math.Min(_health, damage);
            if (!IsFinite(total))
            {
                LimitReason = "유효 피해 누적 한계";
                return;
            }

            _result.Damage[source] = total;
            _health -= damage;
            if (_health <= 0)
            {
                if (_result.Stage % 5 == 0)
                {
                    _result.BossKills++;
                }

                ChangeStage(_result.Stage + 1);
            }
        }

        /// <summary>전환 시 체류 시간을 기록하고 새 체력의 계산 한계를 확인한 뒤 골드를 정산한다.</summary>
        private void ChangeStage(int stage)
        {
            _result.StageSeconds[_result.Stage] += _time - _entered;
            if (stage >= _result.StageSeconds.Length)
            {
                Array.Resize(ref _result.StageSeconds, stage * 2);
            }

            _entered = _time;
            _result.Stage = stage;
            _result.Peak = Math.Max(stage, _result.Peak);
            _health = _maxHealth = _options.CalculateHealth(stage);
            if (_health >= double.MaxValue)
            {
                LimitReason = "몬스터 체력 계산 한계";
                return;
            }

            if (_pending > 0)
            {
                _result.Gold += _pending;
                _result.Earned += _pending;
                _pending = 0;
                if (_options.Policy != Strategy.None)
                {
                    SpendGold();
                }
            }
        }

        /// <summary>상한에 도달했거나 더 늘지 않는 확률을 제외하고 구매 우선순위에 따라 결제한다.</summary>
        private void SpendGold()
        {
            // 한 번의 정산에서 재련은 한 번만 시도한다.
            bool refine = _options.Refine && _result.Refine < _data.Success.Length;
            for (int step = 0; step < 1000; step++)
            {
                double best = double.PositiveInfinity, price = 0;
                int choice = -1;
                for (int i = 0; i < 9; i++)
                {
                    StatData stat = _data.Stats[i];
                    if ((i >= 5 && !_options.Spirit) || (i == 1 && !_options.Skills) ||
                        (stat.Limit > 0 && _result.Levels[i] >= stat.Limit) ||
                        (i == 2 && _stats[i] >= stat.EndValue))
                    {
                        continue;
                    }

                    double cost = _options.CalculateCost(stat.Cost, stat.CostGrowth, _result.Levels[i]);
                    bool priority = (_options.Policy == Strategy.Attack && i == 0) ||
                        (_options.Policy == Strategy.Magic && i == 1) || (_options.Policy == Strategy.Spirit && i >= 5);
                    double score = priority ? cost / 2 : cost;
                    if (cost <= _result.Gold && score < best)
                    {
                        best = score;
                        choice = i;
                        price = cost;
                    }
                }

                for (int id = 0; _options.Skills && id < 6; id++)
                {
                    SkillData skill = _data.Skills[id];
                    int level = _result.Skills[id];
                    if (skill.Limit > 0 && level >= skill.Limit)
                    {
                        continue;
                    }

                    double cost = level == 0 ? skill.Price : _options.CalculateCost(skill.Cost, skill.CostGrowth, level);
                    double score = _options.Policy == Strategy.Magic ? cost / 2 : cost;
                    if (cost <= _result.Gold && score < best)
                    {
                        best = score;
                        choice = 9 + id;
                        price = cost;
                    }
                }

                double fee = Math.Max(1, Math.Round(Attack * _data.RefineCost, MidpointRounding.AwayFromZero));
                if (refine && fee <= _result.Gold && fee < best)
                {
                    refine = false;
                    _result.Gold -= fee;
                    _result.RefineCost += fee;
                    ApplyRefinement();
                    continue;
                }

                if (choice < 0)
                {
                    return;
                }

                _result.Gold -= price;
                if (choice < 9)
                {
                    _result.StatCost += price;
                    _stats[choice] = _options.CalculateStat(choice, ++_result.Levels[choice]);
                    if (!IsFinite(_stats[choice]) || !IsFinite(Attack))
                    {
                        LimitReason = "강화 수치 계산 한계";
                        return;
                    }
                }
                else
                {
                    int id = choice - 9;
                    _result.SkillCost += price;
                    if (++_result.Skills[id] == 1)
                    {
                        _result.Unlock[id] = _time;
                        _ready[id] = _time;
                    }
                }
            }

            LimitReason = "정산 1회당 자동 구매 1,000회 도달";
        }

        /// <summary>만분율로 재련 성공과 하락을 판정하고 나머지 경우에는 단계를 유지한다.</summary>
        private void ApplyRefinement()
        {
            int level = _result.Refine;
            int roll = _random.Next(10000);
            if (roll < _data.Success[level])
            {
                _result.Refine++;
            }
            else if (roll >= 10000 - _data.Failure[level])
            {
                _result.Refine = Math.Max(0, level - 1);
            }
        }
    }
}
