using TMPro;
using UnityEngine;

/// <summary>시전 예고, 아군 상태와 보스의 강화 효과를 전투 화면에 표시한다.</summary>
public sealed class BossPatternView : MonoBehaviour
{
    [SerializeField] private ShieldBar _shield; // 기존 체력바 위에 배치한 보호막이다.
    [SerializeField] private RectTransform _head; // 용사 머리 위의 낙뢰와 상태 표시 기준점이다.
    [SerializeField] private RectTransform[] _stars; // 기절 중 머리 위를 도는 별이다.
    [SerializeField] private GameObject _stunStars; // 기절 중 회전하는 별의 부모
    [SerializeField] private GameObject _weaknessIcon; // 검과 하강 표시를 묶은 공격력 약화 아이콘
    [SerializeField] private SkillConfig _lightning; // 기존 픽셀 낙뢰의 클립과 소리만 공유한다.
    [SerializeField] private AudioClip _gazeSound; // 시선이 닿을 때 울리는 저음

    [SerializeField] private BossPatternGraphic _effects; // 전투와 같은 시계를 사용하는 패턴 연출 레이어
    [SerializeField] private TMP_Text _castLabel; // 체력바 아래 시전 중인 패턴의 이름
    [SerializeField] private DebuffIconList _debuffIcons; // 전투 화면 왼쪽의 아군 디버프 목록
    [SerializeField] private TMP_Text _chainHint; // 상단 안내로 대체해 숨기는 기존 씬의 문구
    [SerializeField] private TMP_Text _buffLabel; // 공격 흡수의 남은 방어 횟수
    [SerializeField] private SpiritChainView _chain; // 정령 주위의 터치 가능한 사슬
    private PartyDebuffs _debuffs; // 현재 아군의 상태와 구속 해제 동작
    private BossDefense _defense; // 보스의 강화와 보호막

    /// <summary>이번 보스의 원화와 전투 상태를 연결하고 이전 도전의 연출을 지운다.</summary>
    public void Bind(PartyDebuffs debuffs, BossDefense defense, LayerBossDefinition boss, RectTransform portrait)
    {
        _debuffs = debuffs;
        _defense = defense;
        _chain.ClearChain();
        if (_chainHint != null)
        {
            _chainHint.gameObject.SetActive(false);
        }
        _effects.Bind(boss, portrait, _head, _chain.Spirit, _shield.rectTransform, _castLabel, _buffLabel, debuffs, defense);
        defense.Triggered += _effects.PlayReaction;
        SkillManager.Instance.SkillCast += _effects.TrackSkill;
        debuffs.Changed += RefreshDebuffs;
        defense.Changed += RefreshBuffs;
        defense.Shield.RatioChanged += UpdateShield;
        UpdateShield(0f);
        RefreshBuffs();
        RefreshDebuffs();
    }

    /// <summary>도전별 대응 상태를 예고와 같은 캔버스에 연결한다.</summary>
    public void BindCounters(BossCounterController counters)
    {
        _effects.BindCounters(counters);
    }

    /// <summary>입력이 그려진 원 안인지 확인한다. 사슬은 정령에게 고정된 원을 쓴다.</summary>
    public bool ContainsCounter(UnityEngine.EventSystems.PointerEventData input)
    {
        return _effects.ContainsCounter(input);
    }

    /// <summary>실제로 감소한 사슬만 효과음을 낸다.</summary>
    public void PlayChainHit()
    {
        _chain.PlayHit();
    }

    /// <summary>보스 모션과 같은 시점을 기준으로 예고와 보스 효과를 그린다.</summary>
    public void ShowCast(BossPatternController patterns, float elapsed)
    {
        _effects.UpdateCast(patterns, elapsed);
    }

    /// <summary>발동한 보스 효과의 시각을 기록하고 기존 낙뢰와 쇠약, 패턴별 효과음을 재생한다.</summary>
    public void PlayImpact(BossPattern pattern)
    {
        AudioClip sound = pattern.sound;
        if (pattern is BuffPattern buff)
        {
            _effects.PlayImpact(buff);
        }
        if (pattern is DebuffPattern debuff)
        {
            switch (debuff.kind)
            {
                case DebuffKind.Stun:
                    PlayLightning();
                    sound = sound != null ? sound : _lightning.skill_SFX;
                    break;
                case DebuffKind.Weakness:
                    _weaknessIcon.SetActive(true);
                    ScreenShakeManager.Instance.ShakeSkill(0.55f);
                    sound = sound != null ? sound : _gazeSound;
                    break;
            }
        }

        if (sound != null)
        {
            AudioManager.Instance?.PlaySoundEffect(sound);
        }
    }

    /// <summary>사슬에는 보스 시간을 적용하고 일반 디버프는 아군의 남은 시간을 읽는다.</summary>
    public void UpdateDebuffTimers(float bossDelta)
    {
        _debuffIcons.UpdateTimers(_debuffs);
        _chain.Advance(bossDelta);
        _effects.UpdateParty();
        if (_stunStars.activeSelf)
        {
            UpdateStunStars(_debuffs.GetStunElapsed());
        }
    }

    /// <summary>상태가 바뀌면 아이콘과 사슬, 남은 터치 횟수를 함께 갱신한다.</summary>
    private void RefreshDebuffs()
    {
        if (_debuffs.Find(DebuffKind.Stun) == null)
        {
            HideStun();
        }
        if (_debuffs.Find(DebuffKind.Weakness) == null)
        {
            HideWeakness();
        }
        _debuffIcons.Refresh(_debuffs);
        _chain.SetHits(_debuffs.ChainHits);
        _effects.SetVerticesDirty();
    }

    /// <summary>공격 흡수 중에만 손바닥의 방어 표식 옆에 남은 횟수를 표시한다.</summary>
    private void RefreshBuffs()
    {
        for (int i = 0; i < _defense.Active.Count; i++)
        {
            BuffPattern buff = _defense.Active[i].buff;
            if (buff.kind == BuffKind.AttackAbsorption)
            {
                _buffLabel.SetText("×{0:0}", _defense.RemainingBlocks);
                _buffLabel.gameObject.SetActive(true);
                return;
            }
        }
        _buffLabel.gameObject.SetActive(false);
    }

    /// <summary>은색 게이지와 보호막 연출에 같은 잔량을 전달한다.</summary>
    private void UpdateShield(float ratio)
    {
        _shield.SetRatio(ratio);
        _effects.UpdateShield(ratio);
    }

    /// <summary>용사 위치에 낙뢰와 충격파를 재생하고 별을 띄운다.</summary>
    private void PlayLightning()
    {
        SkillEffect effect = _lightning.skillEffect;
        SkillEffectPlayer.PlayStrike(effect.effectClip, _head, new Vector2(0f, 113f), new Vector2(650f, 650f), 1.8f);
        SkillEffectPlayer.PlayStrike(effect.ImpactClip, _head, Vector2.zero, new Vector2(185f, 165f), 1.9f);
        ScreenShakeManager.Instance.ShakeSkill(0.65f);
        _stunStars.SetActive(true);
        UpdateStunStars(0f);
    }

    /// <summary>머리 위의 타원 궤도를 따라 별이 앞뒤로 돌게 한다.</summary>
    private void UpdateStunStars(float elapsed)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            float angle = elapsed * 7f + i * 2f * Mathf.PI / _stars.Length;
            float depth = Mathf.Sin(angle);
            _stars[i].anchoredPosition = new Vector2(46f * Mathf.Cos(angle), depth * 13f);
            _stars[i].localScale = Vector3.one * (1f - depth * 0.28f);
        }
    }

    /// <summary>기절이 풀리면 별을 숨긴다.</summary>
    private void HideStun()
    {
        if (_stunStars != null)
        {
            _stunStars.SetActive(false);
        }
    }

    /// <summary>약화가 끝나면 머리 위 아이콘을 숨긴다.</summary>
    private void HideWeakness()
    {
        if (_weaknessIcon != null)
        {
            _weaknessIcon.SetActive(false);
        }
    }

    /// <summary>전투 구독과 진행 중인 시전, 사슬 잔상, 보스 상태 표시를 함께 정리한다.</summary>
    public void Unbind()
    {
        _debuffs.Changed -= RefreshDebuffs;
        _defense.Changed -= RefreshBuffs;
        _defense.Shield.RatioChanged -= UpdateShield;
        if (_effects != null)
        {
            _defense.Triggered -= _effects.PlayReaction;
            if (SkillManager.Instance != null)
            {
                SkillManager.Instance.SkillCast -= _effects.TrackSkill;
            }
            _effects.Unbind();
        }
        if (_chain != null)
        {
            _chain.ClearChain();
        }
        _debuffs = null;
        _defense = null;
        if (_shield != null)
        {
            _shield.SetRatio(0f);
        }
        if (_castLabel != null)
        {
            _castLabel.gameObject.SetActive(false);
        }
        if (_debuffIcons != null)
        {
            _debuffIcons.Clear();
        }
        if (_chainHint != null)
        {
            _chainHint.gameObject.SetActive(false);
        }
        if (_buffLabel != null)
        {
            _buffLabel.gameObject.SetActive(false);
        }
        HideStun();
        HideWeakness();
    }
}
