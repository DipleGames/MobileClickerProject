using BreakInfinity;
using UnityEngine;
using UnityEngine.UI;

public class Monster : MonoBehaviour
{
    public MonsterData currentMonsterData;
    internal MonsterCurses Curses { get; } = new(); // 현재 전투 대상이 보유한 저주다.

    [SerializeField] private AnimatorOverrideController _monsterAOC;
    [SerializeField] private int _monsterID;
    private BigDouble _monsterHP; // 스테이지 성장과 보스 배율이 반영된 최대 체력이다.
    private BigDouble _currentMonsterHP; // 피해를 차감한 현재 체력이다.
    [SerializeField] private bool _isDie;
    [SerializeField] private Animator _anim;

    [Header("Hit Flash Settings")]
    [SerializeField, Range(0f, 1f)] private float _hitFlashAmount = 0.85f;
    [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.06f;

    private MonsterPresentation _presentation; // 현재 몬스터의 표시와 애니메이션을 관리한다.
    public delegate void DefeatHandler(float delay, System.Action<Monster> nextTargetEffect);
    public event System.Action<BigDouble, BigDouble> HealthChanged; // 현재 체력과 최대 체력을 알린다.
    public event System.Action<DamageResult> DamageResolved; // 체력과 대상이 바뀌기 전 한 타의 판정 결과를 한 번 알린다.
    public event System.Action BossDefeated; // 일반 보스와 계층 보스의 처치를 전투 전환 전에 알린다.
    public event DefeatHandler Defeated; // 연출 대기 시간과 다음 적에게 전달할 효과를 알린다.
    public Vector3 GroundPoint => _presentation.GroundPoint;
    private IMonsterDefense _defense; // 현재 적의 적중 차단과 피해 보정, 보호막
    public bool IsFrozen => Curses.IsFrozen;
    public bool CanTakeDamage => currentMonsterData != null && !_isDie;

    /// <summary>씬의 표시 설정으로 몬스터 표현을 준비하고 활성 저주의 변경 알림을 연결한다.</summary>
    private void Awake()
    {
        _presentation = new MonsterPresentation(GetComponent<Image>(), _anim, _hitFlashAmount, _hitFlashDuration);
        Curses.ActiveChanged += _presentation.RefreshCurses;
    }

    /// <summary>저주 변경 구독을 해제하고 남은 피격 트윈과 머티리얼을 정리한다.</summary>
    private void OnDestroy()
    {
        if (_presentation != null)
        {
            Curses.ActiveChanged -= _presentation.RefreshCurses;
            _presentation.Dispose();
        }
    }

    /// <summary>피해 판정과 별개로 현재 대상의 연소 상태를 표시한다.</summary>
    internal void SetBurnVisual(Vector4 burn)
    {
        _presentation.SetBurnVisual(burn);
    }

    public BigDouble CurrentMonsterHP
    {
        get => _currentMonsterHP;
        set => SetHealth(value, 0f);
    }

    public bool IsDie
    {
        get => _isDie;
        set => SetDeathState(value, 0f);
    }

    /// <summary>체력을 갱신하고 0이 되면 다음 몬스터로 바뀌기 전에 마지막 체력까지 알린다.</summary>
    private void SetHealth(BigDouble value, float defeatDelay)
    {
        _currentMonsterHP = BigDouble.Max(0d, value);
        HealthChanged?.Invoke(_currentMonsterHP, _monsterHP);
        if (_currentMonsterHP <= 0d)
        {
            SetDeathState(true, defeatDelay);
        }
    }

    /// <summary>대상별 처치음을 재생하고 보스 처치를 알린 뒤 방어와 저주를 정리해 전달할 효과를 확정한다.</summary>
    private void SetDeathState(bool isDead, float delay)
    {
        if (_isDie == isDead)
        {
            return;
        }
        _isDie = isDead;
        if (!isDead)
        {
            return;
        }

        _presentation.PlayDefeatSound(currentMonsterData);
        if (currentMonsterData.isBoss)
        {
            BossDefeated?.Invoke();
        }

        _defense = null;
        var effect = Curses.CaptureDefeatEffect();
        ClearCurses();
        Defeated?.Invoke(delay, effect);
    }

    /// <summary>쓰러진 일반 적의 모습만 남긴다. 체력과 공격 대상은 기존 단계 전환에서 처리한다.</summary>
    internal void PlayDefeat()
    {
        if (_isDie && currentMonsterData != null && !currentMonsterData.IsStationary)
        {
            _presentation.PlayDefeat(currentMonsterData);
        }
    }

    /// <summary>처치와 후속 효과를 발생시키지 않고 공격과 지속 피해를 중단한다.</summary>
    public void StopCombat()
    {
        _isDie = true;
        _defense = null;
        ClearCurses();
    }

    /// <summary>입구로 돌아갈 때 남은 공격을 중단하고 전투 대상과 이전 모션 참조를 비운다.</summary>
    public void DeactivateTarget(Image portrait)
    {
        StopCombat();
        currentMonsterData = null;
        _monsterAOC = null;
        _presentation.Hide(portrait);
    }

    /// <summary>이전 저주를 지우고 새 적의 전투 데이터로 체형별 등장과 대기, 후경과 방어 효과를 연결한다.</summary>
    public void InitializeMonster(MonsterData monsterData, MonsterBackdrop? backdrop = null, IMonsterDefense defense = null)
    {
        ClearCurses();
        _defense = defense;
        currentMonsterData = monsterData;
        _monsterAOC = monsterData.monsterAOC;
        _monsterID = monsterData.monsterID;
        _monsterHP = monsterData.MaxHealth;
        _isDie = monsterData.isDie;
        _presentation.Show(monsterData, backdrop);
        CurrentMonsterHP = _monsterHP;
    }

    /// <summary>예약한 타격이 같은 전투 대상에 여전히 유효한지 확인한다.</summary>
    public bool IsCurrentTarget(MonsterData target)
    {
        return CanTakeDamage && currentMonsterData == target;
    }

    /// <summary>도전이 중단될 때 해당 전투에서 사용하던 방어 효과만 분리한다.</summary>
    public void RemoveDefense(IMonsterDefense defense)
    {
        if (_defense == defense)
        {
            _defense = null;
        }
    }

    /// <summary>살아 있는 적의 최대 체력까지만 회복하고 실제 회복량을 돌려준다.</summary>
    public BigDouble Heal(BigDouble amount)
    {
        if (IsDie || amount <= 0d || _currentMonsterHP >= _monsterHP)
        {
            return 0d;
        }

        BigDouble before = _currentMonsterHP;
        SetHealth(BigDouble.Min(_monsterHP, before + amount), 0f);
        return _currentMonsterHP - before;
    }

    /// <summary>정화와 전투 전환 시 활성 저주와 카운터를 지우고 표시는 변경 알림에 맡긴다.</summary>
    public void ClearCurses()
    {
        Curses.Clear();
    }

    /// <summary>살아 있는 전투 대상에만 저주를 적용하고 면역 중에는 무시한다.</summary>
    public void ApplyCurse(CurseEffect effect, BigDouble damage)
    {
        if (!CanTakeDamage || _defense?.IsCurseImmune == true)
        {
            return;
        }

        Curses.Apply(effect, damage);
    }

    /// <summary>저주 유무와 별개로 몬스터 자세와 섬광을 갱신하고 활성 저주의 지속 피해만 판정한다.</summary>
    private void Update()
    {
        _presentation.Tick(Time.deltaTime);
        if (!CanTakeDamage || Curses.ActiveMask == 0)
        {
            return;
        }

        BigDouble damage = Curses.Tick();
        if (damage > 0d)
        {
            ApplyDamage(DamageRequest.CreateCurseTick(damage));
        }
    }

    /// <summary>대상의 방어력과 패턴을 반영해 체력과 처치 이벤트를 처리하고 대상이 유지된 직격만 표시한다.</summary>
    public void ApplyDamage(in DamageRequest request)
    {
        if (!CanTakeDamage || !DamageResolver.TryResolve(request, _currentMonsterHP, Curses,
            currentMonsterData.DefensePercent, _defense, out DamageResult result))
        {
            return;
        }

        MonsterData target = currentMonsterData;
        _presentation.PlayImpactSound(target, result);
        DamageResolved?.Invoke(result);
        if (currentMonsterData != target || _isDie)
        {
            return;
        }

        if (result.HealthDamage > 0d)
        {
            SetHealth(result.RemainingHealth, request.DefeatDelay);
        }
        if (currentMonsterData == target && result.IsDirectHit)
        {
            _presentation.PlayHitReaction(target.IsStationary, result.Request);
        }
    }
}
