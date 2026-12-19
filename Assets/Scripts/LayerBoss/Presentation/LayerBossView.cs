using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>계층 도전과 등장, 처치 컷신, 다음 계층 명패를 표시한다.</summary>
public sealed class LayerBossView : MonoBehaviour
{
    [SerializeField] private CanvasGroup[] _battleHud; // 컷신 동안 가리는 전투 정보와 조작 영역이다.
    [SerializeField] private TMP_Text _seconds; // 계층 보스에게 남은 도전 시간이다.
    private int _lastSeconds; // 초가 바뀔 때만 타이머 글자를 갱신한다.
    [SerializeField] private GameObject _gate; // 돌파 안내와 흑일 이미지다.
    [SerializeField] private TMP_Text _floor; // 돌파할 계층 번호다.
    [SerializeField] private Button _challenge; // 준비가 끝나면 컷신을 시작한다.
    [SerializeField] private Button _skip; // 컷신 중 전투 입력을 가리고 건너뛰기를 받는다.
    [SerializeField] private GameObject _closeUp; // 대사와 눈 클로즈업이다.
    [SerializeField] private RectTransform _slit; // 눈을 드러내는 가로 마스크다.
    [SerializeField] private RectTransform _face; // 클로즈업의 카메라 구도다.
    [SerializeField] private CanvasGroup _eyes; // 양쪽 눈에 켜지는 빛이다.
    [SerializeField] private Image _flash; // 여신이 나타나는 순간의 섬광이다.
    [SerializeField] private CanvasGroup _title; // 여신의 칭호와 이름이다.
    [SerializeField] private RectTransform _backdrop; // 지면 아래까지 이어지는 정사각형 초상 영역이다.
    [SerializeField] private Image _portrait; // 피격과 저주 머티리얼을 공유하는 원화다.
    [SerializeField] private Animator _aura; // 보석과 눈, 손끝을 움직이는 대기 및 피격 애니메이터다.
    [SerializeField] private RectTransform _core; // 플레이어와 정령이 겨냥할 가슴의 별이다.
    [SerializeField] private RectTransform _veil; // 지면과 몸통 사이를 덮는 안개다.
    private const float IntroDuration = 6.5f; // 눈 클로즈업부터 명패가 사라질 때까지의 전주 길이(초)
    [SerializeField] private AudioClip _battleMusic; // 등장부터 처치 연출까지 재생할 세레네 전용곡
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.28f; // 사용자 BGM 설정을 곱하기 전 기본 음량
    [SerializeField] private AudioClip _eclipseSound; // 화면이 어두워지는 저음이다.
    [SerializeField] private AudioClip _gazeSound; // 눈을 뜰 때 울리는 소리다.
    [SerializeField] private AudioClip _dawnSound; // 전투 화면이 열리는 충격음이다.
    [SerializeField] private Image _rays; // 초상 뒤의 흑일 광선이다.
    [SerializeField] private TMP_Text _epithet; // 명패 위쪽 칭호 또는 보스 격파 안내다.
    [SerializeField] private TMP_Text _nameplate; // 명패의 보스 이름 또는 계층 시작 문구다.
    [SerializeField] private GameObject _skipLabel; // 터치로 건너뛸 수 있는 컷신에서만 보이는 안내다.
    private static readonly Color _night = new(0.03f, 0.018f, 0.068f, 1f); // 두 전장을 연결하는 암전 색이다.
    private SeleneMotion _motion; // 전투 중 초상의 대기 및 소멸 동작이다.
    private Coroutine _bannerRoutine; // 새로운 도전이 시작되면 중단할 계층 시작 안내다.
    private Vector2 _titleOrigin; // 등장 명패의 원래 위치다.
    private string _originalName; // 씬에 설정한 이름의 자간을 보존한다.
    private string _originalEpithet; // 씬에 설정한 칭호를 보존한다.
    private float _originalSize; // 보스 이름의 원래 글자 크기다.
    private CanvasRenderer _mistRenderer; // 세레네가 소멸할 때 함께 걷힐 안개의 투명도를 조절한다.
    private Material _atmosphere; // 세레네와 전장 사이에서만 사용하는 안개 머티리얼이다.
    private bool _skipRequested; // 컷신 하나에만 적용할 건너뛰기 요청이다.

    public event System.Action ChallengeRequested; // 도전 입력을 진행 담당자에게 알린다.
    public string BossName => "세레네";
    public MonsterBackdrop Backdrop => new(_aura, _portrait, _core.position);

    /// <summary>초상 동작과 안개를 준비하고 등장 명패의 씬 설정을 기억한다.</summary>
    private void Awake()
    {
        PrepareAtmosphere();
        _motion = new SeleneMotion(_portrait, _aura.GetComponent<Image>(), _rays);
        _titleOrigin = ((RectTransform)_title.transform).anchoredPosition;
        _originalName = _nameplate.text;
        _originalEpithet = _epithet.text;
        _originalSize = _nameplate.fontSize;
    }

    /// <summary>기존 안개 이미지만 초상 크기에 맞추고 전용 셰이더 미지원 시 씬의 기본 안개를 유지한다.</summary>
    private void PrepareAtmosphere()
    {
        Image mist = _veil.GetComponent<Image>();
        _mistRenderer = mist.canvasRenderer;
        Shader shader = Resources.Load<Shader>("Background/SeleneAtmosphere");
        if (shader == null || !shader.isSupported)
        {
            return;
        }

        _atmosphere = new Material(shader);
        mist.material = _atmosphere;
        _veil.anchoredPosition = Vector2.zero;
        _veil.sizeDelta = _backdrop.rect.size;
    }

    /// <summary>전투 화면을 떠날 때 세레네 전용 안개 머티리얼을 해제한다.</summary>
    private void OnDestroy()
    {
        if (_atmosphere != null)
        {
            Destroy(_atmosphere);
        }
    }

    /// <summary>화면이 활성화되면 도전 및 건너뛰기 버튼의 입력을 받는다.</summary>
    private void OnEnable()
    {
        _challenge.onClick.AddListener(RequestChallenge);
        _skip.onClick.AddListener(RequestSkip);
    }

    /// <summary>화면이 비활성화되면 두 버튼의 입력 구독을 해제한다.</summary>
    private void OnDisable()
    {
        _challenge.onClick.RemoveListener(RequestChallenge);
        _skip.onClick.RemoveListener(RequestSkip);
    }

    /// <summary>도전 가능 여부는 진행 담당자가 판단하도록 요청을 전달한다.</summary>
    private void RequestChallenge()
    {
        ChallengeRequested?.Invoke();
    }

    /// <summary>건너뛰기 안내가 표시된 동안에만 요청을 받아 처치 직후의 연타를 걸러 낸다.</summary>
    private void RequestSkip()
    {
        if (_skipLabel.activeSelf)
        {
            _skipRequested = true;
        }
    }

    /// <summary>승리나 중도 이탈 시 일반 전투 음악과 화면을 복원한다.</summary>
    public void Hide()
    {
        AudioManager.Instance?.RestoreGameMusic(_battleMusic);
        _gate.SetActive(false);
        _challenge.gameObject.SetActive(false);
        _motion.ResetPose();
        _mistRenderer.SetAlpha(1f);
        ResetBanner();
        _backdrop.gameObject.SetActive(false);
        _seconds.gameObject.SetActive(false);
        SetBattleHudVisible(true);
    }

    /// <summary>기존 패널의 활성 상태를 보존하면서 컷신과 전투 UI가 겹치지 않게 한다.</summary>
    private void SetBattleHudVisible(bool visible)
    {
        foreach (CanvasGroup group in _battleHud)
        {
            group.alpha = visible ? 1f : 0f;
        }
    }

    /// <summary>계층 보스의 남은 시간을 초 단위로 표시한다.</summary>
    public void ShowRemainingTime(float remaining)
    {
        int seconds = Mathf.CeilToInt(remaining);
        if (seconds != _lastSeconds)
        {
            _lastSeconds = seconds;
            _seconds.SetText("{0:0}초", seconds);
        }
    }

    /// <summary>남아 있는 시작 명패를 닫고 현재 계층과 도전 버튼을 표시한다.</summary>
    public void ShowGate(int floor)
    {
        if (_bannerRoutine != null)
        {
            ResetBanner();
        }
        _floor.text = $"제 {floor} 계층";
        _gate.SetActive(true);
        _challenge.gameObject.SetActive(true);
    }

    /// <summary>전주에 맞춰 등장 컷신을 재생하고 건너뛰면 음악도 전투 구간으로 넘긴다.</summary>
    public IEnumerator PlayIntro()
    {
        _skipRequested = false;
        SetBattleHudVisible(false);
        _gate.SetActive(false);
        _challenge.gameObject.SetActive(false);
        _skip.gameObject.SetActive(true);
        _closeUp.SetActive(true);
        _eyes.alpha = 0f;
        _title.alpha = 0f;
        bool gaze = false;
        bool revealed = false;
        AudioManager.Instance?.PlayBackgroundMusic(_battleMusic, _musicVolume);
        AudioManager.Instance?.PlaySoundEffect(_eclipseSound);
        for (float t = 0f; t < IntroDuration && !_skipRequested; t += Time.deltaTime)
        {
            if (!revealed)
            {
                float open = Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 1.16f);
                _slit.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Lerp(0f, 780f, open));
                _face.localScale = Vector3.one * Mathf.Lerp(1.2f, 1f, t / 2.58f);
                _eyes.alpha = Mathf.SmoothStep(0f, 1f, (t - 1.21f) / 0.34f);
                if (!gaze && t >= 1.27f)
                {
                    gaze = true;
                    AudioManager.Instance?.PlaySoundEffect(_gazeSound);
                }
                if (t >= 2.58f)
                {
                    revealed = true;
                    _closeUp.SetActive(false);
                    _backdrop.gameObject.SetActive(true);
                    AudioManager.Instance?.PlaySoundEffect(_dawnSound);
                    ScreenShakeManager.Instance.Shake();
                }
            }

            _flash.color = new Color(1f, 0.92f, 0.7f, Mathf.Clamp01(1f - Mathf.Abs(t - 2.58f) / 0.24f));
            _title.alpha = Mathf.SmoothStep(0f, 1f, (t - 3.12f) / 0.68f) * Mathf.SmoothStep(1f, 0f, (t - 5.5f) / 0.82f);
            yield return null;
        }

        if (_skipRequested)
        {
            AudioManager.Instance?.SkipMusicIntro(_battleMusic, IntroDuration);
        }
        _skip.gameObject.SetActive(false);
        SetBattleHudVisible(true);
        _lastSeconds = -1;
        _seconds.gameObject.SetActive(true);
        _backdrop.gameObject.SetActive(true);
        if (!revealed)
        {
            AudioManager.Instance?.PlaySoundEffect(_dawnSound);
        }
    }

    /// <summary>피격 머티리얼이 배정된 초상에 전투의 첫 단계를 적용하고 대기 동작을 시작한다.</summary>
    public void BeginBattle(int phase)
    {
        _motion.BeginBattle(phase);
    }

    /// <summary>전투에서 결정한 체력 단계를 초상에 반영한다.</summary>
    public void SetHealthPhase(int phase)
    {
        _motion.SetHealthPhase(phase);
    }

    /// <summary>패턴의 준비 동작과 적중 순간을 보스의 초상에 맞춘다.</summary>
    public void UpdatePose(float elapsed, SelenePattern pattern, float strength, bool hasHit)
    {
        _motion.UpdatePose(elapsed, pattern, strength, hasHit);
    }

    /// <summary>흑일이 부서지며 안개가 걷히고 잔광이 남을 때부터 건너뛰기를 허용한다.</summary>
    public IEnumerator PlayDefeat()
    {
        _skipRequested = false;
        _skipLabel.SetActive(false);
        _seconds.gameObject.SetActive(false);
        SetBattleHudVisible(false);
        _skip.gameObject.SetActive(true);
        _closeUp.SetActive(false);
        _title.alpha = 0f;
        _flash.color = Color.clear;
        bool shattered = false;
        for (float t = 0f; t < 2.08f && !_skipRequested; t += Time.deltaTime)
        {
            _motion.UpdateDefeat(t);
            _mistRenderer.SetAlpha(Mathf.SmoothStep(1f, 0f, (t - 0.64f) / 0.92f));
            if (t >= 1.2f && !_skipLabel.activeSelf)
            {
                _skipLabel.SetActive(true);
            }
            if (!shattered && t >= 0.64f)
            {
                shattered = true;
                AudioManager.Instance?.PlaySoundEffect(_gazeSound);
                ScreenShakeManager.Instance.Shake();
            }

            float flare = Mathf.Clamp01(1f - Mathf.Abs(t - 0.64f) / 0.17f);
            float night = Mathf.SmoothStep(0f, 1f, (t - 1.48f) / 0.6f);
            _flash.color = Color.Lerp(new Color(1f, 0.86f, 0.55f, flare * 0.45f), _night, night);
            yield return null;
        }
    }

    /// <summary>새 전투를 막지 않고 보스 격파와 계층 시작을 알린다.</summary>
    public void ShowLayerStart(int layer)
    {
        _bannerRoutine = StartCoroutine(ShowLayerStartRoutine(layer));
    }

    /// <summary>다음 몬스터 위쪽에 격파 명패를 띄우고 어둠 속에서 전장을 드러낸다.</summary>
    private IEnumerator ShowLayerStartRoutine(int layer)
    {
        _skip.image.raycastTarget = false;
        _skipLabel.SetActive(false);
        _skip.gameObject.SetActive(true);
        _closeUp.SetActive(false);
        _flash.color = Color.clear;
        _epithet.text = $"{BossName} 격파";
        _nameplate.text = $"제{layer}계층 시작";
        _nameplate.fontSize = Mathf.Min(86f, 890f / _nameplate.text.Length);
        RectTransform plate = (RectTransform)_title.transform;
        Rect canvas = ((RectTransform)plate.parent).rect;
        float scale = Mathf.Min(1f, canvas.width / 1000f, canvas.height / 1760f);
        float height = canvas.height * 0.25f;
        AudioManager.Instance?.PlaySoundEffect(_dawnSound);
        for (float t = 0f; t < 1.85f; t += Time.deltaTime)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, t / 0.32f);
            float fade = Mathf.SmoothStep(0f, 1f, (t - 1.25f) / 0.6f);
            _skip.image.color = new Color(_night.r, _night.g, _night.b, (1f - 0.51f * reveal) * (1f - fade));
            _title.alpha = reveal * (1f - fade);
            plate.anchoredPosition = Vector2.up * (height - 42f * (1f - reveal) + 24f * fade);
            plate.localScale = Vector3.one * scale * (0.9f + 0.1f * reveal);
            yield return null;
        }
        _bannerRoutine = null;
        ResetBanner();
    }

    /// <summary>명패가 끝나거나 도전 화면이 다시 열리면 기존 보스 등장 설정을 복구한다.</summary>
    private void ResetBanner()
    {
        if (_bannerRoutine != null)
        {
            StopCoroutine(_bannerRoutine);
            _bannerRoutine = null;
        }
        _skip.gameObject.SetActive(false);
        _skip.image.raycastTarget = true;
        _skip.image.color = Color.clear;
        _skipLabel.SetActive(true);
        _epithet.text = _originalEpithet;
        _nameplate.text = _originalName;
        _nameplate.fontSize = _originalSize;
        RectTransform plate = (RectTransform)_title.transform;
        plate.anchoredPosition = _titleOrigin;
        plate.localScale = Vector3.one;
        _title.alpha = 0f;
    }
}
