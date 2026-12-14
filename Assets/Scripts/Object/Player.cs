using UnityEngine;

public class Player : SingleTon<Player>
{
    [SerializeField] private Animator _anim;
    [SerializeField] private GameObject _slash;
    private AnimatorOverrideController _overrideController; // 무기 모션 교체용 컨트롤러
    private WeaponMotion _currentMotion; // 현재 적용된 무기 모션
    private RefinementManager _refinementManager; // 무기 모션 변경 이벤트를 구독한 재련 매니저다.
    public Spirit spirit;

    private static readonly int[] _attackHashes = // 클릭 순서대로 재생하는 기본 공격 상태다.
    {
        Animator.StringToHash("Player_Attack1"),
        Animator.StringToHash("Player_Attack2"),
        Animator.StringToHash("Player_Attack3"),
        Animator.StringToHash("Player_Attack4")
    };
    private static readonly int _buffHash = Animator.StringToHash("Player_BuffMotion"); // 축복 활성화 자세다.
    private static readonly int _playerSkillAttackHash = Animator.StringToHash("Player_Skill_Attack");

    private int _nextAttackIndex; // 다음 클릭에서 재생할 공격 순서다.

    /// <summary>용사 전용 컨트롤러를 생성하고 이번 씬의 재련 단계 변경을 구독한다.</summary>
    private void Start()
    {
        _overrideController = new AnimatorOverrideController(_anim.runtimeAnimatorController);

        _anim.runtimeAnimatorController = _overrideController;

        _refinementManager = RefinementManager.Instance;
        _refinementManager.OnRefinementChanged += UpdateWeaponMotion;
        UpdateWeaponMotion();
    }

    /// <summary>재련 이벤트 구독을 해제하고 전용 컨트롤러와 싱글톤 참조를 정리한다.</summary>
    protected override void OnDestroy()
    {
        if (_refinementManager != null)
        {
            _refinementManager.OnRefinementChanged -= UpdateWeaponMotion;
        }
        if (_overrideController != null)
        {
            Destroy(_overrideController);
        }
        base.OnDestroy();
    }

    /// <summary>구독한 재련 매니저의 현재 구간에 맞춰 무기 모션을 교체한다.</summary>
    private void UpdateWeaponMotion()
    {
        WeaponMotion motion = _refinementManager.GetCurrentWeaponMotion();

        if (motion == null || _currentMotion == motion)
        {
            return;
        }

        _currentMotion = motion;

        _overrideController["Player_Idle"] = motion.Idle;
        _overrideController["Player_Attack1"] = motion.Attack1;
        _overrideController["Player_Attack2"] = motion.Attack2;
        _overrideController["Player_Attack3"] = motion.Attack3;
        _overrideController["Player_Attack4"] = motion.Attack4;
        _overrideController["Player_Skill_Attack"] = motion.SkillAttack;
        _overrideController["Player_BuffMotion"] = motion.BuffMotion;
    }

    /// <summary>
    /// 클릭마다 네 가지 기본 공격을 순환하며 검기를 한 번 발사한다.
    /// </summary>
    public void PlayAttack(RectTransform target, bool isCritical, double damage)
    {
        _anim.Play(_attackHashes[_nextAttackIndex], 0, 0f);
        _nextAttackIndex = (_nextAttackIndex + 1) % _attackHashes.Length;
        LaunchBasicAttackSlash(target, isCritical, damage);
    }

    /// <summary>축복이 활성화되면 검을 들어 올리는 모션을 재생한다.</summary>
    public void PlayBuffAnimation()
    {
        _anim.Play(_buffHash, 0, 0f);
    }

    /// <summary>
    /// 스킬 모션 실행
    /// </summary>
    public void PlaySkillAnimation()
    {
        _anim.Play(_playerSkillAttackHash, 0, 0f);
    }

    /// <summary>
    /// 플레이어의 칼 휘두름 위치에서 몬스터 몸통 방향으로 검기를 날린다.
    /// </summary>
    private void LaunchBasicAttackSlash(RectTransform target, bool isCritical, double damage)
    {
        BasicAttackSlash slash = PoolManager.Instance.Get<BasicAttackSlash>();
        slash.Launch(target, isCritical, damage);
    }
}
