using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SkillEffectPlayer : MonoBehaviour, IPoolable
{
    [SerializeField] private Animator _animator;

    private AnimatorOverrideController _overrideController;
    private Coroutine _returnCoroutine;
    private Coroutine _impactCoroutine; // 대기 중인 추가 적중 이펙트 요청이다.
    private RectTransform _effectRect;

    private static readonly int _effectHash = Animator.StringToHash("SkillEffect");

    /// <summary>
    /// 이펙트의 화면 비율을 유지하고 애니메이션을 교체할 컨트롤러를 준비한다.
    /// </summary>
    private void Awake()
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        _effectRect = (RectTransform)transform;
        Image image = GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;

        _overrideController = new AnimatorOverrideController(_animator.runtimeAnimatorController);

        _animator.runtimeAnimatorController = _overrideController;
    }

    /// <summary>
    /// 스킬 이펙트와 선택적인 적중 이펙트를 재생한다.
    /// </summary>
    public void Play(SkillEffect effect)
    {
        PlayClip(effect.effectClip, effect.EffectSize, effect.EffectOffset, effect.EffectSpeed);
        if (effect.effectClip != null && effect.ImpactClip != null)
        {
            _impactCoroutine = StartCoroutine(PlayImpactRoutine(effect));
        }
    }

    /// <summary>
    /// 지정된 클립을 설정된 크기와 속도로 재생하고 풀에 반환한다.
    /// </summary>
    private void PlayClip(AnimationClip clip, Vector2 size, Vector2 offset, float playbackSpeed)
    {
        if (clip == null)
        {
            PoolManager.Instance.Return(this);
            return;
        }

        if (_returnCoroutine != null)
        {
            StopCoroutine(_returnCoroutine);
        }

        _overrideController["DefaultEffect"] = clip;

        _effectRect.sizeDelta = size;
        _effectRect.anchoredPosition = offset;
        _effectRect.SetAsFirstSibling();
        float speed = Mathf.Max(0.1f, playbackSpeed);
        _animator.speed = speed;
        _animator.Play(_effectHash, 0, 0f);
        _animator.Update(0f);

        _returnCoroutine = StartCoroutine(ReturnAfterPlay(clip.length / speed));
    }

    /// <summary>
    /// 지정된 시점에 별도의 풀 이펙트로 적중 애니메이션을 재생한다.
    /// </summary>
    private IEnumerator PlayImpactRoutine(SkillEffect effect)
    {
        if (effect.ImpactDelay > 0f)
        {
            yield return new WaitForSeconds(effect.ImpactDelay);
        }
        _impactCoroutine = null;
        PoolManager.Instance.Get<SkillEffectPlayer>().PlayClip(effect.ImpactClip, effect.ImpactSize, effect.ImpactOffset, effect.ImpactSpeed);
    }

    /// <summary>
    /// 애니메이션 종료 후 이펙트를 풀에 반환한다.
    /// </summary>
    private IEnumerator ReturnAfterPlay(float duration)
    {
        yield return new WaitForSeconds(duration);

        _returnCoroutine = null;
        PoolManager.Instance.Return<SkillEffectPlayer>(this);
    }

    /// <summary>
    /// 풀에서 꺼낸 이펙트를 활성화한다.
    /// </summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 대기 중인 재생과 반환을 중단하고 이펙트를 비활성화한다.
    /// </summary>
    public void OnReturnToPool()
    {
        if (_impactCoroutine != null)
        {
            StopCoroutine(_impactCoroutine);
            _impactCoroutine = null;
        }
        if (_returnCoroutine != null)
        {
            StopCoroutine(_returnCoroutine);
            _returnCoroutine = null;
        }

        gameObject.SetActive(false);
    }
}
