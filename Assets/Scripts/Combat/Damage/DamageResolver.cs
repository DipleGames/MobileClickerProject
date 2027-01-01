using BreakInfinity;

/// <summary>적중 차단과 저주 발동, 출처별 저항, 보호막을 순서대로 한 번씩 처리한다.</summary>
internal static class DamageResolver
{
    /// <summary>차단을 통과한 용사 평타에만 방어력을 적용하고 저주 추가 피해는 별도로 보정한다.</summary>
    public static bool TryResolve(in DamageRequest request, BigDouble health, MonsterCurses curses,
        int defensePercent, IMonsterDefense defense, out DamageResult result)
    {
        if (request.CanBeBlocked && defense?.TryBlock(request.Source, request.Amount) == true)
        {
            result = default;
            return false;
        }

        BigDouble damage = request.Source == DamageSource.HeroBasic
            ? StageDefense.ApplyToHeroAttack(request.Amount, defensePercent)
            : request.Amount;
        BigDouble bonus = request.IsDirectHit ? curses.HandleHit() : 0d;
        if (defense != null)
        {
            damage = defense.GetDamage(damage, request.Source);
            if (bonus > 0d)
            {
                bonus = defense.GetDamage(bonus, DamageSource.Curse);
            }
        }

        // 보호막과 훈련 대상이 흡수한 직격도 적중이다. 직격과 추가 피해는 합산해 한 번만 전달한다.
        BigDouble total = damage + bonus;
        BigDouble remaining = defense?.AbsorbDamage(total) ?? total;
        result = new DamageResult(request, damage, bonus, remaining, health);
        return true;
    }
}
