using BreakInfinity;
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
        private readonly double[] _ready; // 각 스킬의 다음 시전 시각이다.
        private readonly BigDouble[] _stats; // 레벨 변경 시 갱신하는 수치다.
        private double _time, _entered; // 경과 시간과 스테이지 진입 시각이다.
        private BigDouble _health, _maxHealth, _pending; // 현재 체력, 최대 체력과 정산 대기 골드다.
        private int _defensePercent; // 이번 스테이지의 실전 대상에게 적용할 방어력이다.
        private double _rage, _lastTap = double.NegativeInfinity; // 분노 게이지와 직전 터치 시각이다.
        private double _rainTime = double.PositiveInfinity; // 다음 낙검 시각이다.
        private BigDouble _rainDamage; // 시전 시점의 낙검 피해다.
        private bool _training; // 현재 계층 입구에서 샌드백을 공격 중인지 여부
        private double _phaseEnd; // 훈련 정산 또는 보스 시간 초과 시각
        private double _nextSpirit; // 전투 경계에서 다시 시작하는 정령 평타 시각
        private int _remainingHits; // 아직 떨어지지 않은 검의 개수다.

        public string LimitReason { get; private set; }
        public double Elapsed => _time;
        public string Position => $"스테이지 {_result.Stage}, 공격력 Lv.{_result.Levels[StatIndex.Attack]}, 드롭 {_stats[StatIndex.DropChance].ToDouble():0.#}%";

        private BigDouble Attack => _stats[StatIndex.Attack] * _data.RefineMultipliers[_result.Refine] * _options.AttackFactor;
        private double RageGauge => double.IsNegativeInfinity(_lastTap) ? 0d :
            Math.Max(0d, _rage - (_time - _lastTap) * _options.RageLoss);
        private double Rage => 1d + (_data.MaxRageMultipliers[_result.Refine] - 1d) * RageGauge;

        /// <summary>시작 스테이지에도 계층 입구와 훈련 규칙을 적용하고 독립된 스탯과 난수를 준비한다.</summary>
        public BattleSimulation(Scenario options, int seed)
        {
            _options = options;
            _data = options.Data;
            _random = new Random(seed);
            _result = new RunResult(options);
            _ready = new double[_data.Skills.Length];
            _stats = new BigDouble[_data.Stats.Length];
            Array.Fill(_ready, double.PositiveInfinity);
            for (int i = 0; i < _stats.Length; i++)
            {
                _stats[i] = options.CalculateStat(i, _result.Levels[i]);
            }

            ResetSpiritTimer();
            BeginStage();
        }

        /// <summary>공격과 훈련 종료, 보스 시간 초과를 시간순으로 처리해 지정 시각까지 진행한다.</summary>
        public RunResult Run(double duration, CancellationToken token)
        {
            if (!IsFinite(_health))
            {
                throw new InvalidOperationException("시작 체력을 계산할 수 없습니다. 스테이지 설정을 확인하세요.");
            }

            if (_stats[StatIndex.SpiritInterval] <= 0 || Array.Exists(_stats, value => !IsFinite(value)) || !IsFinite(Attack))
            {
                throw new InvalidOperationException("시작 스탯이 계산 범위를 벗어났습니다. 시작 레벨과 성장률을 확인하세요.");
            }

            double tap = _options.Taps > 0 ? 1d / _options.Taps : double.PositiveInfinity;
            int tapCount = 1;
            int sample = 0;
            while (sample < _result.PeakHistory.Length && LimitReason == null)
            {
                token.ThrowIfCancellationRequested();
                double next = Math.Min(Math.Min(tap, _nextSpirit), Math.Min(_phaseEnd, _rainTime));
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
                    _result.AttackHistory[sample] = _result.Levels[StatIndex.Attack];
                    _result.GoldHistory[sample++] = _result.Earned;
                    continue;
                }

                _time = next;
                if (skill >= 0)
                {
                    UseSkill(skill);
                }
                else if (next == _phaseEnd)
                {
                    if (_training)
                    {
                        FinishTraining();
                    }
                    else
                    {
                        _result.Failures++;
                        int stage = _result.Stage;
                        ChangeStage(_data.IsLayerStage(stage) ? stage : stage - 4);
                    }
                }
                else if (next == tap)
                {
                    ApplyTap();
                    tap = (double)++tapCount / _options.Taps;
                }
                else if (next == _nextSpirit)
                {
                    BigDouble critical = RollCritical(StatIndex.SpiritCriticalChance, StatIndex.SpiritCriticalDamage);
                    ApplyHit(1, _stats[StatIndex.SpiritAttack] * critical);
                    ResetSpiritTimer();
                }
                else
                {
                    _rainTime = --_remainingHits > 0 ? _time + _data.HitInterval : double.PositiveInfinity;
                    ApplyHit(6, _rainDamage);
                }
            }

            if (LimitReason != null)
            {
                return null;
            }

            if (_training)
            {
                _result.TrainingTime += duration - _entered;
            }
            _result.Duration = duration;
            _result.StageSeconds[_result.Stage] += duration - _entered;
            return _result;
        }

        /// <summary>기록과 다음 계산에 사용할 수 있는 유한한 값인지 판별한다.</summary>
        private static bool IsFinite(BigDouble value)
        {
            return !BigDouble.IsInfinity(value) && !BigDouble.IsNaN(value);
        }

        /// <summary>분노와 치명타를 반영한 탭 피해로 골드를 계산하고 실전에서만 대상의 방어력을 적용한다.</summary>
        private void ApplyTap()
        {
            BigDouble damage = BigDouble.Max(1, Attack * Rage) * RollCritical(StatIndex.CriticalChance, StatIndex.CriticalDamage);
            double elapsed = _time - _lastTap;
            _rage = RageGauge;
            if (elapsed <= _options.FastSeconds + 1e-9)
            {
                _rage = Math.Min(1, _rage + _options.RageGain);
            }

            _lastTap = _time;
            bool canDropGold = _training || !_data.IsLayerStage(_result.Stage);
            if (canDropGold && _random.NextDouble() * 100 < _stats[StatIndex.DropChance])
            {
                BigDouble drop = _options.CalculateDropGold(_result.Peak, _stats[StatIndex.Attack], damage, _training);
                BigDouble pending = _pending + drop;
                if (!IsFinite(pending) || !IsFinite(_result.Earned + pending) || !IsFinite(_result.Gold + pending))
                {
                    LimitReason = "골드 누적 한계";
                    return;
                }

                _pending = pending;
            }

            ApplyHit(0, _training ? damage : StageDefense.ApplyToHeroAttack(damage, _defensePercent));
        }

        /// <summary>공격 주체의 치명타 확률로 추첨해 이번 타격에 적용할 배율을 구한다.</summary>
        private BigDouble RollCritical(int chanceIndex, int damageIndex)
        {
            return _random.NextDouble() * 100 < _stats[chanceIndex] ? _stats[damageIndex] : 1;
        }

        /// <summary>강화 횟수에 따라 피해를 복리로 계산하고 스킬별 추가 효과를 처리한다.</summary>
        private void UseSkill(int id)
        {
            SkillData skill = _data.Skills[id];
            _ready[id] = _time + Math.Max(0.1, skill.Cooldown);
            int upgrades = _result.Skills[id] - 1;
            BigDouble multiplier = skill.Power * BigDouble.Pow(skill.PowerGrowth, (long)upgrades);
            BigDouble damage = multiplier * _stats[StatIndex.Ability];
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

        /// <summary>훈련 피해는 실제 전투 통계와 처치에서 제외하고 적 격파 시 다음 단계로 넘어간다.</summary>
        private void ApplyHit(int source, BigDouble damage)
        {
            if (!IsFinite(damage))
            {
                LimitReason = "피해량 계산 한계";
                return;
            }

            if (_training)
            {
                return;
            }

            BigDouble total = _result.Damage[source] + BigDouble.Min(_health, damage);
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

        /// <summary>이전 전투의 체류 시간과 골드를 정산하고 다음 스테이지나 재도전을 시작한다.</summary>
        private void ChangeStage(int stage)
        {
            _result.StageSeconds[_result.Stage] += _time - _entered;
            if (stage >= _result.StageSeconds.Length)
            {
                Array.Resize(ref _result.StageSeconds, stage * 2);
            }

            bool leavingLayer = _data.IsLayerStage(_result.Stage);
            _result.Stage = stage;
            _result.Peak = Math.Max(stage, _result.Peak);
            SettleGold();
            if (leavingLayer && !_data.IsLayerStage(stage))
            {
                ClearRemainingAttacks();
            }
            BeginStage();
        }

        /// <summary>스테이지의 체력과 방어력을 정하고 계층 입구에서 훈련 시간이 없으면 바로 도전한다.</summary>
        private void BeginStage()
        {
            _entered = _time;
            int stage = _result.Stage;
            _defensePercent = _data.GetDefensePercent(stage);
            _health = _maxHealth = _options.CalculateHealth(stage);
            if (!IsFinite(_health))
            {
                LimitReason = "몬스터 체력 계산 한계";
                return;
            }

            if (!_data.IsLayerStage(stage))
            {
                _phaseEnd = stage % 5 == 0 ? _time + _options.BossSeconds : double.PositiveInfinity;
                return;
            }

            ClearRemainingAttacks();
            if (_options.TrainingSeconds > 0d)
            {
                _training = true;
                _phaseEnd = _time + _options.TrainingSeconds;
                return;
            }
            StartLayerBoss();
        }

        /// <summary>샌드백을 제거하며 훈련 시간과 수령액을 기록하고 구매를 마친 뒤 도전한다.</summary>
        private void FinishTraining()
        {
            _result.TrainingTime += _time - _entered;
            _result.StageSeconds[_result.Stage] += _time - _entered;
            _result.TrainingGold += _pending;
            _training = false;
            SettleGold();
            ClearRemainingAttacks();
            StartLayerBoss();
        }

        /// <summary>분노는 유지하고 보유 스킬의 쿨타임과 계층 전용 제한 시간을 초기화한다.</summary>
        private void StartLayerBoss()
        {
            _entered = _time;
            _phaseEnd = _time + _options.LayerBossSeconds;
            for (int i = 0; i < _ready.Length; i++)
            {
                if (_result.Skills[i] > 0)
                {
                    _ready[i] = _time;
                }
            }
        }

        /// <summary>다음 전투에 이전 검의 비와 정령의 누적 공격 시간을 넘기지 않는다.</summary>
        private void ClearRemainingAttacks()
        {
            _remainingHits = 0;
            _rainTime = double.PositiveInfinity;
            ResetSpiritTimer();
        }

        /// <summary>현재 공격 간격에 맞춰 다음 정령 공격을 예약한다.</summary>
        private void ResetSpiritTimer()
        {
            _nextSpirit = _options.Spirit ? _time + Math.Max(0.01, _stats[StatIndex.SpiritInterval].ToDouble()) : double.PositiveInfinity;
        }

        /// <summary>수령한 드롭만 보유량에 더하고 설정한 정책으로 강화한다.</summary>
        private void SettleGold()
        {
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

        /// <summary>전략이 고른 항목을 차례로 결제한다. 재련은 한 번의 정산에 한 번만 허용한다.</summary>
        private void SpendGold()
        {
            int clearedLayers = StageProgression.GetClearedLayerCount(_result.Peak);
            BigDouble? refinementCost = null;
            if (_options.Refine && _result.Refine < _data.RefineRates.Length)
            {
                BigDouble baseGold = _data.GoldScaling.CalculateGold(_result.Peak);
                refinementCost = RefinementCost.Calculate(baseGold, clearedLayers, _data.RefinementEfficiencyPerLayer);
            }

            for (int step = 0; step < 1000; step++)
            {
                PurchaseChoice choice = PurchaseChoice.Select(_options, _result, _stats[StatIndex.DropChance],
                    clearedLayers, refinementCost);
                if (choice.Kind == PurchaseKind.None)
                {
                    return;
                }

                _result.Gold -= choice.Cost;
                int index = choice.Index;
                switch (choice.Kind)
                {
                    case PurchaseKind.Stat:
                        _result.StatCost += choice.Cost;
                        _stats[index] = _options.CalculateStat(index, ++_result.Levels[index]);
                        if (!IsFinite(_stats[index]) || !IsFinite(Attack))
                        {
                            LimitReason = "강화 수치 계산 한계";
                            return;
                        }
                        break;
                    case PurchaseKind.Skill:
                        _result.SkillCost += choice.Cost;
                        if (++_result.Skills[index] == 1)
                        {
                            _result.Unlock[index] = _time;
                            _ready[index] = _time;
                        }
                        break;
                    case PurchaseKind.Refinement:
                        _result.RefineCost += choice.Cost;
                        ApplyRefinement();
                        refinementCost = null;
                        break;
                }
            }

            LimitReason = "정산 1회당 자동 구매 1,000회 도달";
        }

        /// <summary>반복별 시드로 난수를 뽑고 게임의 재련 확률표로 단계 변화를 판정한다.</summary>
        private void ApplyRefinement()
        {
            int level = _result.Refine;
            int roll = _random.Next(RefinementRates.RollRange);
            int change = _data.RefineRates[level].CalculateLevelChange(roll);
            _result.Refine = Math.Max(0, level + change);
        }
    }
}
