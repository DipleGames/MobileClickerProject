using BreakInfinity;

namespace BalanceTool
{
    internal enum PurchaseKind
    {
        None,
        Stat,
        Skill,
        Refinement
    }

    /// <summary>현재 잔액으로 살 수 있는 항목 중 전략에 맞는 한 건을 고른다. 결제는 전투 정산에서 처리한다.</summary>
    internal struct PurchaseChoice
    {
        private BigDouble _priorityCost; // 전략 가중치를 반영한 비교용 가격이다.

        public PurchaseKind Kind { get; private set; }
        public int Index { get; private set; }
        public BigDouble Cost { get; private set; }

        /// <summary>가격이 같으면 스탯, 스킬, 재련 순서에서 먼저 고른 항목을 유지한다.</summary>
        public static PurchaseChoice Select(Scenario options, RunResult player, BigDouble dropChance,
            int clearedLayers, BigDouble? refinementCost)
        {
            PurchaseChoice choice = default;
            choice.ConsiderStats(options, player, dropChance);
            if (options.Skills)
            {
                choice.ConsiderSkills(options, player, clearedLayers);
            }
            if (refinementCost.HasValue)
            {
                choice.Consider(PurchaseKind.Refinement, 0, refinementCost.Value, player.Gold, false);
            }
            return choice;
        }

        /// <summary>사용하지 않는 전투 기능과 상한에 도달한 스탯을 제외하고 강화 비용을 비교한다.</summary>
        private void ConsiderStats(Scenario options, RunResult player, BigDouble dropChance)
        {
            for (int i = 0; i < options.Data.Stats.Length; i++)
            {
                bool spiritStat = i >= StatIndex.SpiritAttack;
                if ((spiritStat && !options.Spirit) || (i == StatIndex.Ability && !options.Skills))
                {
                    continue;
                }

                StatData stat = options.Data.Stats[i];
                int level = player.Levels[i];
                if ((stat.Limit > 0 && level >= stat.Limit) || (i == StatIndex.DropChance && dropChance >= stat.EndValue))
                {
                    continue;
                }

                bool priority = options.Policy switch
                {
                    Strategy.Attack => i == StatIndex.Attack,
                    Strategy.Magic => i == StatIndex.Ability,
                    Strategy.Spirit => spiritStat,
                    _ => false
                };
                BigDouble cost = options.CalculateCost(stat.Cost, stat.CostGrowth, level);
                Consider(PurchaseKind.Stat, i, cost, player.Gold, priority);
            }
        }

        /// <summary>미습득 스킬은 계층 개방 조건을 확인하고, 이미 보유한 스킬은 다음 강화 비용을 비교한다.</summary>
        private void ConsiderSkills(Scenario options, RunResult player, int clearedLayers)
        {
            for (int id = 0; id < options.Data.Skills.Length; id++)
            {
                SkillData skill = options.Data.Skills[id];
                int level = player.Skills[id];
                if ((level == 0 && clearedLayers < skill.RequiredClearedLayers) || (skill.Limit > 0 && level >= skill.Limit))
                {
                    continue;
                }

                BigDouble cost = level == 0 ? skill.Price : options.CalculateCost(skill.Cost, skill.CostGrowth, level);
                Consider(PurchaseKind.Skill, id, cost, player.Gold, options.Policy == Strategy.Magic);
            }
        }

        /// <summary>우선 항목은 절반 가격으로 비교하고 실제로 지불할 금액은 원가로 기록한다.</summary>
        private void Consider(PurchaseKind kind, int index, BigDouble cost, BigDouble gold, bool priority)
        {
            BigDouble priorityCost = priority ? cost / 2 : cost;
            if (cost <= gold && (Kind == PurchaseKind.None || priorityCost < _priorityCost))
            {
                Kind = kind;
                Index = index;
                Cost = cost;
                _priorityCost = priorityCost;
            }
        }
    }
}
