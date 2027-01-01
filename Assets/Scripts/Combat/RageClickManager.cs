using UnityEngine;

public class RageClickManager : SingleTon<RageClickManager>
{
    [Header("게이지")]
    [SerializeField, Min(0f)] private float _rageGauge; // 현재 분노 게이지 (0~1)

    private float _lastClickTime; // 직전 터치가 발생한 게임 시간
    private bool _hasClicked; // 첫 터치 이후인지 여부

    /// <summary>
    /// 현재 분노 게이지를 0~1 범위로 반환한다.
    /// </summary>
    public float RageGauge => _rageGauge;

    /// <summary>재련 성공·하락과 저장 복원 후에도 현재 무기의 분노 상한을 사용한다.</summary>
    public static float MaxRageMultiplier => RefinementManager.Instance.MaxRageMultiplier;

    /// <summary>
    /// 던전에서는 분노 보너스를 제외하고 일반 전투에서는 현재 게이지를 피해 계수로 변환한다.
    /// </summary>
    public float RageGaugeMultiplier => StageManager.Instance?.IsInDungeon == true ? 1f : Mathf.Lerp(1f, MaxRageMultiplier, _rageGauge);

    /// <summary>강탈 실패 시 게이지만 비운다. 다음 연타의 정상 충전과 시간 기록은 유지한다.</summary>
    public void DrainRage()
    {
        _rageGauge = 0f;
    }

    /// <summary>
    /// 첫 터치 이후부터 용사의 연타 기준을 만족한 공격에만 분노를 충전한다.
    /// </summary>
    public void HandleAttackClicked()
    {
        float now = Time.time;

        if (_hasClicked)
        {
            float elapsed = now - _lastClickTime;
            _rageGauge += (float)StatManager.Instance.Player.Rage.GetCharge(elapsed);
        }

        _lastClickTime = now;
        _hasClicked = true;
        ClampRageGauge();
    }

    /// <summary>
    /// 던전에서는 기존 분노를 보존하고 일반 전투 중에는 공용 초당 감소량을 적용한다.
    /// </summary>
    private void Update()
    {
        if (_rageGauge <= 0f || StageManager.Instance?.IsInDungeon == true)
        {
            return;
        }

        _rageGauge -= (float)StatManager.Instance.Player.Rage.DecayPerSecond * Time.deltaTime;
        ClampRageGauge();
    }

    /// <summary>
    /// 분노 게이지를 0~1 범위로 제한한다.
    /// </summary>
    private void ClampRageGauge()
    {
        _rageGauge = Mathf.Clamp01(_rageGauge);
    }
}
