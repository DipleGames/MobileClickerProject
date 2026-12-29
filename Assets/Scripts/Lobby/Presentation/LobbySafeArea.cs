using UnityEngine;
using DeviceScreen = UnityEngine.Device.Screen;

/// <summary>
/// 로비 캔버스의 배율을 유지하고 콘텐츠를 기기의 안전 영역에 맞춘다.
/// </summary>
[ExecuteAlways]
public sealed class LobbySafeArea : MonoBehaviour
{
    [SerializeField] private RectTransform _content; // 안전 영역에 배치할 로비 콘텐츠
    private Rect _lastSafeArea; // 마지막으로 적용한 안전 영역
    private Vector2 _lastScreenSize; // 마지막으로 적용한 화면 크기

    /// <summary>
    /// 화면 크기 또는 안전 영역이 바뀌면 로비 콘텐츠가 안전 영역 전체를 채우도록 배치한다.
    /// </summary>
    private void Update()
    {
        Vector2 size = new Vector2(DeviceScreen.width, DeviceScreen.height);
        Rect area = DeviceScreen.safeArea;
        if (_content == null || size.x <= 0f || size.y <= 0f)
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
        _content.anchorMin = area.min / size;
        _content.anchorMax = area.max / size;
        _content.offsetMin = Vector2.zero;
        _content.offsetMax = Vector2.zero;
    }
}
