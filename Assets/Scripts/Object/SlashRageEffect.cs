using UnityEngine;

public class SlashRageEffect : MonoBehaviour
{
    [SerializeField] private RectTransform _rageEffectTransform;

    [SerializeField] private float _minScale = 1f;
    [SerializeField] private float _maxScale = 1.8f;

    private Vector3 _baseScale;

    private void Awake()
    {
        _baseScale = _rageEffectTransform.localScale;
    }

    /// <summary>
    /// 켜질때 스케일 조정함.
    /// </summary>
    private void OnEnable()
    {
        UpdateSlashScale();
    }

    private void OnDisable()
    {
        _rageEffectTransform.localScale = _baseScale;
    }

    private void UpdateSlashScale()
    {
        float gauge = RageClickManager.Instance != null
            ? RageClickManager.Instance.RageGauge
            : 0f;

        float scale = Mathf.Lerp(
            _minScale,
            _maxScale,
            Mathf.Clamp01(gauge)
        );

        _rageEffectTransform.localScale = _baseScale * scale;
    }
}