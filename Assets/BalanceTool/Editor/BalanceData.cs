using System;
using UnityEditor;

namespace BalanceTool
{
    /// <summary>설정에서 읽어 온 스탯과 시뮬레이션의 레벨, 전투 수치가 공유하는 배열 순서다.</summary>
    internal static class StatIndex
    {
        public const int Attack = 0; // 용사 공격력
        public const int Ability = 1; // 주문력
        public const int DropChance = 2; // 골드 드롭 확률
        public const int CriticalChance = 3; // 용사 치명타 확률
        public const int CriticalDamage = 4; // 용사 치명타 피해 배율
        public const int SpiritAttack = 5; // 정령 공격력부터 정령 전용 스탯이 시작된다.
        public const int SpiritInterval = 6; // 정령 공격 간격
        public const int SpiritCriticalChance = 7; // 정령 치명타 확률
        public const int SpiritCriticalDamage = 8; // 정령 치명타 피해 배율
    }

    internal sealed class StatData
    {
        public int Limit; // 최대 강화 레벨이며 0은 무제한이다.
        public double EndValue; // 상한에서의 확률 또는 공격 간격이다.
        public double Base, Growth, Cost, CostGrowth; // 기본 수치와 성장 계수, 첫 강화 비용과 비용 배율이다.
    }

    internal sealed class SkillData
    {
        public string Name; // 게임에 표시되는 스킬명이다.
        public int RequiredClearedLayers; // 처음 구매하기 전에 돌파해야 하는 계층 수다.
        public double Price, Cost, CostGrowth; // 습득 가격과 첫 강화 비용, 비용 증가 배율이다.
        public double Power, PowerGrowth, Cooldown; // 1레벨 타격당 계수와 피해 성장 배율, 기본 쿨타임이다.
        public int Limit; // 강화 상한이다.
    }

    internal sealed class BalanceData
    {
        private const string DropConfigPath = "Player/Configs/DropConfig"; // 드롭 확률과 스테이지별 골드를 함께 관리하는 설정이다.
        public StatData[] Stats; // 용사 5종, 정령 4종 순서다.
        public SkillData[] Skills; // 공격 계열 ID 101~106을 순서대로 복사한 시뮬레이션 슬롯이다.
        private readonly double[] _bossHealth = new double[5]; // 보스별 기본 체력과 개별 배율의 곱
        private (double HealthFactor, int DefensePercent)[] _ranks; // 같은 등급에서 읽은 체력 배율과 방어력이다.
        private int _regionBossDefensePercent; // 계층 보스와 별도로 적용하는 지역 보스 방어력이다.
        public double[] Health; // 순환하는 지역별 일반·보스 기본 체력이다.
        public StageHealthScaling HealthScaling; // 시뮬레이션을 시작할 때 복사한 계층별 체력 설정
        public StageGoldScaling GoldScaling; // 시뮬레이션을 시작할 때 복사한 최고 도달 스테이지별 골드 설정
        public double Threshold, ExecutionFactor, HitInterval, Reduction; // 처형 조건과 배율, 낙검 간격, 시간 절단 효과다.
        public int Hits; // 검의 비 타격 수다.
        public double[] RefineMultipliers; // +0부터 최고 단계까지 게임 설정에서 계산한 공격력 배율이다.
        public float[] MaxRageMultipliers; // 재련 단계별로 분노가 가득 찼을 때 적용할 배율이다.
        public double RefinementEfficiencyPerLayer; // 계층 하나를 돌파할 때 더하는 재련 효율이다.
        public RefinementRates[] RefineRates; // 재련을 시도할 수 있는 각 단계의 확률표다.

        /// <summary>스테이지와 계층 설정, 드롭 골드, 용사와 정령의 강화 수치를 시뮬레이션용 데이터로 복사한다.</summary>
        public static BalanceData Load()
        {
            var data = new BalanceData();
            data.Stats = new[]
            {
                LoadStat("Player/Configs/AttackConfig", "baseAttack", "attackMultiplier"),
                LoadStat("Player/Configs/AbilityConfig", "baseAbility", "abilityMultiplier"),
                LoadStat(DropConfigPath, "baseProb", endField: "maxChance"),
                LoadStat("Player/Configs/CriticalChanceConfig", "baseChance", endField: "maxChance"),
                LoadStat("Player/Configs/CriticalValueConfig", "baseValue", "valueBonus"),
                LoadStat("Spirit/Configs/Stats/SpiritAttackPowerConfig", "baseAttackPower", "attackMultiplier"),
                LoadStat("Spirit/Configs/Stats/SpiritAttackIntervalConfig", "baseInterval", endField: "minimumInterval"),
                LoadStat("Spirit/Configs/Stats/SpiritCriticalChanceConfig", "baseChance", endField: "maxChance"),
                LoadStat("Spirit/Configs/Stats/SpiritCriticalValueConfig", "baseValue", "valueBonus")
            };
            data.LoadGoldScaling();
            data.LoadStages();
            data.LoadLayerBosses();
            data.LoadSkills();
            data.LoadRefinement();
            return data;
        }

        /// <summary>시뮬레이터 창의 연타 간격, 충전량과 초당 감소량 초깃값을 전투용 분노 설정에서 읽는다.</summary>
        internal static (float Interval, float Gain, float Decay) LoadRageDefaults()
        {
            using var rage = OpenAsset("Player/Configs/RageConfig");
            return ((float)ReadNumber(rage, "_fastClickInterval"),
                (float)ReadNumber(rage, "_gaugeIncreasePerFastClick"),
                (float)ReadNumber(rage, "_gaugeDecayPerSecond"));
        }

        /// <summary>게임의 드롭 설정에서 기본 금액과 스테이지 성장, 계층 진입, 샌드백 훈련 배율을 복사한다.</summary>
        private void LoadGoldScaling()
        {
            using var drop = OpenAsset(DropConfigPath);
            var entries = ReadProperty(drop, "layerEntryGoldMultipliers");
            var multipliers = new double[entries.arraySize];
            for (int i = 0; i < multipliers.Length; i++)
            {
                multipliers[i] = entries.GetArrayElementAtIndex(i).doubleValue;
            }

            GoldScaling = new StageGoldScaling
            {
                BaseGold = ReadNumber(drop, "baseGold"),
                StageMultiplier = ReadNumber(drop, "stageGoldMultiplier"),
                SecondLayerMultiplier = ReadNumber(drop, "secondLayerGoldMultiplier"),
                LayerEntryMultipliers = multipliers,
                TrainingGoldMultiplier = ReadNumber(drop, "trainingGoldMultiplier")
            };
        }

        /// <summary>번들을 실행하지 않고 편성의 원본 체력, 계층별 성장 설정과 지역 보스 방어력을 읽는다.</summary>
        private void LoadStages()
        {
            using var stage = OpenAsset("Stage/Configs/StageConfig");
            _regionBossDefensePercent = ReadProperty(stage, "regionBossDefensePercent").intValue;
            HealthScaling = new StageHealthScaling
            {
                FirstLayerGrowth = ReadNumber(stage, "hpMultiplier"),
                FirstRegionBossFactor = ReadNumber(stage, "bossHpMultiplier"),
                LayerTransition = ReadNumber(stage, "layerTransitionMultiplier"),
                LaterLayerGrowth = ReadNumber(stage, "laterStageHpMultiplier"),
                LaterRegionBossFactor = ReadNumber(stage, "laterRegionBossMultiplier")
            };
            SerializedProperty groups = ReadProperty(stage, "_monsterGroups");
            Health = new double[groups.arraySize * StageProgression.StagesPerGroup];
            for (int i = 0; i < groups.arraySize; i++)
            {
                string guid = groups.GetArrayElementAtIndex(i).FindPropertyRelative("m_AssetGUID").stringValue;
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>(path);
                if (asset == null)
                {
                    throw new InvalidOperationException($"몬스터 편성 {i + 1}번을 찾을 수 없습니다. GUID {guid}");
                }
                using var group = new SerializedObject(asset);
                for (int slot = 0; slot < StageProgression.StagesPerGroup; slot++)
                {
                    Health[i * StageProgression.StagesPerGroup + slot] = ReadNumber(group, $"_monsters.Array.data[{slot}].monsterHP");
                }
            }
        }

        /// <summary>보스 순서와 등급별 체력 배율, 방어력을 읽고 빈 슬롯에 실전과 같은 대체값을 지정한다.</summary>
        private void LoadLayerBosses()
        {
            using var catalog = OpenAsset("LayerBoss/Configs/LayerBossCatalog");
            SerializedProperty bosses = ReadProperty(catalog, "_bosses");
            double fallback = 0d;
            for (int i = 0; i < bosses.arraySize; i++)
            {
                var boss = bosses.GetArrayElementAtIndex(i);
                if (boss.FindPropertyRelative("portrait").objectReferenceValue == null ||
                    boss.FindPropertyRelative("monster.monsterAOC").objectReferenceValue == null ||
                    boss.FindPropertyRelative("size").doubleValue <= 0 ||
                    string.IsNullOrWhiteSpace(boss.FindPropertyRelative("name").stringValue))
                {
                    continue;
                }

                double health = boss.FindPropertyRelative("monster.monsterHP").doubleValue;
                double multiplier = boss.FindPropertyRelative("healthMultiplier").doubleValue;
                if (health <= 0d || multiplier <= 0d)
                {
                    continue;
                }

                if (fallback == 0d)
                {
                    fallback = health * multiplier;
                }
                if (i < _bossHealth.Length)
                {
                    _bossHealth[i] = health * multiplier;
                }
            }
            for (int i = 0; i < _bossHealth.Length; i++)
            {
                if (_bossHealth[i] == 0d)
                {
                    _bossHealth[i] = fallback;
                }
            }

            SerializedProperty ranks = ReadProperty(catalog, "_ranks");
            _ranks = new (double HealthFactor, int DefensePercent)[Math.Max(1, ranks.arraySize)];
            _ranks[0] = (1d, StageDefense.BaseLayerDefensePercent);
            for (int i = 0; i < ranks.arraySize; i++)
            {
                var rank = ranks.GetArrayElementAtIndex(i);
                double factor = rank.FindPropertyRelative("healthMultiplier").doubleValue;
                string prefix = rank.FindPropertyRelative("prefix").stringValue;
                bool ready = factor > 0d && (i == 0 || !string.IsNullOrWhiteSpace(prefix));
                _ranks[i] = ready
                    ? (factor, rank.FindPropertyRelative("defensePercent").intValue)
                    : _ranks[Math.Max(0, i - 1)];
            }
        }

        /// <summary>게임과 같은 계층 간격을 사용하고 보스가 없으면 지역 보스로 진행한다.</summary>
        public bool IsLayerStage(int stage)
        {
            return StageProgression.IsLayerEntrance(stage) && _bossHealth[0] > 0d;
        }

        /// <summary>현재 계층에 해당하는 등급을 조회하고 마지막 등급 이후에도 같은 설정을 유지한다.</summary>
        private (double HealthFactor, int DefensePercent) GetLayerRank(int stage)
        {
            int cycle = StageProgression.GetClearedLayerCount(stage) / _bossHealth.Length;
            return _ranks[Math.Min(cycle, _ranks.Length - 1)];
        }

        /// <summary>계층 보스의 등장 순서와 해당 등급의 배율로 성장 전 체력을 구한다.</summary>
        public double GetLayerHealth(int stage)
        {
            int index = StageProgression.GetClearedLayerCount(stage);
            return _bossHealth[index % _bossHealth.Length] * GetLayerRank(stage).HealthFactor;
        }

        /// <summary>계층 보스를 우선하고 지역 보스와 일반 몬스터를 구분해 전투 방어력을 정한다.</summary>
        public int GetDefensePercent(int stage)
        {
            if (IsLayerStage(stage))
            {
                return GetLayerRank(stage).DefensePercent;
            }
            return stage % StageProgression.StagesPerGroup == 0 ? _regionBossDefensePercent : 0;
        }

        /// <summary>공격 스킬의 저장 ID를 확인하고 개방 계층, 가격, 피해 성장과 효과 설정을 읽는다.</summary>
        private void LoadSkills()
        {
            string[] names = { "Critical Hit", "Thunder Bolt", "Rage Burst", "Execution", "Blade Rain", "Time Slash" };
            Skills = new SkillData[names.Length];
            for (int id = 0; id < names.Length; id++)
            {
                using var skill = OpenAsset("Skill/Configs/Definitions/" + names[id]);
                if (ReadProperty(skill, "skillID").intValue != 101 + id)
                {
                    throw new InvalidOperationException(names[id] + " 스킬 ID가 변경되었습니다.");
                }

                Skills[id] = new SkillData
                {
                    Name = ReadProperty(skill, "skillName").stringValue,
                    RequiredClearedLayers = ReadProperty(skill, "purchaseSettings.requiredClearedLayers").intValue,
                    Price = ReadNumber(skill, "purchaseSettings.requiredGold"),
                    Cost = ReadNumber(skill, "upgradeSettings.baseUpgradeCost"),
                    CostGrowth = ReadNumber(skill, "upgradeSettings.upgradeCostMultiplier"),
                    Limit = ReadProperty(skill, "upgradeSettings.maxLevel").intValue,
                    Power = ReadNumber(skill, "skillMultiplier"),
                    PowerGrowth = ReadNumber(skill, "damageGrowthMultiplier"),
                    Cooldown = ReadNumber(skill, "skillCoolTime")
                };
                using var effect = new SerializedObject(ReadProperty(skill, "skillEffect").objectReferenceValue);
                if (id == 3)
                {
                    Threshold = ReadNumber(effect, "_healthThreshold");
                    ExecutionFactor = ReadNumber(effect, "_damageMultiplier");
                }
                else if (id == 4)
                {
                    Hits = ReadProperty(effect, "_hitCount").intValue;
                    HitInterval = ReadNumber(effect, "_hitInterval");
                }
                else if (id == 5)
                {
                    Reduction = ReadNumber(effect, "_reductionSeconds");
                }
            }
        }

        /// <summary>게임 설정에서 계층별 재련 효율, 단계별 공격력과 최대 분노 배율, 확률표를 복사한다.</summary>
        private void LoadRefinement()
        {
            const string path = "Assets/GameDatas/Refinement/Configs/RefinementConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<RefinementConfig>(path);
            if (config == null)
            {
                throw new InvalidOperationException("재련 설정을 찾을 수 없습니다. " + path);
            }

            RefinementEfficiencyPerLayer = config.EfficiencyPerLayer;
            RefineMultipliers = new double[RefinementConfig.MaxLevel + 1];
            MaxRageMultipliers = new float[RefineMultipliers.Length];
            for (int level = 0; level < RefineMultipliers.Length; level++)
            {
                RefineMultipliers[level] = config.CalculateAttackMultiplier(level);
                MaxRageMultipliers[level] = config.GetMaxRageMultiplier(level);
            }

            RefineRates = new RefinementRates[RefinementConfig.MaxLevel];
            for (int level = 0; level < RefineRates.Length; level++)
            {
                if (!config.TryGetRates(level, out RefineRates[level]))
                {
                    throw new InvalidOperationException($"재련 +{level} 단계의 확률 설정을 확인하세요.");
                }
            }
        }

        /// <summary>무제한 스탯은 성장 계수를, 유한 스탯은 최대 레벨과 도달 수치를 읽는다.</summary>
        private static StatData LoadStat(string path, string field, string growth = null, string endField = null)
        {
            using var asset = OpenAsset(path);
            return new StatData
            {
                Base = ReadNumber(asset, field),
                Limit = endField == null ? 0 : ReadProperty(asset, "maxLevel").intValue,
                EndValue = endField == null ? 0 : ReadNumber(asset, endField),
                Growth = growth == null ? 0 : ReadNumber(asset, growth),
                Cost = ReadNumber(asset, "baseUpgradeCost"),
                CostGrowth = ReadNumber(asset, "upgradeCostMultiplier")
            };
        }

        /// <summary>설정 에셋을 찾아 읽기 전용 복사에 사용할 직렬화 객체를 연다.</summary>
        private static SerializedObject OpenAsset(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath("Assets/GameDatas/" + path + ".asset");
            if (!asset)
            {
                throw new InvalidOperationException("설정 에셋을 찾을 수 없습니다. " + path);
            }

            return new SerializedObject(asset);
        }

        /// <summary>필드가 누락된 경우 에셋과 필드명을 함께 알린다.</summary>
        private static SerializedProperty ReadProperty(SerializedObject asset, string field)
        {
            return asset.FindProperty(field) ?? throw new InvalidOperationException(asset.targetObject.name + " / " + field);
        }

        /// <summary>실수 설정값을 배정밀도로 읽는다.</summary>
        private static double ReadNumber(SerializedObject asset, string field)
        {
            return ReadProperty(asset, field).doubleValue;
        }
    }
}
