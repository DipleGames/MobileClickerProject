using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>후경에 표시할 이미지와 애니메이터, 조준 위치를 묶는다.</summary>
public readonly struct MonsterBackdrop
{
    public readonly Animator Motion; // 후광의 대기 및 피격 동작이다.
    public readonly Image Portrait; // 몬스터의 피격과 저주 머티리얼을 공유한다.
    public readonly Vector3 TargetPoint; // 월드 좌표계의 공격 기준점이다.

    /// <summary>이번 전투의 후경과 공격 기준점을 연결한다.</summary>
    public MonsterBackdrop(Animator motion, Image portrait, Vector3 targetPoint)
    {
        Motion = motion;
        Portrait = portrait;
        TargetPoint = targetPoint;
    }
}

/// <summary>몬스터의 표시 위치, 피격 트윈, 애니메이션, 저주 색상을 관리한다.</summary>
public sealed class MonsterPresentation
{
    private readonly RectTransform _rect; // 공격과 이펙트의 기준 사각형이다.
    private readonly Image _image; // 일반 몬스터를 표시할 이미지다.
    private readonly Animator _anim; // 일반 몬스터의 애니메이터다.
    private readonly float _hitFlashAmount; // 일반 피격의 최대 섬광 세기다.
    private readonly float _hitFlashDuration; // 피격 섬광을 지울 시간이다.
    private Vector2 _restPosition; // 피격 밀림이 끝난 후 돌아갈 위치다.
    private readonly Vector3 _restScale; // 피격 전 크기다.
    private readonly Color _restColor; // 피격 전 색상이다.
    private Sequence _hitReaction; // 피격 밀림을 재생하는 트윈이다.
    private Sequence _hitFlash; // 피격 섬광을 재생하는 트윈이다.
    private Sequence _hitScale; // 피격 시 크기 변화를 재생하는 트윈이다.
    private Animator _activeAnimator; // 일반 몬스터 또는 계층 보스의 후광 애니메이터다.
    private readonly Vector2 _normalPosition; // 계층 전투에서 돌아왔을 때 복원할 일반 몬스터 위치다.
    private readonly Material _hitMaterial; // 이 몬스터만 사용하는 피격 머티리얼이다.
    private float _nextHitAnimationTime; // 연타 시 다음 피격 모션을 허용할 시각이다.
    private int _visibleCurses; // 마지막으로 머티리얼에 반영한 저주 조합이다.
    private float _speedBeforeFreeze; // 빙결 직전 애니메이션 속도다.
    private bool _frozen; // 빙결 중 일반 피격 모션을 막는다.
    private static readonly int _curseHash = Shader.PropertyToID("_Curse"); // 맹독, 출혈, 낙인, 감전 표시량이다.
    private static readonly int _sealHash = Shader.PropertyToID("_Seal"); // 빙결, 죽음의 저주 및 전체 활성 표시다.

    private static readonly int _hitHash = Animator.StringToHash("Hit"); // 피격 상태의 해시다.
    private static readonly int _flashHash = Shader.PropertyToID("_FlashAmount"); // 피격 섬광의 세기다.

    /// <summary>피격 밀림을 제외한 몸통의 가로 중심과 전투 패널 상단의 지면선을 결합한다.</summary>
    public Vector3 GroundPoint
    {
        get
        {
            RectTransform arena = (RectTransform)_rect.parent;
            Vector3 center = _rect.localPosition + (Vector3)_rect.rect.center;
            center.x += _restPosition.x - _rect.anchoredPosition.x;
            center.y = arena.rect.yMax;
            return arena.TransformPoint(center);
        }
    }

    /// <summary>인스펙터에 연결한 표시 참조와 원래 위치를 기억하고 전용 머티리얼을 만든다.</summary>
    public MonsterPresentation(Image image, Animator animator, float flashAmount, float flashDuration)
    {
        _image = image;
        _rect = image.rectTransform;
        _anim = animator;
        _hitFlashAmount = flashAmount;
        _hitFlashDuration = flashDuration;
        _normalPosition = _rect.anchoredPosition;
        _restPosition = _normalPosition;
        _activeAnimator = _anim;
        _restScale = _rect.localScale;
        _restColor = _image.color;

        if (_image.material.HasProperty(_flashHash))
        {
            _hitMaterial = new Material(_image.material);
            _image.material = _hitMaterial;
            _hitMaterial.SetFloat(_flashHash, 0f);
        }
        else
        {
            Debug.LogWarning("Monster에 UIHitFlash Material이 연결되지 않았습니다.", image);
        }
    }

    /// <summary>처치한 적의 종류에 따라 일반 또는 보스 처치음을 재생한다.</summary>
    public void PlayDefeatSound(bool isBoss)
    {
        AudioManager.Instance?.PlaySoundEffect(isBoss ? SoundEffectId.BossDefeat : SoundEffectId.MonsterDefeat);
    }

    /// <summary>이전 적의 표시와 피격을 끊고 후경에 같은 머티리얼을 연결한다.</summary>
    public void Hide(Image portrait)
    {
        ResetHitReaction();
        _anim.enabled = false;
        _image.enabled = false;
        portrait.material = _hitMaterial;
    }

    /// <summary>일반 몬스터를 복원하거나 별도 후경의 조준점에 공격 판정을 배치한다.</summary>
    public void Show(AnimatorOverrideController controller, MonsterBackdrop? backdrop)
    {
        _restPosition = _normalPosition;
        ResetHitReaction();
        _image.enabled = !backdrop.HasValue;
        _anim.enabled = !backdrop.HasValue;
        _activeAnimator = _anim;
        if (backdrop is MonsterBackdrop background)
        {
            background.Portrait.material = _hitMaterial;
            _activeAnimator = background.Motion;
            _rect.position += background.TargetPoint - _rect.TransformPoint(_rect.rect.center);
            _restPosition = _rect.anchoredPosition;
        }

        _activeAnimator.runtimeAnimatorController = controller;
        _activeAnimator.ResetTrigger("IsHit");
        _activeAnimator.Play("Idle", 0, 0f);
        _activeAnimator.Update(0f);
    }

    /// <summary>일반 몬스터와 계층 보스의 저주 색상, 낙인 높이와 빙결 시 애니메이션 속도를 갱신한다.</summary>
    public void RefreshCurses(MonsterCurses curses)
    {
        if (_visibleCurses == curses.ActiveMask)
        {
            return;
        }
        _visibleCurses = curses.ActiveMask;
        bool frozen = curses.IsFrozen;
        if (frozen != _frozen)
        {
            _frozen = frozen;
            if (frozen)
            {
                _speedBeforeFreeze = _activeAnimator.speed;
                _activeAnimator.speed = 0f;
                _hitReaction?.Kill();
                _rect.anchoredPosition = _restPosition;
            }
            else
            {
                _activeAnimator.speed = _speedBeforeFreeze;
            }
        }

        if (_hitMaterial != null)
        {
            _hitMaterial.SetVector(_curseHash, new Vector4(
                curses.IsActive(CurseKind.Poison) ? 1f : 0f,
                curses.IsActive(CurseKind.Bleed) ? 1f : 0f,
                curses.IsActive(CurseKind.Mark) ? 1f : 0f,
                curses.IsActive(CurseKind.Shock) ? 1f : 0f));
            _hitMaterial.SetVector(_sealHash, new Vector4(
                frozen ? 1f : 0f, curses.IsActive(CurseKind.Death) ? 1f : 0f,
                _visibleCurses != 0 ? 1f : 0f, curses.MarkOffsetY / Mathf.Max(1f, _rect.rect.height)));
        }
    }

    /// <summary>계층 보스는 후광과 약한 섬광으로 반응하고 일반 몬스터는 빙결 중이 아닐 때만 밀려난다.</summary>
    public void PlayHitReaction(bool isBoss)
    {
        if (!_activeAnimator.isActiveAndEnabled)
        {
            return;
        }

        // 피격 애니메이션
        if (!_frozen && Time.time >= _nextHitAnimationTime)
        {
            _activeAnimator.Play(_hitHash, 0, 0f);
            _nextHitAnimationTime = Time.time + 0.12f;
        }

        // 피격 밀림
        if (_image.enabled && !_frozen && (_hitReaction == null || !_hitReaction.IsActive()))
        {
            float distance = isBoss ? 12f : 24f;

            _hitReaction = DOTween.Sequence().SetLink(_image.gameObject);
            _hitReaction.Append(_rect.DOAnchorPosX(_restPosition.x + distance, 0.045f).SetEase(Ease.OutQuad));
            _hitReaction.Append(_rect.DOAnchorPosX(_restPosition.x, 0.14f).SetEase(Ease.OutCubic));
            _hitReaction.OnKill(() => _hitReaction = null);
        }

        // 흰색 피격 플래시
        if (_hitMaterial != null)
        {
            _hitFlash?.Kill();

            _hitMaterial.SetFloat(_flashHash, _image.enabled ? _hitFlashAmount : 0.16f);

            _hitFlash = DOTween.Sequence().SetLink(_image.gameObject);
            _hitFlash.Append(_hitMaterial.DOFloat(0f, "_FlashAmount", _hitFlashDuration).SetEase(Ease.OutQuad));
            _hitFlash.OnKill(() => _hitFlash = null);
        }

        if (!_image.enabled)
        {
            return;
        }

        // 피격 크기 변화
        _hitScale?.Kill();

        float scaleMultiplier = isBoss ? 1.025f : 1.04f;

        _hitScale = DOTween.Sequence().SetLink(_image.gameObject);
        _hitScale.Append(_rect.DOScale(_restScale * scaleMultiplier, 0.03f).SetEase(Ease.OutQuad));
        _hitScale.Append(_rect.DOScale(_restScale, 0.09f).SetEase(Ease.OutCubic));
        _hitScale.OnKill(() => _hitScale = null);
    }

    /// <summary>남은 트윈과 섬광을 지우고 기본 위치와 크기를 복원한다.</summary>
    private void ResetHitReaction()
    {
        _hitReaction?.Kill();
        _hitFlash?.Kill();
        _hitScale?.Kill();

        _rect.anchoredPosition = _restPosition;
        _rect.localScale = _restScale;
        _image.color = _restColor;

        if (_hitMaterial != null)
        {
            _hitMaterial.SetFloat(_flashHash, 0f);
        }

        _nextHitAnimationTime = 0f;
    }

    /// <summary>표시 대상이 파괴되면 진행 중인 트윈과 전용 머티리얼을 해제한다.</summary>
    public void Dispose()
    {
        _hitReaction?.Kill();
        _hitFlash?.Kill();
        _hitScale?.Kill();

        if (_hitMaterial != null)
        {
            Object.Destroy(_hitMaterial);
        }
    }
}
