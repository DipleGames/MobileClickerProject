using UnityEngine;

public enum SelenePattern
{
    Shield,
    Lightning,
    Gaze
}

/// <summary>세레네의 시전 순서와 적중 시각을 결정하고 이번 전투에 걸린 효과를 정리한다.</summary>
public sealed class SelenePatterns
{
    private static readonly SelenePattern[] _order = // 반복 시전 순서
    {
        SelenePattern.Shield,
        SelenePattern.Lightning,
        SelenePattern.Gaze
    };

    private const float FirstImpact = 3f; // 전투 시작부터 첫 적중까지
    private const float Interval = 4.5f; // 적중 간격
    private const float Windup = 1.1f; // 적중 전 준비 시간
    private const float Hold = 0.12f; // 적중 자세 유지 시간
    private const float Recovery = 0.55f; // 적중부터 자세 복귀까지
    private const float StunDuration = 1.5f; // 낙뢰 기절 시간
    private const float WeaknessDuration = 5f; // 시선에 의한 공격력 감소 시간
    private const int AttackReductionPercent = 30; // 용사 공격력 감소율(%)

    private readonly SeleneShield _shield; // 세레네의 보호막
    private readonly Player _player; // 기절 대상
    private readonly PlayerStats _stats; // 용사 전투 스탯
    private readonly SelenePatternView _view; // 패턴 효과 표시

    private int _patternIndex; // 현재 시전 순서
    private float _impactTime = FirstImpact; // 현재 패턴이 적중할 보스 전투 시각
    private float _stunLeft; // 기절 잔여 시간
    private float _weaknessLeft; // 약화 잔여 시간

    public bool HasHit { get; private set; } // 적중 전 눈을 감는 동작과 적중 후 눈빛을 구분한다.
    public SelenePattern Current => _order[_patternIndex];
    public float Pose { get; private set; } // 0은 대기 자세, 1은 시전 정점

    /// <summary>이번 세레네의 보호막과 용사를 연결하고 보호막 잔량 표시를 구독한다.</summary>
    public SelenePatterns(SeleneShield shield, Player player, PlayerStats stats, SelenePatternView view)
    {
        _shield = shield;
        _player = player;
        _stats = stats;
        _view = view;
        _shield.RatioChanged += _view.UpdateShield;
    }

    /// <summary>용사 상태는 게임 시간으로 갱신하고 보스 행동 시간에 맞춰 시전 준비와 적중을 구분한다.</summary>
    public void UpdatePatterns(float elapsed, float playerDelta)
    {
        UpdatePenalties(playerDelta);

        if (elapsed >= _impactTime + Recovery)
        {
            _patternIndex = (_patternIndex + 1) % _order.Length;
            _impactTime += Interval;
            HasHit = false;
        }

        if (elapsed < _impactTime)
        {
            float windupStart = _impactTime - Windup;
            Pose = Mathf.SmoothStep(0f, 1f, (elapsed - windupStart) / Windup);
            return;
        }

        if (!HasHit)
        {
            HasHit = true;
            ApplyPattern();
        }

        float recoveryStart = _impactTime + Hold;
        Pose = Mathf.SmoothStep(1f, 0f, (elapsed - recoveryStart) / (Recovery - Hold));
    }

    /// <summary>보호막, 낙뢰 또는 시선에 의한 약화와 해당 연출을 함께 적용한다.</summary>
    private void ApplyPattern()
    {
        switch (Current)
        {
            case SelenePattern.Shield:
                _shield.Refill();
                break;
            case SelenePattern.Lightning:
                _player.SetStunned(true);
                _stunLeft = StunDuration;
                _view.PlayLightning();
                break;
            case SelenePattern.Gaze:
                _stats.SetAttackPenalty(AttackReductionPercent / 100d);
                _weaknessLeft = WeaknessDuration;
                _view.PlayGaze();
                break;
        }
    }

    /// <summary>기절과 약화가 만료되면 해당 효과와 머리 위 표시를 함께 해제한다.</summary>
    private void UpdatePenalties(float deltaTime)
    {
        if (_stunLeft > 0f)
        {
            _stunLeft = Mathf.Max(0f, _stunLeft - deltaTime);
            if (_stunLeft > 0f)
            {
                _view.UpdateStunStars(StunDuration - _stunLeft);
            }
            else
            {
                _player.SetStunned(false);
                _view.HideStun();
            }
        }

        if (_weaknessLeft > 0f)
        {
            _weaknessLeft = Mathf.Max(0f, _weaknessLeft - deltaTime);
            if (_weaknessLeft == 0f)
            {
                _stats.SetAttackPenalty(0d);
                _view.HideWeakness();
            }
        }
    }

    /// <summary>전투가 끝나면 남은 시간과 관계없이 용사 상태를 복원하고 보호막 구독을 해제한다.</summary>
    public void Clear()
    {
        _shield.RatioChanged -= _view.UpdateShield;
        if (_player != null && _stunLeft > 0f)
        {
            _player.SetStunned(false);
        }
        if (_weaknessLeft > 0f)
        {
            _stats.SetAttackPenalty(0d);
        }
        if (_view != null)
        {
            _view.Hide();
        }
    }
}
