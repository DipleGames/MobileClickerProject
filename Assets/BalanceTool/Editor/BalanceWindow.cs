using BreakInfinity;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace BalanceTool
{
    public sealed class BalanceWindow : EditorWindow
    {
        private static readonly Color _live = new Color(0.18f, 0.79f, 0.75f); // 현재 설정 그래프 색이다.
        private static readonly Color _trial = new Color(1f, 0.66f, 0.24f); // 비교 설정 그래프 색이다.
        private int _minutes = 60, _runs = 20, _seed = 42, _taps = 5; // 플레이 시간과 반복, 난수, 입력 조건이다.
        private int _stage = 1, _level = 1, _strategy, _curve, _metric; // 시작 위치, 강화 정책, 비교 곡선과 그래프 선택이다.
        private bool _spirit = true, _skills = true, _refine = true, _compare = true; // 전투 기능과 비교 실행 여부다.
        private GoldBasis _goldBasis = GoldBasis.HighestStage; // 두 안에 공통으로 적용할 드롭 골드 기준이다.
        private int _baseAttackGoldPercent = 50; // 이전 공격력 비례 방식을 선택했을 때만 쓰는 지급률이다.
        private float _power = 2, _cost = 2, _drop = 15; // 비교안의 능력치·비용 성장률과 1레벨 드롭 확률
        private float _firstHp = 3, _laterHp = 2; // 비교안의 첫 계층 및 이후 계층 내 스테이지 성장률(%)
        private float _layerTransition = 3, _laterRegionBoss = 3; // 비교안의 계층 돌파 배율과 2계층부터의 지역 보스 배율
        private float _attackFactor = 1, _goldFactor = 1, _boss = 10; // 공격·골드 가정 배율과 보스 제한 시간이다.
        private float _layerBoss = Scenario.DefaultLayerBossSeconds, _training; // 계층 도전의 제한 시간과 시도 전 샌드백 공격 시간
        [SerializeField] private float _fast, _gain, _loss; // 창을 열 때 읽은 연타 간격, 충전량, 초당 감소량을 비교용으로 조정한다.
        [SerializeField] private bool _rageInitialized; // 창을 다시 활성화해도 사용자가 조정한 분노 가정을 유지한다.
        private bool _advanced, _dirty; // 추가 설정 표시와 실행 후 입력 변경 여부다.
        private Vector2 _scroll; // 결과 스크롤 위치다.
        private Task<SimulationReport[]> _task; // 백그라운드 계산 작업이다.
        private CancellationTokenSource _cancel; // 창을 닫거나 중지할 때 취소를 전달한다.
        private SimulationReport[] _reports; // 마지막으로 완료한 결과다.
        private int _completed, _total; // 진행 표시용 반복 횟수다.
        private string _error; // 설정 또는 계산 오류의 설명이다.

        /// <summary>게임을 실행하지 않고 밸런스 비교 창을 연다.</summary>
        [MenuItem("Tools/Balance Simulator")]
        public static void OpenWindow()
        {
            var window = GetWindow<BalanceWindow>("밸런스 시뮬레이터");
            window.minSize = new Vector2(620, 480);
        }

        /// <summary>그래프 탐색에 필요한 마우스 이동을 받고 새 창에서만 전투용 분노 설정을 복사한다.</summary>
        private void OnEnable()
        {
            wantsMouseMove = true;
            if (!_rageInitialized)
            {
                (_fast, _gain, _loss) = BalanceData.LoadRageDefaults();
                _rageInitialized = true;
            }
        }

        /// <summary>창 종료와 스크립트 재로드 시 진행 중인 계산을 취소한다.</summary>
        private void OnDisable()
        {
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = null;
            _task = null;
        }

        /// <summary>작업 종료 후에만 결과를 화면에 전달한다.</summary>
        private void Update()
        {
            if (_task == null)
            {
                return;
            }

            if (_task.IsCompleted)
            {
                if (_task.IsFaulted)
                {
                    _error = _task.Exception.GetBaseException().Message;
                }
                else if (!_task.IsCanceled)
                {
                    _reports = _task.Result;
                    _dirty = false;
                }

                _cancel.Dispose();
                _cancel = null;
                _task = null;
            }

            Repaint();
        }

        /// <summary>입력 조건과 반복 진행률, 공통 구간 집계 상태 및 완료한 결과를 표시한다.</summary>
        private void OnGUI()
        {
            if (Event.current.type == EventType.MouseMove && _reports != null)
            {
                Repaint();
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            GUILayout.Space(8);
            EditorGUILayout.LabelField("전투 밸런스  /  성장 비교", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("A는 프로젝트 에셋을 읽습니다. B는 이 창에서만 적용됩니다. 저장 데이터와 씬은 변경하지 않습니다.", MessageType.None);
            using (new EditorGUI.DisabledScope(_task != null))
            {
                EditorGUI.BeginChangeCheck();
                DrawOptions();
                _dirty |= EditorGUI.EndChangeCheck();
            }

            if (_task == null)
            {
                if (GUILayout.Button(_compare ? "A와 B 비교 실행" : "현재 설정 실행", GUILayout.Height(30)))
                {
                    StartSimulation();
                }
            }
            else
            {
                int done = Volatile.Read(ref _completed);
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 22), (float)done / _total, done == _total ? "공통 구간 집계 중" : $"{done} / {_total}");
                if (GUILayout.Button("중지"))
                {
                    _cancel.Cancel();
                }
            }

            if (!string.IsNullOrEmpty(_error))
            {
                EditorGUILayout.HelpBox(_error, MessageType.Error);
            }

            if (_reports != null)
            {
                if (_dirty || _task != null)
                {
                    EditorGUILayout.HelpBox("아래는 이전 실행 결과입니다.", MessageType.Info);
                }

                DrawResults();
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>입구 훈련과 계층 보스의 드롭 차이를 안내하고 공통 전투 조건과 비교안의 성장률을 입력받는다.</summary>
        private void DrawOptions()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _minutes = Mathf.Clamp(EditorGUILayout.IntField("플레이 시간 (분)", _minutes), 1, 1440);
                _runs = Mathf.Clamp(EditorGUILayout.IntField("반복 횟수", _runs), 1, 1000);
                _seed = EditorGUILayout.IntField("시드", _seed);
                _taps = EditorGUILayout.IntSlider("초당 터치", _taps, 0, 15);
                _stage = Mathf.Clamp(EditorGUILayout.IntField("시작 스테이지", _stage), 1, 10000);
                _level = Mathf.Clamp(EditorGUILayout.IntField("시작 스탯 레벨", _level), 1, 10000);
                _strategy = EditorGUILayout.Popup("자동 구매", _strategy, new[] { "최저가", "공격력 우선", "주문력·스킬 우선", "정령 우선", "구매 안 함" });
                using (new EditorGUILayout.HorizontalScope())
                {
                    _spirit = GUILayout.Toggle(_spirit, "정령");
                    _skills = GUILayout.Toggle(_skills, "공격 스킬 6종 구매·강화·시전");
                    _refine = GUILayout.Toggle(_refine, "재련");
                }

                _goldBasis = (GoldBasis)EditorGUILayout.Popup("드롭 골드 기준 (공통)", (int)_goldBasis,
                    new[] { "최고 도달 스테이지 (게임 설정)", "순수 공격력", "최종 탭 피해" });
                if (_goldBasis == GoldBasis.UpgradedAttack)
                {
                    _baseAttackGoldPercent = EditorGUILayout.IntSlider("드롭 1회 지급률 (%)", _baseAttackGoldPercent, 0, 100);
                    EditorGUILayout.HelpBox("강화한 용사 공격력만 반영합니다. 재련·분노·치명타·탭 공격력 배율은 제외하며 드롭 확률은 유지합니다.", MessageType.None);
                }

                _advanced = EditorGUILayout.Foldout(_advanced, "보스·분노·추가 배율 가정", true);
                if (_advanced)
                {
                    _boss = EditorGUILayout.Slider("일반 보스 제한 (초)", _boss, 1, 60);
                    _layerBoss = EditorGUILayout.Slider("계층 보스 제한 (초)", _layerBoss, 1, 120);
                    _training = EditorGUILayout.Slider("매 도전 전 훈련 (초)", _training, 0, 300);
                    EditorGUILayout.HelpBox("훈련이 0초면 바로 도전합니다. 샌드백에서는 골드가 떨어지고 계층 보스전에서는 떨어지지 않습니다. 패턴과 컷신은 제외합니다.", MessageType.Info);
                    _fast = EditorGUILayout.Slider("분노 터치 간격 (초)", _fast, 0.01f, 1);
                    _gain = EditorGUILayout.Slider("분노 증가", _gain, 0, 1);
                    _loss = EditorGUILayout.Slider("초당 분노 감소", _loss, 0, 1);
                    _attackFactor = EditorGUILayout.Slider("탭 공격력 배율", _attackFactor, 1, 10);
                    _goldFactor = EditorGUILayout.Slider("획득 골드 배율", _goldFactor, 1, 10);
                }
            }

            _compare = EditorGUILayout.ToggleLeft("비교안 B 추가", _compare, EditorStyles.boldLabel);
            if (_compare)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    _curve = EditorGUILayout.Popup("전투력·비용 공식", _curve, new[] { "지수", "선형", "삼각수", "5레벨 구간 피보나치" });
                    if (_curve == 0)
                    {
                        _power = EditorGUILayout.Slider("공격력·주문력 증가 (%)", _power, 0, 10);
                        _cost = EditorGUILayout.Slider("강화 비용 증가 (%)", _cost, 0, 10);
                    }

                    _firstHp = EditorGUILayout.Slider("1계층 체력 증가 (%)", _firstHp, 0, 20);
                    _layerTransition = EditorGUILayout.Slider("계층 돌파 배율", _layerTransition, 1, 10);
                    _laterHp = EditorGUILayout.Slider("2계층부터 체력 증가 (%)", _laterHp, 0, 20);
                    _laterRegionBoss = EditorGUILayout.Slider("2계층부터 지역 보스 배율", _laterRegionBoss, 1, 15);
                    _drop = EditorGUILayout.Slider("1레벨 드롭 확률 (%)", _drop, 0, 50);
                }
            }

            EditorGUILayout.HelpBox("정산 때 저렴한 항목부터 구매합니다. 우선 분야는 선택할 때만 가격을 절반으로 평가합니다. " +
                "공격은 즉시 적중하고 스킬은 준비 즉시 사용합니다. 유물 해금·광고·오프라인 보상은 제외합니다.", MessageType.None);
        }

        /// <summary>실행 시점의 스테이지별 골드와 지급 기준을 공유하고 비교안에만 별도 성장률을 적용한다.</summary>
        private void StartSimulation()
        {
            _error = null;
            try
            {
                BalanceData data = BalanceData.Load();
                var reports = new SimulationReport[_compare ? 2 : 1];
                for (int i = 0; i < reports.Length; i++)
                {
                    StageHealthScaling scaling = data.HealthScaling;
                    if (i == 1)
                    {
                        scaling.FirstLayerGrowth = 1 + _firstHp / 100d;
                        scaling.LayerTransition = _layerTransition;
                        scaling.LaterLayerGrowth = 1 + _laterHp / 100d;
                        scaling.LaterRegionBossFactor = _laterRegionBoss;
                    }

                    reports[i] = new SimulationReport(new Scenario
                    {
                        Data = data, Minutes = _minutes, Taps = _taps, Seed = _seed, Runs = _runs,
                        StartLevel = _level, StartStage = _stage, Spirit = _spirit, Skills = _skills,
                        LayerBossSeconds = _layerBoss, TrainingSeconds = _training,
                        Refine = _refine, BossSeconds = _boss, FastSeconds = _fast, RageGain = _gain,
                        RageLoss = _loss, Policy = (Strategy)_strategy, Growth = (Curve)_curve,
                        Compare = i == 1, PowerRate = 1 + _power / 100d, CostRate = 1 + _cost / 100d,
                        HealthScaling = scaling, DropRate = Math.Min(_drop, data.Stats[StatIndex.DropChance].EndValue),
                        DropBasis = _goldBasis, BaseAttackGoldRatio = _baseAttackGoldPercent / 100d,
                        AttackFactor = _attackFactor, GoldFactor = _goldFactor
                    });
                }

                _completed = 0;
                _total = _runs * reports.Length;
                _cancel = new CancellationTokenSource();
                CancellationToken token = _cancel.Token;
                _task = Task.Run(() =>
                {
                    SimulationReport.CalculateAll(reports, token, () => Interlocked.Increment(ref _completed));

                    return reports;
                }, token);
            }
            catch (Exception exception)
            {
                _error = exception.Message;
            }
        }

        /// <summary>계산 한계와 실제 비교 시간을 알리고 시계열과 설정별 보고서를 표시한다.</summary>
        private void DrawResults()
        {
            var options = _reports[0].Options;
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField($"결과   /   {options.Minutes}분 × {options.Runs}회    ·    초당 {options.Taps}탭    ·    시드 {options.Seed}", EditorStyles.boldLabel);
            if (_reports[0].LimitMessage != null)
            {
                EditorGUILayout.HelpBox(_reports[0].LimitMessage +
                    $"\n요청 {options.Minutes}분 중 {_reports[0].Duration:0.###}초까지만 모든 반복을 동일하게 비교했습니다.", MessageType.Warning);
            }

            _metric = GUILayout.Toolbar(_metric, new[] { "평균 최고 스테이지", "평균 공격력 레벨", "평균 누적 골드" });
            DrawChart();
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < _reports.Length; i++)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.ExpandWidth(true)))
                    {
                        DrawReport(_reports[i], i == 0);
                    }
                }
            }
        }

        /// <summary>실제 공통 종료 시각에 맞춰 평균 표본과 선택 시각의 값을 그린다.</summary>
        private void DrawChart()
        {
            Rect rect = EditorGUILayout.GetControlRect(false, 180);
            rect.xMin += 72;
            rect.xMax -= 12;
            rect.yMin += 12;
            rect.yMax -= 20;
            BigDouble max = BigDouble.Max(1, _reports.Max(r => r.History[_metric].Max()));
            int size = _reports[0].History[_metric].Length;
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, new Color(0.08f, 0.1f, 0.14f));
                for (int i = 0; i <= 4; i++)
                {
                    float y = rect.yMax - rect.height * i / 4;
                    EditorGUI.DrawRect(new Rect(rect.x, y, rect.width, 1), new Color(1, 1, 1, 0.14f));
                    GUI.Label(new Rect(rect.x - 70, y - 9, 70, 18), (max * (i / 4d)).ToString("G4"), EditorStyles.miniLabel);
                }

                for (int i = 0; i < _reports.Length; i++)
                {
                    var points = new Vector3[size];
                    for (int j = 0; j < size; j++)
                    {
                        points[j] = new Vector3(rect.x + rect.width * j / (size - 1),
                            rect.yMax - rect.height * (float)(_reports[i].History[_metric][j] / max).ToDouble(), 0);
                    }

                    using (new Handles.DrawingScope(i == 0 ? _live : _trial))
                    {
                        Handles.DrawAAPolyLine(i == 0 ? 4 : 2, points);
                    }
                }

                float ratio = Mathf.Clamp01((Event.current.mousePosition.x - rect.x) / rect.width);
                int index = rect.Contains(Event.current.mousePosition) ? Mathf.RoundToInt(ratio * (size - 1)) : size - 1;
                float x = rect.x + rect.width * index / (size - 1);
                EditorGUI.DrawRect(new Rect(x, rect.y, 1, rect.height), Color.gray);
                string values = string.Join("     ", _reports.Select((r, i) => $"{(i == 0 ? "A" : "B")}   {r.History[_metric][index]:G5}"));
                GUI.Label(new Rect(rect.x, rect.yMax, rect.width, 20),
                    $"{_reports[0].Duration / 60d * index / (size - 1d):0.##}분     {values}");
            }
        }

        /// <summary>실행한 골드 지급 기준과 체력 설정, 도달 분포 및 정산 결과를 표시한다.</summary>
        private static void DrawReport(SimulationReport report, bool live)
        {
            var options = report.Options;
            var runs = report.Runs;
            var stats = options.Data.Stats;
            var style = new GUIStyle(EditorStyles.boldLabel);
            style.normal.textColor = live ? _live : _trial;
            GUILayout.Label(live ? "A   에셋 성장 설정" : "B   비교안", style);
            string goldBasis = options.DropBasis switch
            {
                GoldBasis.UpgradedAttack => $"순수 공격력의 {options.BaseAttackGoldRatio:P0}",
                GoldBasis.TapDamage => "최종 탭 피해",
                _ => $"최고 도달 기준 (시작 {options.Data.GoldScaling.BaseGold:G4})"
            };
            GUILayout.Label($"드롭 골드   {goldBasis} ×{options.GoldFactor:G4}");
            string power = live ? $"{stats[StatIndex.Attack].Growth - 1:P2}" : options.Growth == Curve.Exponential ?
                $"{options.PowerRate - 1:P2}" : options.Growth.ToString();
            StageHealthScaling hp = options.HealthScaling;
            GUILayout.Label($"공격 {power}   ·   기본 체력 {options.Data.Health[0]:N0}");
            GUILayout.Label($"1계층  +{hp.FirstLayerGrowth - 1:P2}   ·   지역 보스 ×{hp.FirstRegionBossFactor:G4}");
            GUILayout.Label($"돌파 ×{hp.LayerTransition:G4}   ·   이후 +{hp.LaterLayerGrowth - 1:P2}   ·   지역 보스 ×{hp.LaterRegionBossFactor:G4}");
            GUILayout.Label("최고 도달   하위 10% / 중앙 / 상위 10%", EditorStyles.miniLabel);
            GUILayout.Label($"{report.GetPercentile(0.1)}     /     {report.GetPercentile(0.5)}     /     {report.GetPercentile(0.9)}", EditorStyles.boldLabel);

            GUILayout.Label("반복 평균", EditorStyles.boldLabel);
            DrawLine("종료 스테이지", runs.Average(r => r.Stage));
            DrawLine("보스 처치", runs.Average(r => r.BossKills));
            DrawLine("샌드백 훈련 (초)", runs.Average(r => r.TrainingTime));
            DrawLine("샌드백 정산 골드", report.CalculateMean(r => r.TrainingGold));
            DrawLine("보스 실패", runs.Average(r => r.Failures));
            DrawLine("재련 단계", runs.Average(r => r.Refine));
            DrawLine("획득 골드", report.CalculateMean(r => r.Earned));
            DrawLine("스탯 소비", report.CalculateMean(r => r.StatCost));
            DrawLine("스킬 소비", report.CalculateMean(r => r.SkillCost));
            DrawLine("재련 소비", report.CalculateMean(r => r.RefineCost));
            DrawLine("잔액", report.CalculateMean(r => r.Gold));
            GUILayout.Label("최종 스탯 레벨", EditorStyles.boldLabel);
            string[] names = { "용사 공격력", "주문력", "드롭", "치명타 확률", "치명타 피해", "정령 공격력", "정령 간격", "정령 치명타", "정령 치명타 피해" };
            for (int i = 0; i < names.Length; i++)
            {
                DrawLine(names[i], runs.Average(r => r.Levels[i]));
            }

            GUILayout.Label("스킬 구매율 · 구매자 평균 시각", EditorStyles.boldLabel);
            for (int i = 0; i < options.Data.Skills.Length; i++)
            {
                var times = runs.Select(r => r.Unlock[i]).Where(t => t >= 0).ToArray();
                string value = times.Length == 0 ? "미구매" : $"{(double)times.Length / runs.Length:P0}  ·  {times.Average():0.0}초";
                GUILayout.Label($"{options.Data.Skills[i].Name}    {value}");
            }

            GUILayout.Label("유효 피해 비중", EditorStyles.boldLabel);
            // 큰 체력에서도 반복 간 합계가 넘치지 않도록 같은 값으로 나눈 뒤 비율을 구한다.
            BigDouble scale = BigDouble.Max(1d, runs.Max(r => r.Damage.Max()));
            double sum = runs.Sum(r => r.Damage.Sum(value => (value / scale).ToDouble()));
            for (int i = 0; i < options.Data.Skills.Length + 2; i++)
            {
                string name = i == 0 ? "용사" : i == 1 ? "정령" : options.Data.Skills[i - 2].Name;
                double share = sum > 0 ? runs.Sum(r => (r.Damage[i] / scale).ToDouble()) / sum : 0;
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 18), (float)share, $"{name}   {share:P1}");
            }

            GUILayout.Label("평균 체류 시간 상위 구간 (초)", EditorStyles.boldLabel);
            foreach (int stage in report.Bottlenecks)
            {
                DrawLine($"스테이지 {stage}", report.Seconds[stage]);
            }
        }

        /// <summary>수치가 커지면 과학적 표기법으로 줄여 열 안에 표시한다.</summary>
        private static void DrawLine(string title, BigDouble value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(title);
                GUILayout.FlexibleSpace();
                GUILayout.Label(value < 1e8 ? value.ToDouble().ToString("N1") : value.ToString("G5"));
            }
        }
    }
}
