using UnityEngine;
using UnityEngine.UI;

public class SlashRageEffect : MonoBehaviour
{
    [SerializeField] private Image _image; // 발사 시점의 색상 변화량을 검기 셰이더에 전달한다.

    /// <summary>
    /// 발사 시 분노가 50%를 넘으면 게이지에 따라 검기 색만 붉게 바꾼다.
    /// </summary>
    private void OnEnable()
    {
        float gauge = RageClickManager.Instance != null
            ? RageClickManager.Instance.RageGauge
            : 0f;

        float colorProgress = Mathf.InverseLerp(0.5f, 1f, gauge);
        _image.color = new Color(1f, 1f - colorProgress, 1f, 1f);
    }
}
