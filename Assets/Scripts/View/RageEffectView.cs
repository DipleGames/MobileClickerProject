using UnityEngine;

public class RageEffectView : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;

    [Header("Rage Effect Settings")]
    [SerializeField, Range(0f, 0.99f)]
    private float _threshold = 0.6f;

    [SerializeField, Range(0f, 1f)]
    private float _maxAlpha = 0.8f;

    [SerializeField] private float _fadeSpeed = 5f;

    private void Awake()
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;
    }

    private void LateUpdate()
    {
        var manager = RageClickManager.Instance;

        if (manager == null)
            return;

        float gauge = manager.RageGauge;

        float intensity = Mathf.InverseLerp(
            _threshold, 1f, gauge);

        float targetAlpha = intensity * _maxAlpha;

        _canvasGroup.alpha = Mathf.MoveTowards(
            _canvasGroup.alpha,
            targetAlpha,
            Time.deltaTime * _fadeSpeed
        );
    }
}