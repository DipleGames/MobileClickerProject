using UnityEngine;

/// <summary>정령의 마력 상태를 읽어 충전 입자, 방출 구슬과 정령 주위의 마력 주입 효과를 제어한다.</summary>
public sealed class SpiritManaView : MonoBehaviour
{
    [SerializeField] private Spirit _spirit; // 마력을 표시할 전투 정령이다.
    [SerializeField] private SpiritManaGraphic _effects; // 입력을 받지 않는 전투 연출이다.
    [SerializeField] private RectTransform _attunementOrigin; // 정령 하단의 마력 주입 고리 중심이다.
    [SerializeField, Range(0f, 1f)] private float _chargeThreshold = 0.7f; // 충전 입자가 나타날 마력 비율이다.

    /// <summary>전투 정령에 연결하고 현재 누적 상태를 즉시 반영한다.</summary>
    private void OnEnable()
    {
        _spirit.Mana.Changed += RefreshMana;
        _spirit.Mana.Released += PlayRelease;
        RefreshMana();
    }

    /// <summary>프로필 또는 전투 화면을 떠나면 구독과 재생 중인 연출을 정리한다.</summary>
    private void OnDisable()
    {
        if (_spirit != null)
        {
            _spirit.Mana.Changed -= RefreshMana;
            _spirit.Mana.Released -= PlayRelease;
        }
        if (_effects != null)
        {
            _effects.gameObject.SetActive(false);
        }
    }

    /// <summary>충전량, 폭주 주기와 평타 강화 상태를 정령의 입자, 구슬과 고리에 반영한다.</summary>
    private void RefreshMana()
    {
        SpiritMana mana = _spirit.Mana;
        if (!mana.IsUnlocked)
        {
            _effects.gameObject.SetActive(false);
            return;
        }

        float ratio = (float)mana.Current / mana.Capacity;
        float charge = ratio < _chargeThreshold ? 0f : Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(_chargeThreshold, 1f, ratio));
        bool ready = mana.OverloadInterval > 0 && mana.Releases + 1 == mana.OverloadInterval;
        _effects.SetManaState(charge, mana.Releases, ready, mana.IsAttuned, _attunementOrigin.anchoredPosition);
    }

    /// <summary>실제로 방출한 순간에만 탄의 진행 방향으로 파동을 재생한다.</summary>
    private void PlayRelease(bool overload)
    {
        _effects.PlayPulse(overload);
    }
}
