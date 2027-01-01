using BreakInfinity;
using UnityEngine;

public class Spirit : MonoBehaviour
{
    [SerializeField] private Animator _animator; // 정령의 대기, 일반 공격, 각성 시전을 재생한다.
    [SerializeField] private SpiritAbilityGraphic _abilityEffects; // 정령을 원점으로 초월 준비와 타격을 그리는 표시 영역이다.

    private float _attackTimer; // 다음 공격까지 경과한 시간이다.
    private static readonly int _attackHash = Animator.StringToHash("Spirit_Attack"); // 공격 애니메이션 상태의 이름이다.
    private static readonly int _castTag = Animator.StringToHash("SpiritCast"); // 시전 중인 애니메이션의 공통 태그다.
    private int _lastCastFrame = -1; // Animator가 상태를 반영하기 전 같은 프레임의 일반 공격 모션을 막는다.
    private Monster _target; // 현재 공격할 몬스터다.
    private static readonly int _avatarHash = Animator.StringToHash("Spirit_Cast_306"); // 강림에 재사용하는 기존 시전 모션이다.

    public SpiritMana Mana { get; } = new(); // 현재 전투 정령에만 유지하는 각성 마력이다.
    internal SpiritAbilityRuntime Ability { get; } = new(); // 10각성으로 열린 중앙 능력과 현재 전투의 발동 상태다.

    /// <summary>폭주로 강림을 발동할 때 정령의 소환 모션을 재생한다.</summary>
    private void PlayAvatarAnimation()
    {
        if (_animator == null)
        {
            return;
        }

        _lastCastFrame = Time.frameCount;
        _animator.Play(_avatarHash, 0, 0f);
    }

    /// <summary>독립 전투 전환 시 평타 주기, 마력, 공명, 강림과 초월 누적을 함께 초기화한다.</summary>
    public void ResetCombat()
    {
        _attackTimer = 0f;
        Mana.ResetCombat();
        Ability.ResetCombat();
    }

    /// <summary>구속이 없고 마력 주입 중이면 탭마다 장착한 공명 배율로 공명탄을 요청한다.</summary>
    public void HandlePlayerAttack()
    {
        if (Mana.IsAttuned && StageManager.Instance.Debuffs?.IsSpiritBound != true)
        {
            Mana.Attacks.FireResonance(_target, Mana.Bonuses.Resonance);
        }
    }

    /// <summary>
    /// 활성화될 때 평타 시간을 초기화하고 초월 연출을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        Ability.Effects = _abilityEffects;
        _attackTimer = 0f;
    }

    /// <summary>
    /// 스테이지 변경 시 현재 몬스터를 공격 대상으로 설정한다.
    /// </summary>
    public void HandleStageChanged(int stage)
    {
        _target = StageManager.Instance.CurrentMonster;
    }

    /// <summary>일반 공격, 마력 방출과 초월이 공유할 피해를 각성 배율과 최종 피해 배율로 계산한다.</summary>
    internal static BigDouble CalculateBasicAttackPower()
    {
        StatManager stats = StatManager.Instance;
        double awakeningMultiplier = GameManager.Instance.Awakening.Effects.BasicAttackMultiplier;
        return DamageCalculator.CalculateSpiritDamage(
            stats.Spirit.Attack.CurrentValue,
            awakeningMultiplier,
            stats.Player.FinalDamageMultiplier);
    }

    /// <summary>공격 주기를 갱신하고 정령의 치명타 확률을 한 번 판정해 평타와 조건부 초월 효과에 함께 사용한다.</summary>
    private void Update()
    {
        StageManager stage = StageManager.Instance;
        PartyDebuffs debuffs = stage != null ? stage.Debuffs : null;
        bool canAttack = stage != null && _target != null && _target.CanTakeDamage && debuffs?.IsSpiritBound != true;
        if (Mana.Tick(Time.deltaTime, canAttack))
        {
            PlayAvatarAnimation();
        }
        Ability.Tick(Time.deltaTime, canAttack);
        if (!canAttack || !_target.CanTakeDamage)
        {
            return;
        }

        SpiritStats spirit = StatManager.Instance.Spirit;
        _attackTimer += Time.deltaTime * (debuffs?.SpiritSpeedRate ?? 1f);
        SpiritBasicShot shot = Ability.GetBasicShot();
        float interval = (float)spirit.AttackInterval.CurrentValue.ToDouble() * shot.Weight;
        Ability.UpdateWindup(_attackTimer < interval ? _attackTimer / interval : 0f);
        if (_attackTimer < interval)
        {
            return;
        }

        _attackTimer = 0f;
        if (_animator != null && _lastCastFrame != Time.frameCount &&
            _animator.GetCurrentAnimatorStateInfo(0).tagHash != _castTag)
        {
            _animator.Play(_attackHash, 0, 0f);
        }

        SpiritProjectile projectile = PoolManager.Instance.Get<SpiritProjectile>();
        bool isCritical = Probability.RollPercent(spirit.CriticalChance.CurrentValue.ToDouble());
        BigDouble criticalMultiplier = isCritical ? spirit.CriticalDamage.CurrentValue : BigDouble.One;
        if (projectile != null)
        {
            double multiplier = Mana.GetBasicAttackMultiplier(isCritical);
            BigDouble damage = shot.CalculateDamage(CalculateBasicAttackPower(), multiplier, criticalMultiplier);
            projectile.Launch(_target, isCritical, damage, shot);
            Ability.HandleLaunch();
        }
    }
}
