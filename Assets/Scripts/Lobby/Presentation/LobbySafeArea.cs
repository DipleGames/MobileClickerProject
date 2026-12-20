using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 HUD와 같은 비율 제한을 로비의 안전 영역에 적용한다.
/// </summary>
[ExecuteAlways]
public sealed class LobbySafeArea : MonoBehaviour
{
    [SerializeField] private RectTransform _content; // 안전 영역에 배치할 로비 콘텐츠
    [SerializeField] private CanvasScaler _scaler; // 기준 해상도를 제공하는 캔버스
    private Rect _lastSafeArea; // 마지막으로 적용한 안전 영역
    private Vector2 _lastScreenSize; // 마지막으로 적용한 화면 크기

    /// <summary>
    /// 화면 크기 또는 안전 영역이 바뀌면 콘텐츠를 다시 배치한다.
    /// </summary>
    private void Update()
    {
        Vector2 size = new Vector2(Screen.width, Screen.height);
        Rect area = Screen.safeArea;
        if (_content == null || _scaler == null || size.x <= 0f || size.y <= 0f)
        {
            return;
        }
        if (area.width <= 0f || area.height <= 0f)
        {
            area = new Rect(Vector2.zero, size);
        }
        if (area == _lastSafeArea && size == _lastScreenSize)
        {
            return;
        }
        _lastSafeArea = area;
        _lastScreenSize = size;
        float maxWidth = area.height * _scaler.referenceResolution.x / _scaler.referenceResolution.y;
        if (area.width > maxWidth)
        {
            area = new Rect(area.center.x - maxWidth * 0.5f, area.y, maxWidth, area.height);
        }
        _content.anchorMin = area.min / size;
        _content.anchorMax = area.max / size;
        _content.offsetMin = Vector2.zero;
        _content.offsetMax = Vector2.zero;
    }
}
