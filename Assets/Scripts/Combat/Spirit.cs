using BreakInfinity;
using UnityEngine;

public class Spirit : MonoBehaviour
{
    [SerializeField] private Animator _animator; // 정령의 대기, 일반 공격, 스킬 시전을 재생한다.

    private float _attackTimer; // 다음 공격까지 경과한 시간이다.
    private static readonly int _attackHash = Animator.StringToHash("Spirit_Attack"); // 공격 애니메이션 상태의 이름이다.
    private static readonly int _castTag = Animator.StringToHash("SpiritCast"); // 시전 중인 애니메이션의 공통 태그다.
    private int _lastCastFrame = -1; // Animator가 상태를 반영하기 전 같은 프레임의 일반 공격 모션을 막는다.
    private Monster _target; // 현재 공격할 몬스터다.
    private SpiritResonance _resonance; // 공명탄과 명중 연출을 지정한 시전 스킬이다.
    private int _resonanceCharges; // 용사의 다음 공격에 동행할 정령 투사체 수다.
    private BigDouble _resonanceDamage; // 공명 시전 당시의 발사당 피해다.

    /// <summary>정령 스킬 ID에 맞는 시전 동작을 첫 프레임부터 재생한다.</summary>
    public void PlaySkillAnimation(int skillId)
    {
        if (_animator == null)
        {
            return;
        }

        _lastCastFrame = Time.frameCount;
        _animator.Play($"Spirit_Cast_{skillId}", 0, 0f);
    }

    /// <summary>독립된 전투로 넘어갈 때 남은 공명탄과 누적된 자동 공격 시간을 비운다.</summary>
    public void ResetCombat()
    {
        _resonanceCharges = 0;
        _attackTimer = 0f;
    }

    /// <summary>용사 공격에 동행할 공명 스킬과 발사 횟수, 시전 피해를 저장한다.</summary>
    public void StartResonance(SpiritResonance skill, BigDouble damage)
    {
        _resonanceDamage = damage;
        _resonance = skill;
        _resonanceCharges = skill.HitCount;
    }

    /// <summary>구속 중에는 공명탄을 보존하고 해제 후 용사 공격마다 한 발씩 발사한다.</summary>
    public void HandlePlayerAttack()
    {
        if (_resonanceCharges > 0 && StageManager.Instance.Debuffs?.IsSpiritBound != true)
        {
            _resonanceCharges--;
            _resonance.LaunchProjectile(_resonanceDamage, arc: _resonanceCharges % 2 == 0 ? 68f : -42f);
        }
    }


    /// <summary>
    /// 활성화될 때 다음 공격을 위한 시간을 초기화한다.
    /// </summary>
    private void OnEnable()
    {
        _attackTimer = 0f;
    }

    /// <summary>
    /// 스테이지 변경 시 현재 몬스터를 공격 대상으로 설정한다.
    /// </summary>
    public void HandleStageChanged(int stage)
    {
        _target = StageManager.Instance.CurrentMonster;
    }

    /// <summary>구속 중에는 공격을 멈추고 시간 왜곡에 맞춰 평타 간격을 조절한다. 치명타는 발사할 때 판정한다.</summary>
    private void Update()
    {
        if (StageManager.Instance == null)
        {
            return;
        }

        if (_target == null || _target.currentMonsterData == null || _target.IsDie)
        {
            return;
        }

        PartyDebuffs debuffs = StageManager.Instance.Debuffs;
        if (debuffs?.IsSpiritBound == true)
        {
            return;
        }

        SpiritStats spirit = StatManager.Instance.Spirit;
        _attackTimer += Time.deltaTime * (debuffs?.SpiritSpeedRate ?? 1f);
        if (_attackTimer < (float)spirit.AttackInterval.CurrentValue.ToDouble())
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
        bool isCritical = CriticalHitChance.Roll(spirit.CriticalChance.CurrentValue.ToDouble());
        double criticalMultiplier = isCritical ? spirit.CriticalDamage.CurrentValue.ToDouble() : 1;
        BigDouble damage = DamageCalculator.CalculateSpiritDamage(spirit.Attack.CurrentValue, criticalMultiplier);

        if (projectile != null)
        {
            projectile.Launch(_target, isCritical, damage);
        }
    }
}
