using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>원본 모션과 픽셀 처치 연출만 빌려 훈련용 전투를 재생한다.</summary>
public sealed class TutorialBattle : MonoBehaviour
{
    [SerializeField] private StageConfig _config; // 첫 지역 몬스터 편성의 로컬 키
    [SerializeField] private Image _enemy; // 공격 연출과 피격 동작에 사용하는 상대 이미지
    [SerializeField] private Animator _motion; // 첫 지역의 대기와 피격 모션
    [SerializeField] private Image _hero; // 기본 무기를 든 훈련용 용사
    [SerializeField] private RectTransform _slash; // 본게임의 기본 공격 검기
    [SerializeField] private Sprite[] _idle; // 용사 대기 프레임
    [SerializeField] private Sprite[] _swing; // 용사 기본 공격 프레임
    [SerializeField] private Sprite[] _cast; // 용사 시전 프레임
    [SerializeField] private Image _effect; // 급소 강타의 전경
    [SerializeField] private Animator _effectAnimator; // 실전 스킬과 같은 이미지 애니메이터
    private AnimatorOverrideController _effectClips; // 훈련용 클립 교체는 이 인스턴스에만 적용한다.
    [SerializeField] private RectTransform _debris; // 픽셀 잔해 표시 영역
    [SerializeField] private TMP_Text _damage; // 적중 피해 숫자
    [SerializeField] private TMP_Text _status; // 현재 연습 목표
    [SerializeField] private Image _health; // 남은 체력 비율
    [SerializeField] private TMP_Text _power; // 훈련장 전투력 예시
    [SerializeField] private TMP_Text _tapDamage; // 훈련장 기본 공격 피해
    [SerializeField] private RectTransform _ragePanel; // 첫 처치 후 강조할 왼쪽 분노 게이지 영역
    [SerializeField] private Image _rageFill; // 아래에서 위로 차오르는 훈련용 분노 막대
    [SerializeField] private TMP_Text _rageMultiplier; // 분노에 따른 평타 피해 배율
    [SerializeField] private RefinementConfig _refinementConfig; // 훈련용 기본 무기의 최대 분노 배율 설정
    [SerializeField] private TMP_Text _gold; // 연습용 골드 잔액
    [SerializeField] private RectTransform _coin; // 처치 후 지갑으로 날아가는 골드
    private IAssetHandle<StageMonsterGroup> _group; // 씬을 벗어날 때 반환할 첫 지역 편성
    private MonsterDefeatGraphic _defeat; // 연속 전투에서 재사용하는 픽셀 잔해
    private MonsterData _template; // 현재 상대의 모션과 보스 구분 원본
    private bool _attacking; // 공격 중에는 대기 프레임을 덮어쓰지 않는다.

    private int _idleFrame = -1; // 실제 대기 프레임이 바뀔 때만 그림을 교체한다.

    internal bool IsReady => _group != null && _group.IsReady;
    internal RectTransform RagePanel => _ragePanel;

    /// <summary>몬스터가 준비되지 않으면 기존 건너뛰기 버튼으로 진행하도록 안내한다.</summary>
    internal void ShowLoadFailure()
    {
        _status.text = "훈련 로드 실패 · 건너뛰기";
    }

    /// <summary>첫 지역 모션을 비동기로 준비하고 연습용 잔해 표시기를 한 번 생성한다.</summary>
    internal IEnumerator LoadMonstersRoutine()
    {
        _group = new AddressableAssetProvider().Load<StageMonsterGroup>(_config.GetMonsterGroupKey(1));
        while (!_group.IsReady && !_group.HasFailed)
        {
            yield return null;
        }
        if (IsReady)
        {
            _defeat = MonsterDefeatGraphic.Create(_enemy, _debris);
        }
    }

    /// <summary>훈련이 끝나면 스킬 애니메이터의 임시 컨트롤러와 몬스터 요청을 반환한다.</summary>
    private void OnDestroy()
    {
        if (_effectClips != null)
        {
            Destroy(_effectClips);
        }
        _group?.Dispose();
    }

    /// <summary>대기 모션은 프레임이 바뀌는 시점에만 UI 스프라이트를 교체한다.</summary>
    private void Update()
    {
        if (_attacking)
        {
            return;
        }
        int frame = (int)(Time.unscaledTime * 9f) % _idle.Length;
        if (_idleFrame != frame)
        {
            _idleFrame = frame;
            _hero.sprite = _idle[frame];
        }
    }

    /// <summary>실전의 하단 전투 기준선에 몬스터를 등장시키고 훈련 단계와 체력을 알린다.</summary>
    internal IEnumerator ShowEnemyRoutine(TutorialFlow flow)
    {
        _template = _group.GetAsset().GetTemplate((int)flow.Encounter);
        bool boss = flow.Encounter == TutorialEncounter.Boss;
        _status.text = boss ? "훈련 보스" : flow.Encounter == TutorialEncounter.First ? "훈련  1 / 3" : "훈련  2 / 3";
        UpdateHealth(flow);
        _enemy.gameObject.SetActive(true);
        _motion.runtimeAnimatorController = _template.monsterAOC;
        _motion.Play("Idle", 0, 0f);
        _motion.Update(0f);
        RectTransform rect = _enemy.rectTransform;
        Vector2 rest = rect.anchoredPosition;
        if (boss)
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.BossAppear);
        }
        float duration = boss ? 0.62f : 0.24f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / duration);
            rect.anchoredPosition = rest + (boss ? Vector2.up * 135f : Vector2.right * 112f) * (1f - p);
            _enemy.color = Color.Lerp(new Color(0.23f, 0.12f, 0.24f, 0f), Color.white, p);
            yield return null;
        }
        rect.anchoredPosition = rest;
        _enemy.color = Color.white;
    }

    /// <summary>실전과 같은 상태에 급소 강타를 연결하고 첫 스프라이트를 적용한 뒤 표시한다.</summary>
    private void PlaySkillEffect(SkillEffect effect)
    {
        if (_effectClips == null)
        {
            _effectClips = new AnimatorOverrideController(_effectAnimator.runtimeAnimatorController);
            _effectAnimator.runtimeAnimatorController = _effectClips;
        }
        _effectClips["DefaultEffect"] = effect.effectClip;
        _effect.gameObject.SetActive(true);
        _effectAnimator.speed = Mathf.Max(0.1f, effect.EffectSpeed);
        _effectAnimator.Play("SkillEffect", 0, 0f);
        _effectAnimator.Update(0f);
        _effect.enabled = _effect.sprite != null;
    }

    /// <summary>공격 모션에 맞춰 검기나 스킬을 재생하고 적중과 처치 연출을 순서대로 진행한다.</summary>
    internal IEnumerator StrikeRoutine(TutorialFlow flow, int damage, SkillConfig skill)
    {
        const float slashDelay = 0.07f;
        const float castDelay = 0.16f;

        _attacking = true;
        _idleFrame = -1;
        bool cast = skill != null;
        Sprite[] frames = cast ? _cast : _swing;
        SkillEffect fx = cast ? skill.skillEffect : null;
        Vector2 rest = _hero.rectTransform.anchoredPosition;
        Vector2 target = _enemy.rectTransform.anchoredPosition;
        Vector2 launch = rest + new Vector2(70f, 42f);
        Vector2 end = target + Vector2.up * 30f;
        float impact = cast ? castDelay + fx.ImpactDelay : slashDelay + Vector2.Distance(launch, end) / 3200f;
        float effectEnd = cast ? castDelay + fx.effectClip.length / Mathf.Max(0.1f, fx.EffectSpeed) : 0f;
        float duration = cast ? Mathf.Max(0.58f, effectEnd) : impact + 0.17f;

        if (!cast)
        {
            Vector2 direction = end - launch;
            _slash.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        else
        {
            AudioManager.Instance?.PlaySoundEffect(skill.skill_SFX);
            _effect.rectTransform.anchoredPosition = target + fx.EffectOffset;
            _effect.rectTransform.sizeDelta = fx.EffectSize;
        }
        bool hit = false;
        bool effectStarted = false;
        int lastFrame = -1;
        for (float t = 0f; t < duration || !hit; t += Time.unscaledDeltaTime)
        {
            UpdateAttackFrame(frames, Mathf.Clamp01(t / duration), ref lastFrame);
            if (!cast && t >= slashDelay && t < impact)
            {
                UpdateSlashPosition(launch, end, Mathf.InverseLerp(slashDelay, impact, t));
            }
            if (cast && !effectStarted && t >= castDelay)
            {
                effectStarted = true;
                PlaySkillEffect(fx);
            }
            if (effectStarted && t >= effectEnd && _effect.gameObject.activeSelf)
            {
                _effect.gameObject.SetActive(false);
            }
            if (!hit && t >= impact)
            {
                hit = true;
                ShowImpact(flow, damage, cast);
            }
            if (hit)
            {
                UpdateHitMotion(target, t - impact, cast);
            }
            yield return null;
        }

        _attacking = false;
        _slash.gameObject.SetActive(false);
        _enemy.rectTransform.anchoredPosition = target;
        _damage.gameObject.SetActive(false);
        _effect.gameObject.SetActive(false);
        if (flow.Health == 0)
        {
            yield return PlayDefeatRoutine(flow, cast);
        }
    }

    /// <summary>공격 진행률에 해당하는 용사 프레임이 바뀌었을 때만 스프라이트를 교체한다.</summary>
    private void UpdateAttackFrame(Sprite[] frames, float progress, ref int lastFrame)
    {
        int frame = Mathf.Min(frames.Length - 1, (int)(progress * frames.Length));
        if (frame != lastFrame)
        {
            _hero.sprite = frames[frame];
            lastFrame = frame;
        }
    }

    /// <summary>검기를 발사 지점에서 적중 지점까지 이동한다.</summary>
    private void UpdateSlashPosition(Vector2 launch, Vector2 end, float progress)
    {
        if (!_slash.gameObject.activeSelf)
        {
            _slash.gameObject.SetActive(true);
        }
        _slash.anchoredPosition = Vector2.Lerp(launch, end, progress);
    }

    /// <summary>적중 순간에 검기를 숨기고 확정된 피해와 남은 체력, 피격 모션과 효과음을 표시한다.</summary>
    private void ShowImpact(TutorialFlow flow, int damage, bool cast)
    {
        _slash.gameObject.SetActive(false);
        _damage.text = damage.ToString();
        _damage.gameObject.SetActive(true);
        _motion.Play("Hit", 0, 0f);
        UpdateHealth(flow);
        AudioManager.Instance?.PlaySoundEffect(cast ? SoundEffectId.SkillImpact : SoundEffectId.AttackImpact);
    }

    /// <summary>적중 후 경과 시간에 맞춰 몬스터의 반동과 피해 숫자의 위치 및 크기를 갱신한다.</summary>
    private void UpdateHitMotion(Vector2 target, float elapsed, bool cast)
    {
        float recoil = Mathf.Max(0f, 1f - elapsed * 6f);
        _enemy.rectTransform.anchoredPosition = target + Vector2.right * (recoil * 30f);
        _damage.rectTransform.anchoredPosition = target + Vector2.up * (180f + elapsed * 310f);
        _damage.rectTransform.localScale = Vector3.one * ((cast ? 1.5f : 1f) + 0.35f * recoil);
    }

    /// <summary>처치 자세를 픽셀로 흩뜨리고 일반 적의 골드를 안전 영역 상단의 지갑으로 보낸다.</summary>
    private IEnumerator PlayDefeatRoutine(TutorialFlow flow, bool boss)
    {
        _motion.Play("Hit", 0, 0.2f);
        _motion.Update(0f);
        _defeat.TryPlay(_enemy, _template, MonsterDefeatTheme.Flame, false);
        _enemy.gameObject.SetActive(false);
        AudioManager.Instance?.PlaySoundEffect(boss ? SoundEffectId.BossDefeat : SoundEffectId.MonsterDefeat);
        if (boss)
        {
            _status.text = "훈련 보스 처치";
            yield return new WaitForSecondsRealtime(0.55f);
            yield break;
        }
        _status.text = $"훈련  +{TutorialFlow.Cost} G";
        _coin.gameObject.SetActive(true);
        Vector2 origin = _enemy.rectTransform.anchoredPosition;
        Vector2 destination = origin + (Vector2)_coin.parent.InverseTransformVector(
            _gold.rectTransform.position - _enemy.rectTransform.position);
        for (float t = 0f; t < 0.46f; t += Time.unscaledDeltaTime)
        {
            float p = t / 0.46f;
            _coin.anchoredPosition = Vector2.Lerp(origin, destination, p * p)
                + Vector2.up * (Mathf.Sin(p * Mathf.PI) * 95f);
            yield return null;
        }
        _coin.gameObject.SetActive(false);
        ShowGold(flow.Gold);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.GoldCollect);
    }

    /// <summary>실전 분노와 훈련 피해는 건드리지 않고 충전, 최대 배율 유지, 자연 감소를 차례로 시연한다.</summary>
    internal IEnumerator PlayRageDemoRoutine(float duration)
    {
        float maxMultiplier = _refinementConfig.GetMaxRageMultiplier(0);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = elapsed / duration;
            float gauge = progress < 0.6f
                ? Mathf.InverseLerp(0.05f, 0.45f, progress)
                : Mathf.InverseLerp(0.95f, 0.6f, progress);
            ShowRage(gauge, maxMultiplier);
            yield return null;
        }
        ShowRage(0f, maxMultiplier);
    }

    /// <summary>기본 무기의 충전율에 맞춰 세로 막대의 높이와 색, 평타 배율을 함께 표시한다.</summary>
    private void ShowRage(float gauge, float maxMultiplier)
    {
        _rageFill.rectTransform.anchorMax = new Vector2(1f, gauge);
        _rageFill.color = Color.Lerp(new Color32(255, 165, 63, 255), new Color32(255, 55, 40, 255), gauge);
        _rageMultiplier.SetText("x{0:2}", Mathf.Lerp(1f, maxMultiplier, gauge));
    }

    /// <summary>실전 체력바의 왼쪽을 고정하고 남은 비율만 채운다.</summary>
    private void UpdateHealth(TutorialFlow flow)
    {
        _health.rectTransform.anchorMax = new Vector2((float)flow.Health / flow.MaxHealth, 1f);
    }

    /// <summary>훈련용 강화와 재련에 맞춰 상단의 공격 수치를 바꾼다.</summary>
    internal void ShowAttack(int attack)
    {
        _power.text = _tapDamage.text = attack.ToString();
    }

    /// <summary>훈련 전용 지갑에만 현재 잔액을 표시한다.</summary>
    internal void ShowGold(int amount)
    {
        _gold.text = amount.ToString();
    }
}
