using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>계층 도전이 열릴 때 흑일, 안내 문구와 버튼의 빛을 순서대로 보여 준다.</summary>
public sealed class LayerGateMotion : MonoBehaviour
{
    [SerializeField] private GameObject _healthBar; // 처치한 보스의 체력과 제한 시간
    [SerializeField] private RectTransform _art; // 흑일과 안내 문구를 함께 담는 영역
    [SerializeField] private Image _sun; // 문이 열리는 기존 흑일 스프라이트
    [SerializeField] private Shader _portalShader; // 흑일 안쪽의 문과 계단을 그리는 셰이더
    [SerializeField] private Image _rays; // 문 뒤로 퍼지는 광선
    [SerializeField] private Image _flare; // 문이 열리는 순간의 섬광
    [SerializeField] private CanvasGroup _caption; // 계층 번호와 개방 안내
    [SerializeField] private Image _glint; // 도전 버튼의 금테를 따라가는 빛

    private Material _portal; // 이 화면에서만 사용하는 흑일 머티리얼
    private Material _light; // 광선 가장자리를 부드럽게 줄이는 머티리얼
    private bool _wasHealthVisible; // 도전 전에 체력바가 켜져 있었는지 여부
    public bool IsOpening { get; private set; }

    /// <summary>흑일과 광선에 각자 필요한 셰이더 변형을 연결한다.</summary>
    private void Awake()
    {
        if (_portalShader != null && _portalShader.isSupported)
        {
            _portal = new Material(_portalShader);
            _sun.material = _portal;
            _light = new Material(_portalShader);
            _light.EnableKeyword("GATE_RAYS");
            _rays.material = _light;
        }
        else
        {
            _rays.enabled = false;
        }
    }

    /// <summary>체력바를 숨기고 다음 연출이 입구 개방을 기다릴 수 있도록 시작 상태를 기록한다.</summary>
    private void OnEnable()
    {
        IsOpening = true;
        _wasHealthVisible = _healthBar.activeSelf;
        _healthBar.SetActive(false);
        StartCoroutine(PlayOpeningRoutine());
    }

    /// <summary>짧은 화면에서도 흑일과 안내가 전장 안에 들어오도록 맞춘다.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (_art != null)
        {
            _art.localScale = Vector3.one * Mathf.Min(1f, ((RectTransform)transform).rect.height / 1000f);
        }
    }

    /// <summary>흑일과 안내가 나타난 뒤 계층 도전 버튼의 빛이 지나가면 개방 연출을 마친다.</summary>
    private IEnumerator PlayOpeningRoutine()
    {
        RectTransform button = (RectTransform)_glint.rectTransform.parent;
        float travel = button.rect.width * 0.42f;
        for (float t = 0f; t < 1.55f; t += Time.deltaTime)
        {
            float rise = Mathf.SmoothStep(0f, 1f, t / 0.34f);
            float open = Mathf.SmoothStep(0f, 1f, (t - 0.27f) / 0.54f);
            float flash = Mathf.Clamp01(1f - Mathf.Abs(t - 0.48f) / 0.26f);
            float caption = Mathf.SmoothStep(0f, 1f, (t - 0.54f) / 0.32f);
            float sweep = Mathf.SmoothStep(0f, 1f, (t - 0.82f) / 0.65f);

            _sun.canvasRenderer.SetAlpha(rise);
            _sun.rectTransform.localScale = Vector3.one * (0.65f + 0.35f * rise + 0.045f * flash);
            _portal?.SetFloat("_Open", open);
            _rays.canvasRenderer.SetAlpha(0.38f * open + 0.54f * flash);
            _rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f * (open - 1f));
            _flare.canvasRenderer.SetAlpha(flash * flash);
            _flare.rectTransform.localScale = new Vector3(0.35f + open, 1f, 1f);
            _caption.alpha = caption;
            _caption.transform.localScale = Vector3.one * (0.92f + 0.08f * caption);
            _glint.canvasRenderer.SetAlpha(Mathf.Sin(sweep * Mathf.PI));
            _glint.rectTransform.anchoredPosition = Vector2.right * Mathf.Lerp(-travel, travel, sweep);
            yield return null;
        }
        _glint.canvasRenderer.SetAlpha(0f);
        IsOpening = false;
    }

    /// <summary>도전이나 화면 전환으로 중단된 개방 상태를 해제하고 이전 체력바 상태를 복원한다.</summary>
    private void OnDisable()
    {
        StopAllCoroutines();
        IsOpening = false;
        if (_healthBar != null)
        {
            _healthBar.SetActive(_wasHealthVisible);
        }
    }

    /// <summary>씬 종료 시 흑일과 광선 전용 머티리얼을 해제한다.</summary>
    private void OnDestroy()
    {
        if (_portal != null)
        {
            Destroy(_portal);
            Destroy(_light);
        }
    }
}
