using System;

/// <summary>숫자는 첫 지역 편성의 원본 위치다.</summary>
internal enum TutorialEncounter
{
    First = 1,
    AfterUpgrade = 2,
    Boss = 5
}

/// <summary>실전 데이터와 독립된 훈련의 공격력, 처치 보상, 스킬 상태를 계산한다.</summary>
internal sealed class TutorialFlow
{
    internal const int Cost = 100; // 한 번 처치하면 다음 행동에 필요한 연습 골드가 모인다.
    private const int AttackIncrease = 5; // 연습용 공격력 한 단계의 증가량
    internal int Gold { get; private set; } // 실전 지갑에 반영하지 않는 잔액
    internal int Attack { get; private set; } = 100; // 현재 일반 공격 피해
    internal int NextAttack => Attack + AttackIncrease;
    internal int Health { get; private set; } // 남은 훈련 체력
    internal int MaxHealth { get; private set; } // 체력 막대 기준
    internal int RemainingHits => (Health + Attack - 1) / Attack;
    internal int Slot { get; set; } = -1; // 플레이어가 직접 고른 슬롯
    internal TutorialEncounter Encounter { get; private set; } // 현재 상대와 처치 보상 구분

    /// <summary>첫 상대는 세 번, 강화 후 상대는 한 번에 처치하도록 현재 공격력을 기준으로 정한다.</summary>
    internal void StartBattle(TutorialEncounter encounter)
    {
        Encounter = encounter;
        MaxHealth = encounter switch
        {
            TutorialEncounter.First => Attack * 3,
            TutorialEncounter.AfterUpgrade => Attack,
            TutorialEncounter.Boss => 500,
            _ => throw new ArgumentOutOfRangeException(nameof(encounter))
        };
        Health = MaxHealth;
    }

    /// <summary>공격 한 번의 결과를 계산하며 살아 있던 일반 적을 처치한 순간에만 골드를 지급한다.</summary>
    internal int ApplyHit()
    {
        if (Health <= 0)
        {
            return 0;
        }
        bool boss = Encounter == TutorialEncounter.Boss;
        int damage = boss ? Health : Math.Min(Health, Attack);
        Health -= damage;
        if (Health == 0 && !boss)
        {
            Gold += Cost;
        }
        return damage;
    }

    /// <summary>다음 행동을 위한 연습 골드가 있을 때만 비용을 차감한다.</summary>
    internal void SpendGold()
    {
        if (Gold < Cost)
        {
            throw new InvalidOperationException("훈련용 골드가 부족합니다.");
        }
        Gold -= Cost;
    }

    /// <summary>첫 처치 보상으로 공격력을 한 단계 올린다.</summary>
    internal void UpgradeAttack()
    {
        SpendGold();
        Attack = NextAttack;
    }

    /// <summary>연습 재련 성공에 따른 무기 공격력 증가분을 적용한다.</summary>
    internal void RefineWeapon()
    {
        Attack = Attack * 110 / 100;
    }
}
