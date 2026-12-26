using UnityEngine;
using DG.Tweening;

public class ScreenShakeManager : SingleTon<ScreenShakeManager>
{
    [Header("Shake Targets")]
    [SerializeField] private RectTransform _battleShakeRoot;
    [SerializeField] private RectTransform _backgroundShakeRoot;
    [SerializeField] private RectTransform _groundShakeRoot;

    [Header("Shake Settings")]
    [SerializeField] private float _strength = 12f;
    [SerializeField] private float _duration = 0.15f;
    [SerializeField] private int _vibrato = 4;
    [SerializeField] private float _randomness = 45f;

    [Header("Shake Multiplier")]
    [SerializeField, Range(0f, 1f)]
    private float _backgroundMultiplier = 0.3f;

    [SerializeField, Range(0f, 1f)]
    private float _groundMultiplier = 0.3f;

    private Tween _shakeTween;

    private Vector3 _battleOrigin;
    private Vector3 _backgroundOrigin;
    private Vector3 _groundOrigin;

    /// <summary>스킬이 적중했을 때 설정한 비율로 기존 전투 흔들림을 적용한다.</summary>
    public void ShakeSkill(float scale)
    {
        if (scale > 0f)
        {
            Shake(_strength * Mathf.Clamp01(scale), _duration);
        }
    }

    [ContextMenu("Test Shake")]
    public void Shake()
    {
        Shake(_strength, _duration);
    }

    /// <summary>고정 대상과 지면의 상대 위치가 변하지 않도록 해당 전투에서는 화면 흔들림을 생략한다.</summary>
    public void Shake(float strength, float duration)
    {
        if (_battleShakeRoot == null || strength <= 0f || duration <= 0f ||
            StageManager.Instance?.CurrentMonster?.currentMonsterData?.IsStationary == true)
        {
            return;
        }

        // 기존 흔들림 종료
        StopShake();

        // 현재 배치 기준으로 원래 위치 저장
        CacheOriginPositions();

        _shakeTween = _battleShakeRoot.DOShakePosition(
            duration: duration,
            strength: new Vector3(strength, strength, 0f),
            vibrato: _vibrato,
            randomness: _randomness,
            fadeOut: true
        )
        .SetUpdate(true)
        .OnUpdate(UpdateBackgroundShake)
        .OnComplete(() =>
        {
            ResetPositions();
            _shakeTween = null;
        });
    }

    private void CacheOriginPositions()
    {
        _battleOrigin = _battleShakeRoot.localPosition;

        if (_backgroundShakeRoot != null)
            _backgroundOrigin = _backgroundShakeRoot.localPosition;

        if (_groundShakeRoot != null)
            _groundOrigin = _groundShakeRoot.localPosition;
    }

    private void UpdateBackgroundShake()
    {
        Vector3 offset =
            _battleShakeRoot.localPosition - _battleOrigin;

        if (_backgroundShakeRoot != null)
        {
            _backgroundShakeRoot.localPosition =
                _backgroundOrigin + offset * _backgroundMultiplier;
        }

        if (_groundShakeRoot != null)
        {
            _groundShakeRoot.localPosition =
                _groundOrigin + offset * _groundMultiplier;
        }
    }

    public void StopShake()
    {
        if (_shakeTween == null)
            return;

        _shakeTween.Kill();
        _shakeTween = null;

        ResetPositions();
    }

    private void ResetPositions()
    {
        if (_battleShakeRoot != null)
            _battleShakeRoot.localPosition = _battleOrigin;

        if (_backgroundShakeRoot != null)
            _backgroundShakeRoot.localPosition = _backgroundOrigin;

        if (_groundShakeRoot != null)
            _groundShakeRoot.localPosition = _groundOrigin;
    }

    private void OnDisable()
    {
        StopShake();
    }
}