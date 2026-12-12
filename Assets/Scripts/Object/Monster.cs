using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class Monster : MonoBehaviour
{
    public MonsterData currentMonsterData;

    [SerializeField] private AnimatorOverrideController _monsterAOC;
    [SerializeField] private int _monsterID;
    [SerializeField] private float _monsterHP;
    [FormerlySerializedAs("_currentmonsterHP")]
    [SerializeField] private float _currentMonsterHP;
    [SerializeField] private bool _isDie;
    [SerializeField] private Animator _anim;

    [Header("Hit Flash Settings")]
    [SerializeField, Range(0f, 1f)] private float _hitFlashAmount = 0.85f;
    [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.06f;

    private RectTransform _rect;
    private Image _image;
    private Vector2 _restPosition;
    private Vector3 _restScale;
    private Color _restColor;

    private Sequence _hitReaction;
    private Sequence _hitFlash;
    private Sequence _hitScale;

    private Material _hitMaterial;
    private float _nextHitAnimationTime;

    private static readonly int _hitHash = Animator.StringToHash("Hit");
    private static readonly int _flashHash = Shader.PropertyToID("_FlashAmount");

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _image = GetComponent<Image>();
        _restPosition = _rect.anchoredPosition;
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
            Debug.LogWarning("Monster에 UIHitFlash Material이 연결되지 않았습니다.", this);
        }
    }

    public float CurrentMonsterHP
    {
        get => _currentMonsterHP;
        set
        {
            _currentMonsterHP = Mathf.Max(0, value);

            if (_currentMonsterHP <= 0)
            {
                IsDie = true;
            }
        }
    }

    public bool IsDie
    {
        get => _isDie;
        set
        {
            if (_isDie == value)
            {
                return;
            }

            _isDie = value;

            if (_isDie)
            {
                AudioManager.Instance?.PlaySoundEffect(currentMonsterData.isBoss ? SoundEffectId.BossDefeat : SoundEffectId.MonsterDefeat);

                if (currentMonsterData.isBoss)
                {
                    ArtifactProgressTracker.Instance.AddBossKillCount();
                }

                StageManager.Instance.HandleMonsterDied(true);
            }
        }
    }

    public void InitializeMonster(MonsterData monsterData)
    {
        ResetHitReaction();
        currentMonsterData = monsterData;

        _monsterAOC = currentMonsterData.monsterAOC;
        _monsterID = currentMonsterData.monsterID;
        _monsterHP = currentMonsterData.monsterHP;
        _isDie = currentMonsterData.isDie;

        // Animator 초기화
        _anim.runtimeAnimatorController = _monsterAOC;
        _anim.ResetTrigger("IsHit");
        _anim.Play("Idle", 0, 0f);
        _anim.Update(0f);

        CurrentMonsterHP = _monsterHP;

        ViewContainer.Instance.monsterView.UpdateMonsterHP(_currentMonsterHP, _monsterHP);
    }

    public void ApplyDamage(double damage, DamageType damageType)
    {
        if (IsDie)
        {
            return;
        }

        float remainingHealth = _currentMonsterHP - (float)damage;

        ViewContainer.Instance.gameView.ShowDamageText(damage, damageType);
        CurrentMonsterHP = remainingHealth;

        if (remainingHealth > 0f)
        {
            PlayHitReaction();
            ViewContainer.Instance.monsterView.UpdateMonsterHP(_currentMonsterHP, _monsterHP);
        }
    }

    private void PlayHitReaction()
    {
        // 피격 애니메이션
        if (Time.time >= _nextHitAnimationTime)
        {
            _anim.Play(_hitHash, 0, 0f);
            _nextHitAnimationTime = Time.time + 0.12f;
        }

        // 피격 밀림
        if (_hitReaction == null || !_hitReaction.IsActive())
        {
            float distance = currentMonsterData.isBoss ? 12f : 24f;

            _hitReaction = DOTween.Sequence().SetLink(gameObject);
            _hitReaction.Append(_rect.DOAnchorPosX(_restPosition.x + distance, 0.045f).SetEase(Ease.OutQuad));
            _hitReaction.Append(_rect.DOAnchorPosX(_restPosition.x, 0.14f).SetEase(Ease.OutCubic));
            _hitReaction.OnKill(() => _hitReaction = null);
        }

        // 흰색 피격 플래시
        if (_hitMaterial != null)
        {
            _hitFlash?.Kill();

            _hitMaterial.SetFloat(_flashHash, _hitFlashAmount);

            _hitFlash = DOTween.Sequence().SetLink(gameObject);
            _hitFlash.Append(_hitMaterial.DOFloat(0f, "_FlashAmount", _hitFlashDuration).SetEase(Ease.OutQuad));
            _hitFlash.OnKill(() => _hitFlash = null);
        }

        // 피격 크기 변화
        _hitScale?.Kill();

        float scaleMultiplier = currentMonsterData.isBoss ? 1.025f : 1.04f;

        _hitScale = DOTween.Sequence().SetLink(gameObject);
        _hitScale.Append(_rect.DOScale(_restScale * scaleMultiplier, 0.03f).SetEase(Ease.OutQuad));
        _hitScale.Append(_rect.DOScale(_restScale, 0.09f).SetEase(Ease.OutCubic));
        _hitScale.OnKill(() => _hitScale = null);
    }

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

    private void OnDestroy()
    {
        _hitReaction?.Kill();
        _hitFlash?.Kill();
        _hitScale?.Kill();

        if (_hitMaterial != null)
        {
            Destroy(_hitMaterial);
        }
    }
}