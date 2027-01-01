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

/// <summary>몬스터의 표시 위치, 체형별 동작, 처치 연출, 저주 색상을 관리한다.</summary>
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
    private readonly MonsterBodyMotion _body; // 공격 기준점과 분리된 일반 몬스터의 표시 동작이다.
    private float _flashPeak; // 이번 피격 섬광의 최대 밝기다.
    private double _flashStart; // 매 타격에서 트윈을 새로 만들지 않고 감쇠를 계산할 시작 시각이다.
    private const double _rapidDefeatInterval = 0.2; // 이 간격보다 빨리 처치하면 파편과 입자를 줄인다.
    private readonly RectTransform _defeatLayer; // 잔해의 메시 갱신을 HUD와 분리하는 하위 캔버스다.
    private readonly MonsterDefeatGraphic[] _defeats = new MonsterDefeatGraphic[2]; // 전투 진입 시 준비해 최근 두 적에게 재사용한다.
    private double _lastDefeatTime = double.NegativeInfinity; // 일시정지를 제외한 직전 처치 연출 시작 시각이다.
    private int _nextDefeat; // 다음에 쓸 처치 연출 슬롯이다.
    private bool _rapidEntrance; // 연속 처치 직후에는 다음 적의 등장 거리와 시간을 줄인다.
    private readonly Tween _reveal; // 새 적마다 재사용하는 CanvasRenderer 투명도 트윈이다.
    private Animator _activeAnimator; // 일반 몬스터 또는 계층 보스의 후광 애니메이터다.
    private readonly Vector2 _normalPosition; // 계층 전투에서 돌아왔을 때 복원할 일반 몬스터 위치다.
    private readonly Material _hitMaterial; // 이 몬스터만 사용하는 피격 머티리얼이다.
    private float _nextHitAnimationTime; // 연타 시 다음 피격 모션을 허용할 시각이다.
    private float _speedBeforeFreeze; // 빙결 직전 애니메이션 속도다.
    private bool _frozen; // 빙결 중 일반 피격 모션을 막는다.
    private Sprite _burnSprite; // 연소 표시 영역을 마지막으로 전달한 애니메이션 프레임이다.
    private bool _burning; // 연소 중인 일반 몬스터만 프레임별 표시 영역을 추적한다.
    private static readonly int _burnBoundsHash = Shader.PropertyToID("_EmberBounds"); // 여백이 잘린 스프라이트의 실제 UV 좌표 범위다.
    private static readonly int _burnHash = Shader.PropertyToID("_Ember"); // 대상의 연소 강도, 피해 발광, 점화와 흐른 시간이다.
    private static readonly int _curseHash = Shader.PropertyToID("_Curse"); // 맹독, 출혈, 낙인, 감전 표시량이다.
    private static readonly int _sealHash = Shader.PropertyToID("_Seal"); // 빙결, 죽음의 저주 및 전체 활성 표시다.

    private static readonly int _hitHash = Animator.StringToHash("Hit"); // 피격 상태의 해시다.
    private static readonly int _flashHash = Shader.PropertyToID("_FlashAmount"); // 피격 섬광의 세기다.

    /// <summary>메시 자세와 독립된 몸통의 가로 중심과 전투 패널 상단의 지면선을 결합한다.</summary>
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

    /// <summary>표시 참조와 원래 위치를 기억하고 체형별 동작, 피격 머티리얼, 처치 슬롯과 등장 트윈을 전투 전에 준비한다.</summary>
    public MonsterPresentation(Image image, Animator animator, float flashAmount, float flashDuration)
    {
        _image = image;
        _rect = image.rectTransform;
        _anim = animator;
        _body = image.gameObject.AddComponent<MonsterBodyMotion>();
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
            _image.RegisterDirtyVerticesCallback(RefreshBurnBounds);
            _hitMaterial.SetFloat(_flashHash, 0f);
        }
        else
        {
            Debug.LogWarning("Monster에 UIHitFlash Material이 연결되지 않았습니다.", image);
        }

        _reveal = DOTween.To(() => 0f, _image.canvasRenderer.SetAlpha, 1f, 0.11f)
            .SetEase(Ease.OutQuad).SetAutoKill(false).Pause();
        if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
        {
            _defeatLayer = CreateDefeatLayer(_rect);
            for (int i = 0; i < _defeats.Length; i++)
            {
                _defeats[i] = MonsterDefeatGraphic.Create(_image, _defeatLayer);
            }
        }
    }

    /// <summary>전투 패널의 흔들림과 형제 순서를 유지하면서 잔해만 그리는 하위 캔버스를 만든다.</summary>
    private static RectTransform CreateDefeatLayer(RectTransform source)
    {
        var layer = new GameObject("MonsterDefeats", typeof(RectTransform));
        layer.layer = source.gameObject.layer;
        var rect = (RectTransform)layer.transform;
        rect.SetParent(source.parent, false);
        rect.SetSiblingIndex(source.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        layer.AddComponent<Canvas>().overrideSorting = false;
        return rect;
    }

    /// <summary>직격에 대상 전용음 또는 용사 평타음을 재생한다. 마지막 타격은 전용 파괴음과 겹치지 않게 한다.</summary>
    public void PlayImpactSound(MonsterData target, in DamageResult result)
    {
        if (!result.IsDirectHit || (result.IsLethal && target.DefeatSound != null))
        {
            return;
        }

        if (target.ImpactSound != null)
        {
            AudioManager.Instance?.PlayAttackImpact(target.ImpactSound);
        }
        else if (result.Request.Source == DamageSource.HeroBasic)
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.AttackImpact);
        }
    }

    /// <summary>파괴음이 지정된 대상은 전용음을 쓰고 나머지는 일반 또는 보스 처치음을 재생한다.</summary>
    public void PlayDefeatSound(MonsterData target)
    {
        if (target.DefeatSound != null)
        {
            AudioManager.Instance?.PlaySoundEffect(target.DefeatSound);
            return;
        }

        AudioManager.Instance?.PlaySoundEffect(target.isBoss ? SoundEffectId.BossDefeat : SoundEffectId.MonsterDefeat);
    }

    /// <summary>교체 전 반동 자세를 준비한 슬롯에 복사하고 처치 간격이 짧으면 잔해의 밀도와 다음 적의 등장 동작을 함께 줄인다.</summary>
    public void PlayDefeat(MonsterData target)
    {
        double now = Time.timeAsDouble;
        _rapidEntrance = now - _lastDefeatTime < _rapidDefeatInterval;
        _lastDefeatTime = now;
        if (_defeatLayer == null || !_image.isActiveAndEnabled || !_anim.isActiveAndEnabled || _activeAnimator != _anim)
        {
            return;
        }

        MonsterDefeatTheme theme = MonsterDefeatGraphic.GetTheme(target.monsterID);
        _anim.speed = 1f;
        _anim.Play(_hitHash, 0, theme == MonsterDefeatTheme.Forest ? 0.36f : 0.2f);
        _anim.Update(0f);
        if (_defeats[_nextDefeat].TryPlay(_image, target, theme, _rapidEntrance))
        {
            _nextDefeat = (_nextDefeat + 1) % _defeats.Length;
        }
    }

    /// <summary>입구에서 연속 처치와 몸통 동작을 초기화하고 모션 및 마지막 프레임을 놓은 뒤 후경에 같은 머티리얼을 연결한다.</summary>
    public void Hide(Image portrait)
    {
        _rapidEntrance = false;
        _lastDefeatTime = double.NegativeInfinity;
        ResetHitReaction();
        _anim.enabled = false;
        _image.enabled = false;
        _anim.runtimeAnimatorController = null;
        _image.sprite = null;
        _burnSprite = null;
        portrait.material = _hitMaterial;
    }

    /// <summary>일반 적의 체형과 구간별 재질 효과를 전용 머티리얼에 연결한다. 계층 보스는 후경을 쓰고 광맥으로 교체할 때는 이전 잔해를 정리한다.</summary>
    public void Show(MonsterData target, MonsterBackdrop? backdrop)
    {
        // 광산 입장 화면에 가려진 동안 일시정지로 멈춘 처치 연출만 종료한다.
        if (target.IsStationary)
        {
            foreach (MonsterDefeatGraphic defeat in _defeats)
            {
                if (defeat != null && defeat.gameObject.activeSelf)
                {
                    defeat.gameObject.SetActive(false);
                }
            }
        }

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

        _activeAnimator.runtimeAnimatorController = target.monsterAOC;
        _activeAnimator.ResetTrigger("IsHit");
        _activeAnimator.Play("Idle", 0, 0f);
        _activeAnimator.Update(0f);

        if (!backdrop.HasValue && !target.IsStationary)
        {
            _body.PlayEntrance(_anim, target, _rapidEntrance, _hitMaterial);
            _image.canvasRenderer.SetAlpha(0f);
            _reveal.Restart();
        }
        _rapidEntrance = false;
    }

    /// <summary>일반 몬스터와 후경, 광맥이 공유하는 대상 전용 피격 머티리얼에 연소 상태를 전달한다.</summary>
    internal void SetBurnVisual(Vector4 burn)
    {
        if (_hitMaterial == null)
        {
            return;
        }

        _hitMaterial.SetVector(_burnHash, burn);
        _burning = burn.x > 0f && _image.enabled;
        if (_burning)
        {
            RefreshBurnBounds();
        }
        else
        {
            _burnSprite = null;
        }
    }

    /// <summary>피격 자세에 따라 잘린 여백이 달라지면 불길도 해당 프레임의 경계 안에서 사라지게 한다.</summary>
    private void RefreshBurnBounds()
    {
        if (!_burning)
        {
            return;
        }
        Sprite sprite = _image.overrideSprite;
        if (sprite != null && sprite != _burnSprite)
        {
            _burnSprite = sprite;
            _hitMaterial.SetVector(_burnBoundsHash, UnityEngine.Sprites.DataUtility.GetOuterUV(sprite));
        }
    }

    /// <summary>활성 조합이 바뀌면 일반 몬스터와 계층 보스의 저주 색상, 낙인 높이를 갱신하고 빙결 전의 동작 재생 속도를 보존한다.</summary>
    public void RefreshCurses(MonsterCurses curses)
    {
        bool frozen = curses.IsFrozen;
        if (frozen != _frozen)
        {
            _frozen = frozen;
            if (frozen)
            {
                _speedBeforeFreeze = _activeAnimator.speed;
                _activeAnimator.speed = 0f;
                if (_reveal.IsPlaying())
                {
                    _reveal.Complete();
                }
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
                curses.ActiveMask != 0 ? 1f : 0f, curses.MarkOffsetY / Mathf.Max(1f, _rect.rect.height)));
        }
    }

    /// <summary>정령 평타, 일반 직격, 치명타와 공격 스킬의 반동과 밝기를 나눈다. 광맥과 계층 후경은 기존 규칙을 따른다.</summary>
    public void PlayHitReaction(bool isStationary, in DamageRequest request)
    {
        if (!_activeAnimator.isActiveAndEnabled)
        {
            return;
        }

        if (isStationary)
        {
            if (Time.time >= _nextHitAnimationTime)
            {
                PlayHitFlash(0.32f);
                _nextHitAnimationTime = Time.time + 0.075f;
            }
            return;
        }

        if (_activeAnimator != _anim)
        {
            if (!_frozen && Time.time >= _nextHitAnimationTime)
            {
                _activeAnimator.Play(_hitHash, 0, 0f);
                _nextHitAnimationTime = Time.time + 0.12f;
            }
            PlayHitFlash(0.16f);
            return;
        }

        if (_reveal.IsPlaying())
        {
            _reveal.Complete();
        }

        bool heavy = request.Type == DamageType.CriticalAttack || request.Type == DamageType.SpiritCriticalAttack ||
            request.Source == DamageSource.HeroSkill;
        bool spirit = request.Type == DamageType.SpiritAttack;
        if (!_frozen)
        {
            _body.PlayHit(heavy, spirit);
        }

        // 흰색 피격 플래시
        float intensity = heavy ? 1.4f : spirit ? 0.48f : 0.85f;
        PlayHitFlash(Mathf.Clamp01(_hitFlashAmount * intensity));
    }

    /// <summary>일반 몬스터의 연타 중에는 더 강한 섬광만 진행 중인 감쇠를 끊고 새로 시작한다.</summary>
    private void PlayHitFlash(float amount)
    {
        if (_hitMaterial == null)
        {
            return;
        }
        if (_activeAnimator == _anim && _flashPeak >= amount && Time.timeAsDouble - _flashStart < _hitFlashDuration)
        {
            return;
        }
        _flashStart = Time.timeAsDouble;
        _flashPeak = amount;
        _hitMaterial.SetFloat(_flashHash, amount);
    }

    /// <summary>빙결 중에는 몸통과 호흡만 정지하고 일시정지 중에는 섬광까지 정지한다.</summary>
    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0f)
        {
            return;
        }
        if (!_frozen)
        {
            _body.Tick(deltaTime);
        }
        if (_flashPeak > 0f)
        {
            float remaining = Mathf.Clamp01(1f - (float)(Time.timeAsDouble - _flashStart) / _hitFlashDuration);
            _hitMaterial.SetFloat(_flashHash, _flashPeak * remaining * remaining);
            if (remaining <= 0f)
            {
                _flashPeak = 0f;
            }
        }
    }

    /// <summary>체형별 동작과 등장 트윈을 멈추고 렌더러 투명도와 피격 전 위치, 크기, 색상, 섬광과 연소 상태를 복원한다.</summary>
    private void ResetHitReaction()
    {
        _reveal?.Pause();
        _image.canvasRenderer.SetAlpha(1f);
        _body.StopMotion();
        _flashPeak = 0f;

        _rect.anchoredPosition = _restPosition;
        _rect.localScale = _restScale;
        _image.color = _restColor;

        if (_hitMaterial != null)
        {
            _hitMaterial.SetFloat(_flashHash, 0f);
        }

        SetBurnVisual(Vector4.zero);
        _nextHitAnimationTime = 0f;
    }

    /// <summary>표시 대상이 파괴되면 몸통 동작, 잔해 캔버스, 구독, 트윈과 전용 머티리얼을 해제한다.</summary>
    public void Dispose()
    {
        _reveal?.Kill();
        if (_defeatLayer != null)
        {
            Object.Destroy(_defeatLayer.gameObject);
        }
        if (_body != null)
        {
            Object.Destroy(_body);
        }

        if (_image != null)
        {
            _image.UnregisterDirtyVerticesCallback(RefreshBurnBounds);
        }
        if (_hitMaterial != null)
        {
            Object.Destroy(_hitMaterial);
        }
    }
}
