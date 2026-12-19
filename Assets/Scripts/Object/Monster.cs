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
    private IDamageAbsorber _damageAbsorber; // 현재 대상에만 선택적으로 연결하는 피해 흡수 동작이다.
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

    /// <summary>처치 시 피해 흡수 연결과 저주를 정리한 뒤 다음 대상에 전달할 효과를 한 번만 알린다.</summary>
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

        _damageAbsorber = null;
        var effect = _curses.CaptureDefeatEffect();
        _curses.Clear();
        _presentation.RefreshCurses(_curses);
        Defeated?.Invoke(delay, effect);
    }

    /// <summary>계층 도전 대기 중에는 처치한 적의 표시를 숨긴다.</summary>
    public void HideDefeatedMonster()
    {
        _presentation.Hide();
    }

    /// <summary>이전 적의 저주를 지우고 새 대상의 전투 데이터, 후경과 선택적인 피해 흡수 동작을 연결한다.</summary>
    public void InitializeMonster(MonsterData monsterData, MonsterBackdrop? backdrop = null, IDamageAbsorber damageAbsorber = null)
    {
        _curses.Clear();
        _presentation.RefreshCurses(_curses);
        _damageAbsorber = damageAbsorber;
        currentMonsterData = monsterData;
        _monsterAOC = monsterData.monsterAOC;
        _monsterID = monsterData.monsterID;
        _monsterHP = monsterData.monsterHP;
        _isDie = monsterData.isDie;
        _presentation.Show(_monsterAOC, backdrop);
        CurrentMonsterHP = _monsterHP;
        ViewContainer.Instance.monsterView.UpdateMonsterHP(_currentMonsterHP, _monsterHP);
    }

    /// <summary>현재 대상의 저주 상태와 외형을 함께 갱신한다.</summary>
    public void ApplyCurse(CurseEffect effect, double damage)
    {
        _curses.Apply(effect, damage);
        _presentation.RefreshCurses(_curses);
    }

    /// <summary>살아 있는 적에게만 지속 피해를 정산하고 만료된 저주 표시를 지운다.</summary>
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
            TakeDamage(damage, DamageType.Skill);
        }
    }

    /// <summary>직격과 저주 추가 피해를 합산하고 처치한 경우에만 적중 연출 대기 시간을 반영한다.</summary>
    public void ApplyDamage(double damage, DamageType damageType, float defeatDelay = 0f)
    {
        if (IsDie)
        {
            return;
        }
        double bonus = _curses.HandleHit(this);
        _presentation.RefreshCurses(_curses);
        if (bonus > 0d)
        {
            ViewContainer.Instance.gameView.ShowDamageText(bonus, DamageType.Skill);
        }
        TakeDamage(damage, damageType, bonus, defeatDelay);
    }

    /// <summary>대상별 흡수 처리를 거친 피해만 차감하고 같은 대상에만 피격과 체력을 표시한다.</summary>
    private void TakeDamage(double damage, DamageType damageType, double bonus = 0d, float defeatDelay = 0f)
    {
        ViewContainer.Instance.gameView.ShowDamageText(damage, damageType);
        MonsterData damagedMonster = currentMonsterData;
        double remaining = damage + bonus;
        if (_damageAbsorber != null)
        {
            remaining = _damageAbsorber.AbsorbDamage(remaining);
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
