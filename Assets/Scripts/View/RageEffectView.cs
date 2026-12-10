using UnityEngine;
using UnityEngine.UI;

public class RageEffectView : MonoBehaviour
{
    [SerializeField] private Image _rageEffectImage;

    [SerializeField] private Color _startColor = 
        new Color32(255, 165, 63, 255);

    [SerializeField] private Color _endColor = 
        new Color32(255, 55, 40, 255);

    private void OnEnable()
    {
        float gauge = RageClickManager.Instance.RageGauge;

        _rageEffectImage.color = Color.Lerp(
            _startColor,
            _endColor,
            Mathf.Clamp01(gauge)
        );
    }
}