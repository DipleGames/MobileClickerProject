using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class Monster : MonoBehaviour
{
    public MonsterData currentMonsterData;
    private readonly MonsterCurses _curses = new(); // 현재 전투 대상이 보유한 저주다.

    [SerializeField] private AnimatorOverrideController _monsterAOC;
    [SerializeField] private int _monsterID;
    [SerializeField] private double _monsterHP; // 스테이지 성장과 보스 배율이 반영된 최대 체력이다.
    [FormerlySerializedAs("_currentmonsterHP")]
    [SerializeField] private double _currentMonsterHP; // 피해를 차감한 현재 체력이다.
    [SerializeField] private bool _isDie;
    [SerializeField] private Animator _anim;

    [Header("Hit Flash Settings")]
    [SerializeField, Range(0f, 1f)] private float _hitFlashAmount = 0.85f;
    [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.06f;

    private MonsterPresentation _presentation; // 현재 몬스터의 표시와 애니메이션을 관리한다.
    public delegate void DefeatHandler(float delay, System.Action<Monster> nextTargetEffect);
    public event System.Action<double, double> HealthChanged; // 생존 중인 대상의 현재 체력과 최대 체력을 알린다.
    public event DefeatHandler Defeated; // 연출 대기 시간과 다음 적에게 전달할 효과를 알린다.
    public Vector3 GroundPoint => _presentation.GroundPoint;
    private IMonsterDefense _defense; // 현재 적의 적중 차단과 피해 보정, 보호막
    public bool IsFrozen => _curses.IsFrozen;

    /// <summary>씬에 저장된 표시 설정과 참조를 전달해 몬스터 표현을 준비한다.</summary>
    private void Awake()
    {
        _presentation = new MonsterPresentation(GetComponent<Image>(), _anim, _hitFlashAmount, _hitFlashDuration);
    }

    /// <summary>장면이 끝날 때 남은 피격 트윈과 머티리얼을 정리한다.</summary>
    private void OnDestroy()
    {
        _presentation?.Dispose();
    }

    public double CurrentMonsterHP
    {
        get => _currentMonsterHP;
        set => SetHealth(value, 0f);
    }

    public bool IsDie
    {
        get => _isDie;
        set => SetDeathState(value, 0f);
    }

    /// <summary>생존 중에는 현재 체력을 알리고 체력이 소진되면 처치만 알린다.</summary>
    private void SetHealth(double value, float defeatDelay)
    {
        _currentMonsterHP = System.Math.Max(0d, value);
        if (_currentMonsterHP <= 0d)
        {
            SetDeathState(true, defeatDelay);
            return;
        }
        HealthChanged?.Invoke(_currentMonsterHP, _monsterHP);
    }

    /// <summary>처치 시 방어 효과와 저주를 정리한 뒤 다음 대상에 전달할 효과를 한 번만 알린다.</summary>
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

        AudioManager.Instance?.PlaySoundEffect(currentMonsterData.isBoss ? SoundEffectId.BossDefeat : SoundEffectId.MonsterDefeat);
        if (currentMonsterData.isBoss)
        {
            ArtifactProgressTracker.Instance.AddBossKillCount();
        }

        _defense = null;
        var effect = _curses.CaptureDefeatEffect();
        ClearCurses();
        Defeated?.Invoke(delay, effect);
    }

    /// <summary>처치 보상이나 후속 저주를 발동하지 않고 입구에 남은 전투 대상을 비운다.</summary>
    public void DeactivateTarget(Image portrait)
    {
        _isDie = true;
        _defense = null;
        currentMonsterData = null;
        ClearCurses();
        _presentation.Hide(portrait);
    }

    /// <summary>이전 적의 저주를 지우고 새 대상의 전투 데이터, 후경과 방어 효과를 연결한다.</summary>
    public void InitializeMonster(MonsterData monsterData, MonsterBackdrop? backdrop = null, IMonsterDefense defense = null)
    {
        ClearCurses();
        _defense = defense;
        currentMonsterData = monsterData;
        _monsterAOC = monsterData.monsterAOC;
        _monsterID = monsterData.monsterID;
        _monsterHP = monsterData.monsterHP;
        _isDie = monsterData.isDie;
        _presentation.Show(_monsterAOC, backdrop);
        CurrentMonsterHP = _monsterHP;
        ViewContainer.Instance.monsterView.UpdateMonsterHP(_currentMonsterHP, _monsterHP);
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
    public double Heal(double amount)
    {
        if (IsDie || amount <= 0d || _currentMonsterHP >= _monsterHP)
        {
            return 0d;
        }

        double before = _currentMonsterHP;
        SetHealth(System.Math.Min(_monsterHP, before + amount), 0f);
        ViewContainer.Instance.monsterView.UpdateMonsterHP(_currentMonsterHP, _monsterHP);
        return _currentMonsterHP - before;
    }

    /// <summary>정화와 전투 전환 시 저주 카운터와 피격 머티리얼을 함께 복원한다.</summary>
    public void ClearCurses()
    {
        _curses.Clear();
        _presentation.RefreshCurses(_curses);
    }

    /// <summary>저주 면역 중에는 새 상태 이상을 받지 않는다.</summary>
    public void ApplyCurse(CurseEffect effect, double damage)
    {
        if (IsDie || _defense?.IsCurseImmune == true)
        {
            return;
        }

        _curses.Apply(effect, damage);
        _presentation.RefreshCurses(_curses);
    }

    /// <summary>저주 지속 피해에 스킬 저항을 반영하고 만료된 저주 표시를 지운다.</summary>
    private void Update()
    {
        if (IsDie)
        {
            return;
        }
        double damage = _curses.Tick();
        _presentation.RefreshCurses(_curses);
        if (damage > 0d)
        {
            TakeDamage(_defense?.GetDamage(damage, DamageSource.Curse) ?? damage, DamageType.Skill);
        }
    }

    /// <summary>막힌 공격은 저주 횟수를 소모하지 않는다. 유효한 직격과 추가 피해는 출처별로 계산한다.</summary>
    public void ApplyDamage(double damage, DamageType damageType, float defeatDelay = 0f,
        DamageSource source = DamageSource.HeroSkill)
    {
        if (IsDie || _defense?.TryBlock(source, damage) == true)
        {
            return;
        }

        double bonus = _curses.HandleHit(this);
        _presentation.RefreshCurses(_curses);
        if (_defense != null)
        {
            damage = _defense.GetDamage(damage, source);
            if (bonus > 0d)
            {
                bonus = _defense.GetDamage(bonus, DamageSource.Curse);
            }
        }
        if (bonus > 0d)
        {
            ViewContainer.Instance.gameView.ShowDamageText(bonus, DamageType.Skill);
        }
        TakeDamage(damage, damageType, bonus, defeatDelay);
    }

    /// <summary>직격과 저주 피해를 합산해 보호막과 체력 순서로 차감하고 같은 적에게만 피격을 표시한다.</summary>
    private void TakeDamage(double damage, DamageType damageType, double bonus = 0d, float defeatDelay = 0f)
    {
        ViewContainer.Instance.gameView.ShowDamageText(damage, damageType);
        MonsterData damagedMonster = currentMonsterData;
        double remaining = damage + bonus;
        if (_defense != null)
        {
            remaining = _defense.AbsorbDamage(remaining);
        }
        if (remaining > 0d)
        {
            SetHealth(_currentMonsterHP - remaining, defeatDelay);
        }
        if (currentMonsterData == damagedMonster)
        {
            _presentation.PlayHitReaction(currentMonsterData.isBoss);
            ViewContainer.Instance.monsterView.UpdateMonsterHP(_currentMonsterHP, _monsterHP);
        }
    }
}
