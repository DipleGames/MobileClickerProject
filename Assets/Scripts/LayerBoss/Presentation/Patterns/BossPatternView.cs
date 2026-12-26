using System.Text;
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

    [SerializeField] private TMP_Text _castLabel; // 시전 중인 패턴의 이름
    [SerializeField] private DebuffIconList _debuffIcons; // 전투 화면 왼쪽의 아군 디버프 목록
    [SerializeField] private TMP_Text _chainHint; // 정령 구속을 풀기 위한 남은 터치 횟수
    [SerializeField] private TMP_Text _buffLabel; // 보스의 강화와 남은 방어 횟수
    [SerializeField] private SpiritChainView _chain; // 정령을 덮는 터치 가능한 사슬
    private PartyDebuffs _debuffs; // 현재 아군의 상태와 구속 해제 동작
    private BossDefense _defense; // 보스의 강화와 보호막
    private readonly StringBuilder _status = new(64); // 상태 변경 때만 다시 채우는 표시 문구
    private BossPattern _casting; // 직전에 표시한 패턴

    /// <summary>이번 전투의 상태 변경만 구독하고 이전 도전의 표시를 초기화한다.</summary>
    public void Bind(PartyDebuffs debuffs, BossDefense defense)
    {
        _debuffs = debuffs;
        _defense = defense;
        _chain.Tapped += debuffs.HitChain;
        debuffs.Changed += RefreshDebuffs;
        defense.Changed += RefreshBuffs;
        defense.Shield.RatioChanged += UpdateShield;
        UpdateShield(0f);
        RefreshBuffs();
        RefreshDebuffs();
    }

    /// <summary>시전 시작부터 정점까지만 디버프와 강화의 이름을 서로 다른 색으로 보여 준다.</summary>
    public void ShowCast(BossPattern pattern, bool hasHit)
    {
        BossPattern next = hasHit ? null : pattern;
        if (_casting == next)
        {
            return;
        }

        _casting = next;
        _castLabel.gameObject.SetActive(next != null);
        if (next != null)
        {
            _castLabel.color = next is DebuffPattern
                ? new Color(1f, 0.7f, 0.47f)
                : new Color(0.55f, 1f, 0.9f);
            _castLabel.text = next.displayName;
        }
    }

    /// <summary>기존 낙뢰와 쇠약 연출을 재사용하고 패턴에 지정한 효과음을 우선한다.</summary>
    public void PlayImpact(BossPattern pattern)
    {
        AudioClip sound = pattern.sound;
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

    /// <summary>아군 시간에 맞춰 디버프의 남은 시간과 기절 표시를 갱신한다.</summary>
    public void UpdateDebuffTimers()
    {
        _debuffIcons.UpdateTimers(_debuffs);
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
        _chainHint.gameObject.SetActive(_debuffs.IsSpiritBound);
        if (_debuffs.IsSpiritBound)
        {
            _chainHint.SetText("사슬 터치 {0:0}회", _debuffs.ChainHits);
        }
    }

    /// <summary>보스 강화 중 횟수 제한이 있는 방어에는 남은 횟수를 함께 표시한다.</summary>
    private void RefreshBuffs()
    {
        _status.Clear();
        for (int i = 0; i < _defense.Active.Count; i++)
        {
            BuffPattern buff = _defense.Active[i].buff;
            AppendName(buff);
            if (buff.kind == BuffKind.AttackAbsorption)
            {
                _status.Append(" ×").Append(_defense.RemainingBlocks);
            }
        }
        _buffLabel.SetText(_status);
        _buffLabel.gameObject.SetActive(_status.Length > 0);
    }

    /// <summary>동시에 남아 있는 효과의 이름을 구분점으로 연결한다.</summary>
    private void AppendName(BossPattern pattern)
    {
        if (_status.Length > 0)
        {
            _status.Append(" · ");
        }
        _status.Append(pattern.displayName);
    }

    /// <summary>보호막 흡수량을 체력과 별개인 은색 게이지에 반영한다.</summary>
    private void UpdateShield(float ratio)
    {
        _shield.SetRatio(ratio);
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

    /// <summary>전투 구독을 끊고 디버프 목록, 사슬 안내와 보스 상태 표시를 지운다.</summary>
    public void Unbind()
    {
        _debuffs.Changed -= RefreshDebuffs;
        _defense.Changed -= RefreshBuffs;
        _defense.Shield.RatioChanged -= UpdateShield;
        if (_chain != null)
        {
            _chain.Tapped -= _debuffs.HitChain;
            _chain.SetHits(0);
        }
        _debuffs = null;
        _defense = null;
        _casting = null;
        if (_shield != null)
        {
            UpdateShield(0f);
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
