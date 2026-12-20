using System;

namespace BalanceTool
{
    internal enum Curve { Exponential, Linear, Triangular, Fibonacci }
    internal enum Strategy { Balanced, Attack, Magic, Spirit, None }

    internal sealed class Scenario
    {
        public BalanceData Data; // 실행 전에 복사한 게임 설정이다.
        public int Minutes, Taps, Seed, Runs, StartStage, StartLevel; // 시간, 입력, 난수와 시작 조건이다.
        public double TrainingSeconds; // 시도마다 샌드백을 공격하는 시간
        public double LayerBossSeconds = 30d; // 계층 보스 전투 제한
        public double BossSeconds, FastSeconds, RageGain, RageLoss; // 씬에서 사용하는 보스와 분노 규칙이다.
        public bool Spirit, Skills, Refine, Compare; // 사용할 전투 기능과 비교안 여부다.
        public Strategy Policy; // 골드 사용 순서다.
        public Curve Growth; // 비교할 능력치 성장 공식이다.
        public StageHealthScaling HealthScaling; // 이번 시나리오에 적용할 계층별 체력 배율
        public double PowerRate, CostRate, DropRate; // 비교안의 성장·비용 배율과 기본 드롭 확률
        public double AttackFactor, GoldFactor; // 추가 공격력과 골드 효과를 가정하는 고정 배율이다.

        /// <summary>상한이 있는 스탯은 설정 양 끝값 사이를 보간하고 비교안은 드롭 시작 확률을 적용한다.</summary>
        public double CalculateStat(int index, int level)
        {
            var stat = Data.Stats[index];
            if (index == 0 || index == 1 || index == 5)
            {
                return stat.Base * CalculateGrowth(level, stat.Growth, PowerRate);
            }

            if (stat.Limit > 0)
            {
                double first = index == 2 && Compare ? DropRate : stat.Base;
                if (stat.Limit == 1 || level <= 1)
                {
                    return first;
                }

                return level >= stat.Limit ? stat.EndValue :
                    first + (stat.EndValue - first) * (level - 1d) / (stat.Limit - 1);
            }

            return stat.Base + stat.Growth * (level - 1);
        }

        /// <summary>강화 직전 레벨로 비용을 계산하고 올림한다.</summary>
        public double CalculateCost(double first, double multiplier, int level)
        {
            return Math.Ceiling(first * CalculateGrowth(level, multiplier, CostRate));
        }

        /// <summary>지역 보스와 계층 보스의 배율을 구분하고 게임과 같은 성장 규칙으로 체력을 계산한다.</summary>
        public double CalculateHealth(int stage)
        {
            if (Data.IsLayerStage(stage))
            {
                return HealthScaling.CalculateHealth(stage, Data.GetLayerHealth(stage));
            }

            double baseHealth = Data.Health[(stage - 1) % Data.Health.Length];
            double factor = stage % 5 == 0 ? HealthScaling.GetRegionBossFactor(stage) : 1d;
            return HealthScaling.CalculateHealth(stage, baseHealth, factor);
        }

        /// <summary>모든 비교 곡선의 1레벨을 1로 정규화한다. 피보나치는 5레벨마다 증가량을 바꾼다.</summary>
        private double CalculateGrowth(int level, double original, double alternative)
        {
            if (!Compare || Growth == Curve.Exponential)
            {
                return Math.Pow(Compare ? alternative : original, level - 1);
            }

            if (Growth == Curve.Linear)
            {
                return level;
            }

            if (Growth == Curve.Triangular)
            {
                return level * (level + 1d) / 2;
            }

            double current = 1, next = 2, sum = 0;
            while (level > 5 && !double.IsInfinity(sum))
            {
                sum += 5 * current;
                (current, next) = (next, current + next);
                level -= 5;
            }

            return sum + level * current;
        }
    }

    internal sealed class RunResult
    {
        public double TrainingTime, TrainingGold; // 실제 훈련 시간과 샌드백 제거로 수령한 금액
        public double Duration; // 정상적으로 기록한 종료 시각이다.
        public int Peak, Stage, Refine, Failures, BossKills; // 최고·현재 스테이지, 재련 및 보스 결과다.
        public int[] Levels = new int[9], Skills = new int[6]; // 최종 스탯과 스킬 레벨이다.
        public double Gold, Earned, StatCost, SkillCost, RefineCost; // 보유 골드와 정산·소비 누계다.
        public double[] Damage = new double[8], Unlock = new double[6]; // 유효 피해량과 첫 구매 시각이다.
        public double[] StageSeconds, PeakHistory, AttackHistory, GoldHistory; // 구간 체류 시간과 시계열 표본이다.

        /// <summary>스탯별 상한을 반영한 시작 레벨과 반복별 통계를 초기화한다.</summary>
        public RunResult(Scenario options)
        {
            Stage = Peak = options.StartStage;
            for (int i = 0; i < Levels.Length; i++)
            {
                int limit = options.Data.Stats[i].Limit;
                Levels[i] = limit > 0 ? Math.Min(options.StartLevel, limit) : options.StartLevel;
            }
            Array.Fill(Unlock, -1d);
            int samples = Math.Min(options.Minutes * 6, 360) + 1;
            PeakHistory = new double[samples];
            AttackHistory = new double[samples];
            GoldHistory = new double[samples];
            StageSeconds = new double[Stage + 128];
        }
    }
}
