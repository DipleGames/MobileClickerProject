using UnityEngine;

/// <summary>보호막 게이지와 용사 머리 위의 낙뢰, 기절, 공격 약화 표시를 관리한다.</summary>
public sealed class SelenePatternView : MonoBehaviour
{
    [SerializeField] private ShieldBar _shield; // 기존 체력바 위에 배치한 보호막이다.
    [SerializeField] private RectTransform _head; // 용사 머리 위의 낙뢰와 상태 표시 기준점이다.
    [SerializeField] private RectTransform[] _stars; // 기절 중 머리 위를 도는 별이다.
    [SerializeField] private GameObject _stunStars; // 기절 중 회전하는 별의 부모
    [SerializeField] private GameObject _weaknessIcon; // 검과 하강 표시를 묶은 공격력 약화 아이콘
    [SerializeField] private SkillConfig _lightning; // 기존 픽셀 낙뢰의 클립과 소리만 공유한다.
    [SerializeField] private AudioClip _gazeSound; // 시선이 닿을 때 울리는 저음

    /// <summary>보호막 흡수량을 체력과 별개인 은색 게이지에 반영한다.</summary>
    public void UpdateShield(float ratio)
    {
        _shield.SetRatio(ratio);
    }

    /// <summary>낙뢰와 충격파에 맞춰 용사 머리 위에 별을 띄운다.</summary>
    public void PlayLightning()
    {
        SkillEffect effect = _lightning.skillEffect;
        SkillEffectPlayer.PlayStrike(effect.effectClip, _head, new Vector2(0f, 113f), new Vector2(650f, 650f), 1.8f);
        SkillEffectPlayer.PlayStrike(effect.ImpactClip, _head, Vector2.zero, new Vector2(185f, 165f), 1.9f);
        AudioManager.Instance?.PlaySoundEffect(_lightning.skill_SFX);
        ScreenShakeManager.Instance.ShakeSkill(0.65f);
        _stunStars.SetActive(true);
        UpdateStunStars(0f);
    }

    /// <summary>머리 위의 타원 궤도를 따라 별이 앞뒤로 돌게 한다.</summary>
    public void UpdateStunStars(float elapsed)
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
    public void HideStun()
    {
        if (_stunStars != null)
        {
            _stunStars.SetActive(false);
        }
    }

    /// <summary>세레네가 눈을 뜨는 순간 용사 위에 공격력 약화 아이콘을 띄운다.</summary>
    public void PlayGaze()
    {
        _weaknessIcon.SetActive(true);
        AudioManager.Instance?.PlaySoundEffect(_gazeSound);
        ScreenShakeManager.Instance.ShakeSkill(0.55f);
    }

    /// <summary>약화가 끝나면 머리 위 아이콘을 숨긴다.</summary>
    public void HideWeakness()
    {
        if (_weaknessIcon != null)
        {
            _weaknessIcon.SetActive(false);
        }
    }

    /// <summary>씬 종료 시 HUD가 먼저 파괴됐을 수 있으므로 남아 있는 표시만 지운다.</summary>
    public void Hide()
    {
        if (_shield != null)
        {
            UpdateShield(0f);
        }
        HideStun();
        HideWeakness();
    }
}
