using BreakInfinity;
using System;
using System.Linq;
using System.Threading;

namespace BalanceTool
{
    internal sealed class SimulationReport
    {
        public double Duration { get; private set; }
        public string LimitMessage { get; private set; }
        public readonly Scenario Options; // 결과를 생성한 시점의 설정이다.
        public readonly RunResult[] Runs; // 최고 스테이지 순으로 정렬할 반복 결과다.
        public readonly BigDouble[][] History; // 평균 최고 스테이지, 공격력 레벨, 누적 골드다.
        public int[] Bottlenecks; // 체류 시간 상위 스테이지 번호다.
        public double[] Seconds; // 재도전을 포함한 스테이지별 평균 체류 시간이다.

        /// <summary>각 반복에서 같은 횟수로 표본을 추출하도록 준비한다.</summary>
        public SimulationReport(Scenario options)
        {
            Options = options;
            Runs = new RunResult[options.Runs];
            int count = Math.Min(options.Minutes * 6, 360) + 1;
            History = new[] { new BigDouble[count], new BigDouble[count], new BigDouble[count] };
            Seconds = new double[options.StartStage + 128];
        }

        /// <summary>모든 실행이 완료 가능한 공통 시각을 찾고 이전에 더 오래 실행한 기록만 같은 시드로 다시 계산한다.</summary>
        public static void CalculateAll(SimulationReport[] reports, CancellationToken token, Action completed)
        {
            double duration = reports[0].Options.Minutes * 60d;
            string message = null;
            foreach (var report in reports)
            {
                for (int i = 0; i < report.Runs.Length; i++)
                {
                    int seed = unchecked(report.Options.Seed + i);
                    var battle = new BattleSimulation(report.Options, seed);
                    RunResult result = battle.Run(duration, token);
                    if (result == null)
                    {
                        string name = report.Options.Compare ? "B" : "A";
                        message = $"{name}안 {i + 1}회차 (시드 {seed}) · {battle.Elapsed:0.###}초 · " +
                            $"{battle.Position} · {battle.LimitReason}";
                        duration = battle.Elapsed > 1 ? Math.Ceiling(battle.Elapsed) - 1 : battle.Elapsed * 0.99;
                        if (duration <= 0)
                        {
                            throw new InvalidOperationException(message + " · 시작 조건을 낮춰 주세요.");
                        }
                    }

                    report.Runs[i] = result;
                    completed();
                }
            }

            foreach (var report in reports)
            {
                report.Duration = duration;
                report.LimitMessage = message;
                report.Aggregate(token);
            }
        }

        /// <summary>공통 종료 시각에 맞춰 필요한 기록을 다시 계산하고 평균과 체류 시간을 집계한다.</summary>
        private void Aggregate(CancellationToken token)
        {
            for (int i = 0; i < Runs.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                RunResult result = Runs[i];
                if (result == null || result.Duration != Duration)
                {
                    var battle = new BattleSimulation(Options, unchecked(Options.Seed + i));
                    result = battle.Run(Duration, token) ?? throw new InvalidOperationException(battle.LimitReason);
                    Runs[i] = result;
                }

                if (result.Peak >= Seconds.Length)
                {
                    Array.Resize(ref Seconds, result.Peak + 1);
                }

                for (int stage = Options.StartStage; stage <= result.Peak; stage++)
                {
                    Seconds[stage] += result.StageSeconds[stage] / Runs.Length;
                }

                for (int j = 0; j < result.PeakHistory.Length; j++)
                {
                    History[0][j] += result.PeakHistory[j] / Runs.Length;
                    History[1][j] += result.AttackHistory[j] / Runs.Length;
                    History[2][j] += (result.GoldHistory[j] - History[2][j]) / (i + 1);
                }
            }

            Array.Sort(Runs, (left, right) => left.Peak.CompareTo(right.Peak));
            Bottlenecks = Enumerable.Range(0, Seconds.Length).Where(i => Seconds[i] > 0)
                .OrderByDescending(i => Seconds[i]).Take(8).ToArray();
        }

        /// <summary>큰 양수들을 모두 더하는 과정에서 범위를 넘지 않도록 평균을 순차 갱신한다.</summary>
        public BigDouble CalculateMean(Func<RunResult, BigDouble> select)
        {
            BigDouble mean = 0;
            for (int i = 0; i < Runs.Length; i++)
            {
                mean += (select(Runs[i]) - mean) / (i + 1);
            }

            return mean;
        }

        /// <summary>최고 도달 스테이지의 지정 백분위에 가장 가까운 기록을 조회한다.</summary>
        public int GetPercentile(double fraction)
        {
            return Runs[(int)Math.Round((Runs.Length - 1) * fraction)].Peak;
        }
    }
}
