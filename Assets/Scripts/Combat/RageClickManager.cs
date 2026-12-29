using UnityEngine;

public class RageClickManager : SingleTon<RageClickManager>
{
    [Header("게이지")]
    [SerializeField, Min(0f)] private float _rageGauge; // 현재 분노 게이지 (0~1)
    [SerializeField, Min(0.01f)] private float _fastClickInterval = 0.25f; // 빠른 터치로 판정할 최대 간격 (초)
    [SerializeField, Min(0f)] private float _gaugeIncreasePerFastClick = 0.08f; // 빠른 터치 1회당 게이지 증가량
    [SerializeField, Min(0f)] private float _gaugeDecayPerSecond = 0.1f; // 입력이 없을 때 초당 게이지 감소량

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
    /// 빠른 터치에는 게이지를 더하고 느린 터치에는 게이지를 낮춘다.
    /// </summary>
    public void HandleAttackClicked()
    {
        float now = Time.time;

        if (_hasClicked)
        {
            float elapsed = now - _lastClickTime;
            if (elapsed <= _fastClickInterval)
            {
                _rageGauge += _gaugeIncreasePerFastClick;
            }
        }

        _lastClickTime = now;
        _hasClicked = true;
        ClampRageGauge();
    }

    /// <summary>
    /// 던전에서는 기존 분노를 보존하고 일반 전투 중에는 시간에 비례해 감소시킨다.
    /// </summary>
    private void Update()
    {
        if (_rageGauge <= 0f || StageManager.Instance?.IsInDungeon == true)
        {
            return;
        }

        _rageGauge -= _gaugeDecayPerSecond * Time.deltaTime;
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
