using UnityEngine;
using UnityEngine.UI;

/// <summary>전투 UI의 정령·적·지면에 맞춰 풀에서 가져온 시전과 적중 클립을 배치한다.</summary>
public class SkillEffectPlayer : MonoBehaviour, IPoolable
{
    [SerializeField] private Animator _animator; // 기존 스킬 클립을 재생한다.
    private static readonly int _effectHash = Animator.StringToHash("SkillEffect"); // 풀에서 재사용할 상태다.
    private AnimatorOverrideController _overrideController; // 이 인스턴스에서만 클립을 교체한다.
    private RectTransform _rect; // 연출 크기와 위치를 지정한다.
    private Transform _poolParent; // 반환 시 복구할 원래 부모다.
    private Image _image; // 광선 및 후경만 지정된 사각형에 맞춰 늘린다.
    private int? _formationCombatId; // 지속 공격의 전경과 후경에만 시작 전투 번호를 기록한다.
    private float _endTime; // 클립 재생이 끝나 풀로 돌아갈 시각이다.

    /// <summary>UI 참조와 애니메이터를 한 번 준비한다.</summary>
    private void Awake()
    {
        _rect = (RectTransform)transform;
        _poolParent = transform.parent;
        _image = GetComponent<Image>();
        _image.raycastTarget = false;
        _overrideController = new AnimatorOverrideController(_animator.runtimeAnimatorController);
        _animator.runtimeAnimatorController = _overrideController;
    }

    /// <summary>시트의 애니메이션 이벤트에 지정된 프레임에서 효과음을 한 번 재생한다.</summary>
    public void PlayAnimationSound(AudioClip clip)
    {
        AudioManager.Instance?.PlaySoundEffect(clip);
    }

    /// <summary>스킬별 효과음과 계열에 맞는 용사 또는 정령의 시전 동작을 재생한다.</summary>
    private static void PlayCastAnimationAndSound(SkillConfig config)
    {
        if (config.skill_SFX != null)
        {
            AudioManager.Instance?.PlaySoundEffect(config.skill_SFX);
        }
        else
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillCast);
        }

        switch (config.Category)
        {
            case SkillCategory.Spirit:
                Player.Instance.spirit.PlaySkillAnimation(config.skillID);
                break;
            case SkillCategory.Curse:
                Player.Instance.PlayBuffAnimation();
                break;
            default:
                Player.Instance.PlaySkillAnimation();
                break;
        }
    }

    /// <summary>시전 동작과 효과음에 맞춰 스킬을 표시한다. 죽음의 저주는 사신이 손을 드는 부분만 재생한다.</summary>
    public static void PlayCast(SkillConfig config, Monster monster)
    {
        PlayCastAnimationAndSound(config);
        SkillEffect effect = config.skillEffect;
        if (effect is CurseEffect curse && curse.Kind == CurseKind.Death)
        {
            PlayLayers(effect, monster, null, curse.InvocationClip);
            return;
        }
        PlayLayers(effect, monster, effect.effectClip, effect.RearClip);
    }

    /// <summary>스킬 기준점에 전경과 후경을 배치하고 지속 공격 연출만 현재 전투에 묶는다.</summary>
    private static void PlayLayers(SkillEffect effect, Monster monster, AnimationClip frontClip, AnimationClip rearClip)
    {
        RectTransform target = (RectTransform)monster.transform;
        RectTransform arena = (RectTransform)target.parent;
        Vector2 center = target.rect.center;
        Vector3 point = target.TransformPoint(center);
        SkillAnchor anchor = effect.Anchor;
        bool ground = anchor == SkillAnchor.Ground;
        bool spirit = anchor == SkillAnchor.Spirit;
        bool beam = anchor == SkillAnchor.Beam;

        if (ground)
        {
            point = monster.GroundPoint;
        }
        else if (anchor == SkillAnchor.Head)
        {
            point = target.TransformPoint(center + Vector2.up * (target.rect.height * 0.16f));
        }

        if (spirit || beam)
        {
            RectTransform caster = (RectTransform)Player.Instance.spirit.transform;
            Vector3 origin = caster.TransformPoint(caster.rect.center);
            if (beam)
            {
                PlayBeam(effect, monster, arena, origin, point);
                return;
            }
            point = origin;
        }

        int? formationId = anchor == SkillAnchor.Formation ? StageManager.Instance.CombatId : null;
        bool spiritFormation = formationId.HasValue && effect is SpiritSkillEffect;
        if (rearClip != null)
        {
            Vector3 rear = ground ? point + arena.up * (effect.RearSize.y * arena.lossyScale.y * 0.5f) : point;
            if (spiritFormation)
            {
                rear += arena.TransformVector(effect.EffectOffset);
            }
            PlayClip(rearClip, effect.RearSize, rear, effect.EffectSpeed, arena, target, formationId: formationId);
        }

        Transform parent = ground || spirit || spiritFormation ? arena : target;
        Vector3 position = point + parent.TransformVector(effect.EffectOffset);
        PlayClip(frontClip, effect.EffectSize, position, effect.EffectSpeed, parent, formationId: formationId);
    }

    /// <summary>시전 순간의 정령과 적 사이 거리와 각도에 맞춰 후경 광선을 재생한다.</summary>
    private static void PlayBeam(SkillEffect effect, Monster monster, RectTransform arena, Vector3 origin, Vector3 end)
    {
        if (effect.RearClip == null)
        {
            return;
        }
        Vector2 delta = arena.InverseTransformPoint(end) - arena.InverseTransformPoint(origin);
        Vector2 size = new(delta.magnitude, effect.RearSize.y);
        PlayClip(effect.RearClip, size, (origin + end) * 0.5f, effect.EffectSpeed, arena, monster.transform,
            Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    /// <summary>시전 후 첫 타격에만 화면 흔들림을 적용한다.</summary>
    public static void PlayInitialImpact(SkillEffect effect, Monster monster)
    {
        PlayImpact(effect, monster, null);
        ScreenShakeManager.Instance.ShakeSkill(effect.ShakeScale);
    }

    /// <summary>정령포의 종단 폭발과 스킬별 타격 클립을 실제 적중 위치에서 재생한다.</summary>
    public static void PlayImpact(SkillEffect effect, Monster monster, Vector3? contact)
    {
        RectTransform target = (RectTransform)monster.transform;
        if (effect.Anchor == SkillAnchor.Beam)
        {
            Vector3 point = target.TransformPoint(target.rect.center + effect.EffectOffset);
            PlayClip(effect.effectClip, effect.EffectSize, point, effect.EffectSpeed, target);
        }
        if (effect.ImpactClip != null && (effect is not SpiritSkillEffect || contact.HasValue))
        {
            Vector3 point = contact ?? target.TransformPoint(target.rect.center + effect.ImpactOffset);
            PlayClip(effect.ImpactClip, effect.ImpactSize, point, effect.ImpactSpeed, target);
        }
    }

    /// <summary>시전 중인 사신을 거두고 다음 적을 향해 새로 휘둘러 06번 프레임까지의 시간을 반환한다.</summary>
    public static float PlayDeathCurseSwing(CurseEffect curse, Monster monster)
    {
        StopLayers(monster, curse.InvocationClip);
        AnimationClip blade = curse.effectClip;
        if (blade == null)
        {
            return 0f;
        }

        PlayLayers(curse, monster, blade, curse.RearClip);
        return 6f / (blade.frameRate * Mathf.Max(0.1f, curse.EffectSpeed));
    }

    /// <summary>베기 전에 대상이 사라지면 낫과 사신을 함께 거둔다.</summary>
    public static void CancelDeathCurseSwing(CurseEffect curse, Monster monster)
    {
        StopLayers(monster, curse.effectClip, curse.RearClip);
    }

    /// <summary>지면 연출 중 지정한 클립만 풀로 반환한다. 반환 시 부모가 바뀌므로 뒤에서부터 찾는다.</summary>
    private static void StopLayers(Monster monster, AnimationClip first, AnimationClip second = null)
    {
        Transform arena = monster.transform.parent;
        for (int i = arena.childCount - 1; i >= 0; i--)
        {
            if (!arena.GetChild(i).TryGetComponent(out SkillEffectPlayer player))
            {
                continue;
            }
            AnimationClip clip = player._overrideController["DefaultEffect"];
            if (clip != null && (clip == first || clip == second))
            {
                PoolManager.Instance.Return(player);
            }
        }
    }

    /// <summary>낙인 또는 죽음의 저주 발동 연출을 재생하고 실제 클립 재생 시간을 반환한다.</summary>
    public static float PlayCurseTrigger(CurseEffect curse, Monster monster)
    {
        RectTransform target = (RectTransform)monster.transform;
        bool mark = curse.Kind == CurseKind.Mark;
        Vector2 offset = mark ? curse.EffectOffset : curse.ImpactOffset;
        Vector2 size = mark ? new Vector2(360f, 360f) : curse.ImpactSize;
        Vector3 point = target.TransformPoint(target.rect.center + offset);
        Transform parent = mark ? target : target.parent;
        const float speed = 1.3f;
        PlayClip(curse.TriggerClip, size, point, speed, parent);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillImpact);
        ScreenShakeManager.Instance.ShakeSkill(0.55f);
        return curse.TriggerClip != null ? curse.TriggerClip.length / speed : 0f;
    }

    /// <summary>기존 타격 클립을 지정한 월드 위치에 재생하고 전투가 끝나면 잔광을 거둔다.</summary>
    public static void PlayStrike(AnimationClip clip, RectTransform target, Vector2 offset, Vector2 size, float speed)
    {
        PlayClip(clip, size, target.TransformPoint(offset), speed, target, formationId: StageManager.Instance.CombatId);
    }

    /// <summary>풀에서 꺼낸 연출의 위치와 전투 종료 시 회수 여부를 설정하고 클립을 재생한다.</summary>
    private static void PlayClip(AnimationClip clip, Vector2 size, Vector3 position, float speed,
        Transform parent, Transform behind = null, float angle = 0f, int? formationId = null)
    {
        if (clip == null)
        {
            return;
        }

        SkillEffectPlayer player = PoolManager.Instance.Get<SkillEffectPlayer>();
        RectTransform rect = player._rect;
        if (rect.parent != parent)
        {
            rect.SetParent(parent, false);
        }
        if (behind != null)
        {
            rect.SetSiblingIndex(behind.GetSiblingIndex());
        }
        rect.position = position;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        rect.sizeDelta = size;
        player._image.preserveAspect = behind == null;
        player._overrideController["DefaultEffect"] = clip;
        player._formationCombatId = formationId;
        player.RestartClip(clip, speed);
    }

    /// <summary>이번 전투의 연출을 처음부터 재생하고 풀에 반환할 시각을 계산한다.</summary>
    private void RestartClip(AnimationClip clip, float speed)
    {
        _image.canvasRenderer.SetAlpha(1f);
        _animator.speed = Mathf.Max(0.1f, speed);
        _animator.Play(_effectHash, 0, 0f);
        _animator.Update(0f);
        _endTime = Time.time + clip.length / _animator.speed;
    }

    /// <summary>타격은 끝까지 재생하고 계층 전투 종료 시 남은 지속 공격 연출만 빠르게 지운다.</summary>
    private void LateUpdate()
    {
        if (_formationCombatId.HasValue && _formationCombatId.Value != StageManager.Instance.CombatId)
        {
            _endTime = Mathf.Min(_endTime, Time.time + 0.08f);
        }
        float remaining = _endTime - Time.time;
        if (remaining <= 0f)
        {
            PoolManager.Instance.Return(this);
        }
        else if (remaining < 0.08f)
        {
            _image.canvasRenderer.SetAlpha(remaining / 0.08f);
        }
    }

    /// <summary>이전 잔광 투명도를 초기화하고 연출을 활성화한다.</summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
        _image.canvasRenderer.SetAlpha(1f);
    }

    /// <summary>재생이 끝난 연출을 비활성화하고 원래 풀 부모로 되돌린다.</summary>
    public void OnReturnToPool()
    {
        gameObject.SetActive(false);
        if (_rect != null && _rect.parent != _poolParent)
        {
            _rect.SetParent(_poolParent, false);
        }
    }

    /// <summary>풀 인스턴스가 파괴되면 전용 애니메이션 컨트롤러를 정리한다.</summary>
    private void OnDestroy()
    {
        if (_overrideController != null)
        {
            Destroy(_overrideController);
        }
    }
}
