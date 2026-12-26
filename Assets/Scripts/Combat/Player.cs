using BreakInfinity;
using System.Collections.Generic;
using UnityEngine;

public class Player : SingleTon<Player>
{
    [SerializeField] private Animator _anim;
    [SerializeField] private GameObject _slash;
    private AnimatorOverrideController _overrideController; // 무기 모션 교체용 컨트롤러
    private readonly List<KeyValuePair<AnimationClip, AnimationClip>> _clips = new(); // 한 번에 교체할 기본 클립과 무기 모션의 대응표다.
    private int _weaponIndex = -1; // 애니메이터에 반영된 무기 번호다.
    private ResourceRequest _pendingMotion; // 재련으로 변경될 모션의 비동기 로딩 요청이다.
    private int _pendingIndex = -1; // 같은 외형에 대한 중복 요청을 방지한다.
    private RefinementManager _refinementManager; // 무기 모션 변경 이벤트를 구독한 재련 매니저다.
    public Spirit spirit;
    public bool IsStunned { get; private set; } // 기절 중 새 공격과 스킬 입력을 막는다.

    /// <summary>기절이 시작되면 공격 자세를 거두고 입력 가능 상태를 전환한다.</summary>
    public void SetStunned(bool stunned)
    {
        IsStunned = stunned;
        if (stunned)
        {
            _anim.Play("Player_Idle", 0, 0f);
        }
    }

    private static readonly int[] _attackHashes = // 클릭 순서대로 재생하는 기본 공격 상태다.
    {
        Animator.StringToHash("Player_Attack1"),
        Animator.StringToHash("Player_Attack2"),
        Animator.StringToHash("Player_Attack3"),
        Animator.StringToHash("Player_Attack4")
    };
    private static readonly int _buffHash = Animator.StringToHash("Player_BuffMotion"); // 축복과 저주에 사용하는 검을 들어 올리는 자세다.
    private static readonly int _playerSkillAttackHash = Animator.StringToHash("Player_Skill_Attack");

    private int _nextAttackIndex; // 다음 클릭에서 재생할 공격 순서다.

    /// <summary>용사 전용 컨트롤러의 원본 클립 목록을 확보하고 이번 씬의 재련 변경을 구독한다.</summary>
    private void Start()
    {
        _overrideController = new AnimatorOverrideController(_anim.runtimeAnimatorController);
        _overrideController.GetOverrides(_clips);

        _anim.runtimeAnimatorController = _overrideController;

        _refinementManager = RefinementManager.Instance;
        _refinementManager.OnRefinementChanged += UpdateWeaponMotion;
        UpdateWeaponMotion();
    }

    /// <summary>재련 이벤트와 미완료 모션 요청을 해제하고 전용 컨트롤러를 정리한다.</summary>
    protected override void OnDestroy()
    {
        ReleaseMotionRequest();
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

    /// <summary>저장 복원 후 최초 무기만 즉시 연결하고 재련 중에는 바뀐 무기만 미리 읽는다.</summary>
    private void UpdateWeaponMotion()
    {
        int index = _refinementManager.WeaponIndex;
        if (!_refinementManager.IsInitialized || index == _pendingIndex)
        {
            return;
        }
        ReleaseMotionRequest();
        if (_weaponIndex == index)
        {
            return;
        }
        string path = WeaponMotion.GetPath(index);
        if (_weaponIndex < 0)
        {
            ApplyWeaponMotion(index, Resources.Load<WeaponMotion>(path));
            return;
        }
        _pendingIndex = index;
        _pendingMotion = Resources.LoadAsync<WeaponMotion>(path);
        _pendingMotion.completed += HandleMotionLoaded;
    }

    /// <summary>자동 재련 도중 이전 요청이 늦게 끝나도 최신 무기만 반영한다.</summary>
    private void HandleMotionLoaded(AsyncOperation operation)
    {
        if (_pendingMotion != operation)
        {
            return;
        }
        int index = _pendingIndex;
        var motion = _pendingMotion.asset as WeaponMotion;
        ReleaseMotionRequest();
        ApplyWeaponMotion(index, motion);
    }

    /// <summary>이전 요청이 교체된 무기나 종료된 씬에 모션을 적용하지 못하게 한다.</summary>
    private void ReleaseMotionRequest()
    {
        if (_pendingMotion != null)
        {
            _pendingMotion.completed -= HandleMotionLoaded;
            _pendingMotion = null;
            _pendingIndex = -1;
        }
    }

    /// <summary>기존 상태의 클립을 한 번에 교체하고 사용이 끝난 무기 모션을 정리 대상으로 보낸다.</summary>
    private void ApplyWeaponMotion(int index, WeaponMotion motion)
    {
        if (motion == null)
        {
            Debug.LogError($"무기 모션을 찾을 수 없습니다. Resources/{WeaponMotion.GetPath(index)}", this);
            return;
        }
        bool replaced = _weaponIndex >= 0;
        _weaponIndex = index;
        for (int i = 0; i < _clips.Count; i++)
        {
            AnimationClip original = _clips[i].Key;
            _clips[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, motion.GetClip(original.name));
        }
        _overrideController.ApplyOverrides(_clips);
        if (replaced)
        {
            GameManager.Instance.RequestAssetCleanup();
        }
    }

    /// <summary>
    /// 클릭마다 네 가지 기본 공격을 순환하며 검기를 발사하고 마력 주입 중에는 공명을 요청한다.
    /// </summary>
    public void PlayAttack(RectTransform target, bool isCritical, BigDouble damage)
    {
        _anim.Play(_attackHashes[_nextAttackIndex], 0, 0f);
        _nextAttackIndex = (_nextAttackIndex + 1) % _attackHashes.Length;
        LaunchBasicAttackSlash(target, isCritical, damage);
        spirit.HandlePlayerAttack();
    }

    /// <summary>축복 활성화 또는 저주 시전 시 현재 무기의 검을 들어 올리는 동작을 재생한다.</summary>
    public void PlayBuffAnimation()
    {
        _anim.Play(_buffHash, 0, 0f);
    }

    /// <summary>
    /// 공격 스킬 시전 시 현재 무기로 공격하는 동작을 재생한다.
    /// </summary>
    public void PlaySkillAnimation()
    {
        _anim.Play(_playerSkillAttackHash, 0, 0f);
    }

    /// <summary>
    /// 플레이어의 칼 휘두름 위치에서 몬스터 몸통 방향으로 검기를 날린다.
    /// </summary>
    private void LaunchBasicAttackSlash(RectTransform target, bool isCritical, BigDouble damage)
    {
        BasicAttackSlash slash = PoolManager.Instance.Get<BasicAttackSlash>();
        slash.Launch(target, isCritical, damage);
    }
}
