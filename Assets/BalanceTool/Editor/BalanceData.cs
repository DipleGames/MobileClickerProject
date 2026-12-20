using System;
using UnityEditor;
using UnityEngine;

namespace BalanceTool
{
    internal sealed class StatData
    {
        public int Limit; // 최대 강화 레벨이며 0은 무제한이다.
        public double EndValue; // 상한에서의 확률 또는 공격 간격이다.
        public double Base, Growth, Cost, CostGrowth; // 기본 수치와 성장 계수, 첫 강화 비용과 비용 배율이다.
    }

    internal sealed class SkillData
    {
        public string Name; // 게임에 표시되는 스킬명이다.
        public double Price, Cost, CostGrowth, Power, Cooldown; // 구매가, 강화 규칙, 피해 계수와 쿨타임이다.
        public int Limit; // 강화 상한이다.
    }

    internal sealed class BalanceData
    {
        public StatData[] Stats; // 용사 5종, 정령 4종 순서다.
        public SkillData[] Skills = new SkillData[6]; // 공격 계열 ID 101~106을 순서대로 복사한 시뮬레이션 슬롯이다.
        private readonly double[] _bossHealth = new double[5]; // 보스별 기본 체력과 개별 배율의 곱
        private double[] _rankFactors; // 순환별로 실제 적용할 준비된 등급 배율
        public double[] Health; // 순환하는 지역별 일반·보스 기본 체력이다.
        public StageHealthScaling HealthScaling; // 시뮬레이션을 시작할 때 복사한 계층별 체력 설정
        public double Threshold, ExecutionFactor, HitInterval, Reduction; // 처형 조건과 배율, 낙검 간격, 시간 절단 효과다.
        public int Hits; // 검의 비 타격 수다.
        public double RefineBonus, RefineCost; // 재련 단계 보너스와 비용 배율이다.
        public int[] Success, Failure; // 재련 확률을 만분율로 저장한다.

        /// <summary>실행 전 일반 스테이지와 계층 설정, 강화 수치를 작업 스레드용 데이터로 복사한다.</summary>
        public static BalanceData Load()
        {
            var data = new BalanceData();
            data.Stats = new[]
            {
                LoadStat("Player/Configs/AttackConfig", "baseAttack", "attackMultiplier"),
                LoadStat("Player/Configs/AbilityConfig", "baseAbility", "abilityMultiplier"),
                LoadStat("Player/Configs/DropConfig", "baseProb", endField: "maxChance"),
                LoadStat("Player/Configs/CriticalChanceConfig", "baseChance", endField: "maxChance"),
                LoadStat("Player/Configs/CriticalValueConfig", "baseValue", "valueBonus"),
                LoadStat("Spirit/Configs/SpiritAttackPowerConfig", "baseAttackPower", "attackMultiplier"),
                LoadStat("Spirit/Configs/SpiritAttackIntervalConfig", "baseInterval", endField: "minimumInterval"),
                LoadStat("Spirit/Configs/SpiritCriticalChanceConfig", "baseChance", endField: "maxChance"),
                LoadStat("Spirit/Configs/SpiritCriticalValueConfig", "baseValue", "valueBonus")
            };
            data.LoadStages();
            data.LoadLayerBosses();
            data.LoadSkills();
            data.LoadRefinement();
            return data;
        }

        /// <summary>계층별 성장 설정과 지역별 몬스터의 원본 체력을 출현 순서로 읽는다.</summary>
        private void LoadStages()
        {
            using var stage = OpenAsset("Stage/Configs/StageConfig");
            HealthScaling = new StageHealthScaling
            {
                FirstLayerGrowth = ReadNumber(stage, "hpMultiplier"),
                FirstRegionBossFactor = ReadNumber(stage, "bossHpMultiplier"),
                LayerTransition = ReadNumber(stage, "layerTransitionMultiplier"),
                LaterLayerGrowth = ReadNumber(stage, "laterStageHpMultiplier"),
                LaterRegionBossFactor = ReadNumber(stage, "laterRegionBossMultiplier")
            };
            Health = new double[ReadProperty(stage, "regions").arraySize * 10];
            for (int i = 0; i < Health.Length; i++)
            {
                int slot = i % 10;
                string group = slot % 5 == 4 ? $"bossMonsters.Array.data[{slot / 5}]" :
                    $"normalMonsters.Array.data[{slot - slot / 5}]";
                Health[i] = ReadNumber(stage, $"regions.Array.data[{i / 10}].{group}.monsterHP");
            }
        }

        /// <summary>편집기 전용 어셈블리에서 보스 순서와 등급 배율을 읽고 빈 슬롯의 대체값을 정한다.</summary>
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
            _rankFactors = new double[Math.Max(1, ranks.arraySize)];
            _rankFactors[0] = 1d;
            for (int i = 0; i < ranks.arraySize; i++)
            {
                var rank = ranks.GetArrayElementAtIndex(i);
                double factor = rank.FindPropertyRelative("healthMultiplier").doubleValue;
                string prefix = rank.FindPropertyRelative("prefix").stringValue;
                bool ready = factor > 0d && (i == 0 || !string.IsNullOrWhiteSpace(prefix));
                _rankFactors[i] = ready ? factor : _rankFactors[Math.Max(0, i - 1)];
            }
        }

        /// <summary>게임과 같은 계층 간격을 사용하고 보스가 없으면 지역 보스로 진행한다.</summary>
        public bool IsLayerStage(int stage)
        {
            return StageProgression.IsLayerEntrance(stage) && _bossHealth[0] > 0d;
        }

        /// <summary>스테이지 번호에서 계층을 구해 순환과 등급을 반영한 성장 전 체력을 반환한다.</summary>
        public double GetLayerHealth(int stage)
        {
            int index = StageProgression.GetClearedLayerCount(stage);
            int rank = Math.Min(index / _bossHealth.Length, _rankFactors.Length - 1);
            return _bossHealth[index % _bossHealth.Length] * _rankFactors[rank];
        }

        /// <summary>공격 계열의 저장 ID를 확인하고 구매·강화·효과 설정을 0번부터 채운다.</summary>
        private void LoadSkills()
        {
            string[] names = { "Critical Hit", "Thunder Bolt", "Rage Burst", "Execution", "Blade Rain", "Time Slash" };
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
                    Price = ReadNumber(skill, "purchaseSettings.requiredGold"),
                    Cost = ReadNumber(skill, "upgradeSettings.baseUpgradeCost"),
                    CostGrowth = ReadNumber(skill, "upgradeSettings.upgradeCostMultiplier"),
                    Limit = ReadProperty(skill, "upgradeSettings.maxLevel").intValue,
                    Power = ReadNumber(skill, "skillMultiplier"),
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

        /// <summary>재련 설정과 연결된 확률 표에서 시도 가능한 단계만 읽는다.</summary>
        private void LoadRefinement()
        {
            using var config = OpenAsset("Refinement/Configs/RefinementConfig");
            RefineBonus = ReadNumber(config, "_attackBonusPerLevel");
            RefineCost = ReadNumber(config, "_tapDamageCostMultiplier");
            using var rates = new SerializedObject(ReadProperty(config, "_rateConfig").objectReferenceValue);
            int count = ReadProperty(rates, "_rates").arraySize - 1;
            Success = new int[count];
            Failure = new int[count];
            for (int i = 0; i < count; i++)
            {
                string row = $"_rates.Array.data[{i}].";
                Success[i] = Mathf.RoundToInt(ReadProperty(rates, row + "_successRate").floatValue * 100);
                Failure[i] = Mathf.RoundToInt(ReadProperty(rates, row + "_failureRate").floatValue * 100);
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
