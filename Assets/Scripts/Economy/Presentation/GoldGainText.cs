using BreakInfinity;
using TMPro;
using UnityEngine;

/// <summary>용사 위 획득량을 표시하면서 상단 보유 골드 숫자를 잠시 확대한다.</summary>
public class GoldGainText : MonoBehaviour, IPoolable
{
    [SerializeField] private TextMeshProUGUI _text; // 이번 정산에서 획득한 골드 표시다.
    [SerializeField] private CanvasGroup _group; // 숫자와 동전, 반짝임을 함께 페이드한다.
    [SerializeField] private RectTransform _coin; // 금액 왼쪽에 붙는 동전이다.
    [SerializeField] private RectTransform _spark; // 획득 순간 동전 가장자리에서 빛나는 장식이다.

    private const float FadeStart = 0.56f; // 연속 정산을 합칠 수 있는 표시 시간이다.
    private const float Duration = 0.88f; // 동전 도착 후 표시 종료까지 걸리는 시간이다.
    private const float PeakScale = 1.14f; // 등장 시 최대 크기와 분노 게이지 여백 계산에 함께 쓴다.
    private RectTransform _hudGoldText; // 상단 보유 골드 숫자다.
    private Vector3 _baseScale; // 연속 정산과 중도 종료에도 복원할 숫자의 원래 크기다.
    private Vector2 _origin; // 동전이 흡수되는 용사 위치를 기준으로 정한 시작점이다.
    private BigDouble _displayTotal; // 연출용 합계이며 보유 골드에는 반영하지 않는다.
    private float _elapsed = Duration; // 음수는 도착 대기, Duration 이상은 표시 종료 상태다.
    private float _fit; // 긴 금액이 왼쪽 화면을 벗어나지 않도록 제한한 배율이다.

    /// <summary>첫 정산의 잔액 크기와 도착 시간을 유지하며 페이드 전까지 추가 획득액을 합친다.</summary>
    public void SetText(BigDouble amount, RectTransform target, RectTransform hudGoldText, float arrivalDelay)
    {
        if (_hudGoldText == null && hudGoldText != null)
        {
            _hudGoldText = hudGoldText;
            _baseScale = hudGoldText.localScale;
        }

        bool merge = _elapsed < FadeStart;
        _displayTotal = merge ? _displayTotal + amount : amount;
        _elapsed = merge ? Mathf.Min(_elapsed, 0.075f) : -arrivalDelay;
        _text.text = $"+{NumberFormatter.Format(_displayTotal)}";

        RectTransform rect = _text.rectTransform;
        float width = _text.preferredWidth;
        float iconWidth = _coin.rect.width + 8f;
        _fit = Mathf.Min(1f, 330f / (width + iconWidth));
        float leftExtent = width * 0.5f + iconWidth;
        _coin.anchoredPosition = new Vector2(_coin.rect.width * 0.5f - leftExtent, 0f);
        rect.position = target.TransformPoint(target.rect.center);
        // 최대 확대 시에도 동전이 용사 왼쪽 분노 배율과 겹치지 않도록 긴 금액은 오른쪽으로 펼친다.
        float offsetX = Mathf.Max(70f, leftExtent * _fit * PeakScale - 40f);
        _origin = rect.anchoredPosition + new Vector2(offsetX, 194f);
        rect.SetAsLastSibling();
        _group.alpha = _elapsed < 0f ? 0f : 1f;
        ApplyPose(Mathf.Max(0f, _elapsed));
    }

    /// <summary>전투 시간에 맞춰 등장과 페이드를 진행하고 표시가 끝나면 false를 반환한다.</summary>
    internal bool AdvanceAnimation(float deltaTime)
    {
        _elapsed += deltaTime;
        if (_elapsed >= Duration)
        {
            return false;
        }
        if (_elapsed >= 0f)
        {
            _group.alpha = 1f - Mathf.SmoothStep(0f, 1f, (_elapsed - FadeStart) / (Duration - FadeStart));
            ApplyPose(_elapsed);
        }
        return true;
    }

    /// <summary>획득액이 떠오를 때 상단 잔액 숫자를 원래 크기 기준으로 확대했다가 되돌린다.</summary>
    private void ApplyPose(float time)
    {
        // 1. 등장 순간 크게 팝업 → 2. 원래 크기로 살짝 축소
        float pop = time <= 0.11f
            ? Mathf.SmoothStep(0.68f, PeakScale, time / 0.11f)
            : Mathf.SmoothStep(PeakScale, 1f, (time - 0.11f) / 0.14f);
        float pulse = time < 0.32f ? Mathf.Sin(Mathf.PI * time / 0.32f) : 0f;
        RectTransform rect = _text.rectTransform;
        rect.localScale = Vector3.one * (_fit * pop);
        _spark.localScale = Vector3.one * pulse;
        if (_hudGoldText != null)
        {
            _hudGoldText.localScale = _baseScale * (1f + 0.14f * pulse);
        }

        // 3. 위로 떠오르면서 사라짐
        float rise = time / Duration;
        rect.anchoredPosition = _origin + Vector2.up * (90f * rise * (2f - rise));
    }

    /// <summary>풀에서 꺼낸 획득량 표시를 활성화한다.</summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    /// <summary>무연출 정산과 씬 전환에서도 즉시 상단 숫자 크기를 복원하고 합산을 종료한다.</summary>
    public void OnReturnToPool()
    {
        if (_hudGoldText != null)
        {
            _hudGoldText.localScale = _baseScale;
        }
        _hudGoldText = null;
        _elapsed = Duration;
        gameObject.SetActive(false);
    }
}
