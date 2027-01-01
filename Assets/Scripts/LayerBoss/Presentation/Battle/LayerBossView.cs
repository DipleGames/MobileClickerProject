using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>계층 보스의 등장과 전투, 격파 연출 및 두 종류의 보스전 결과 명패를 표시한다.</summary>
public sealed class LayerBossView : MonoBehaviour
{
    [SerializeField] private CanvasGroup[] _battleHud; // 컷신 동안 가리는 전투 정보와 조작 영역이다.
    [SerializeField] private TMP_Text _seconds; // 계층 보스에게 남은 도전 시간이다.
    [SerializeField] private GameObject _dungeonButton; // 계층 보스와 싸울 때만 숨기는 던전 입구다.
    [SerializeField] private Button _retreatButton; // 던전 버튼 자리에 표시하며 같은 계층 입구로 돌아간다.
    private int _lastSeconds; // 초가 바뀔 때만 타이머 글자를 갱신한다.
    [SerializeField] private Button _skip; // 컷신 중 전투 입력을 가리고 건너뛰기를 받는다.
    [SerializeField] private GameObject _closeUp; // 영상을 재생할 수 없는 기기에서 사용할 초상 연출이다.
    [SerializeField] private RectTransform _slit; // 눈을 드러내는 가로 마스크다.
    [SerializeField] private RectTransform _face; // 클로즈업의 카메라 구도다.
    [SerializeField] private Image _closePortrait; // 컷신의 상세 구도와 얼굴에 사용할 원화
    [SerializeField] private TMP_Text _line; // 대체 연출에서도 숨기는 기존 대사 영역
    [SerializeField] private LayerBossPortrait _rig; // 신규 보스의 대기와 퇴장 동작
    [SerializeField] private CanvasGroup _eyes; // 양쪽 눈에 켜지는 빛이다.
    [SerializeField] private Image _flash; // 보스 등장 시 화면을 밝히는 섬광이다.
    [SerializeField] private CanvasGroup _title; // 보스의 칭호와 이름이다.
    [SerializeField] private RectTransform _backdrop; // 지면 아래까지 이어지는 정사각형 초상 영역이다.
    [SerializeField] private Image _portrait; // 피격과 저주 머티리얼을 공유하는 원화다.
    [SerializeField] private Animator _aura; // 보석과 눈, 손끝을 움직이는 대기 및 피격 애니메이터다.
    [SerializeField] private RectTransform _core; // 용사와 정령의 공격이 향하는 보스별 타격 지점이다.
    [SerializeField] private RectTransform _veil; // 지면과 몸통 사이를 덮는 안개다.
    private const float MistSideMargin = 32f; // 전장 양쪽 끝에서 안개를 더 그릴 폭(캔버스 단위)
    private const float RevealTime = 2.58f; // 등장 섬광과 함께 전신이 드러나는 시각(초)
    private const float ShatterTime = 0.64f; // 흑일이 부서지며 안개가 걷히는 시각(초)
    private const float IntroDuration = 6.5f; // 등장 영상과 전투곡이 공유하는 전주 길이(초)
    [SerializeField] private AudioClip _battleMusic; // 등장부터 처치 연출까지 재생할 세레네 전용곡
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.28f; // 사용자 BGM 설정을 곱하기 전 기본 음량
    [SerializeField] private AudioClip _eclipseSound; // 화면이 어두워지는 저음이다.
    [SerializeField] private AudioClip _gazeSound; // 눈을 뜰 때 울리는 소리다.
    [SerializeField] private AudioClip _dawnSound; // 전투 화면이 열리는 충격음이다.
    [SerializeField] private Image _rays; // 초상 뒤의 흑일 광선이다.
    [SerializeField] private TMP_Text _epithet; // 등장 칭호 또는 격파 후 다음 계층 안내다.
    [SerializeField] private TMP_Text _nameplate; // 등장 이름 또는 보스 격파 문구다.
    [SerializeField] private GameObject _skipLabel; // 터치로 건너뛸 수 있는 컷신에서만 보이는 안내다.
    private static readonly Color _night = new(0.03f, 0.018f, 0.068f, 1f); // 두 전장을 연결하는 암전 색이다.
    private SeleneMotion _motion; // 전투 중 초상의 대기 및 소멸 동작이다.
    private Coroutine _bannerRoutine; // 다음 계층 시작 또는 시간 초과 안내다.
    private bool _showingTimeout; // 복귀 후 훈련이나 던전에 들어갈 때 닫을 시간 초과 안내다.
    private LayerBossTitle _bossTitle; // 등장과 보스전 결과에 공유하는 명패
    private LayerBossIntro _intro; // 계층별 영상을 재생하는 공용 출력면
    private CanvasRenderer _mistRenderer; // 보스가 소멸할 때 함께 걷히는 안개의 투명도
    private Material _atmosphere; // 계층 보스들이 공유하는 전투 화면 전용 안개 머티리얼
    private float _introElapsed; // 등장 후 전투 직전까지 재생한 대기 시간
    private bool _skipRequested; // 컷신 하나에만 적용할 건너뛰기 요청이다.

    private Image _auraImage; // 대기와 피격 이펙트를 겹쳐 그릴 위치
    private Vector2 _originalClosePosition; // 세레네 눈의 원래 구도
    private Color _originalCloseColor; // 세레네 클로즈업에 적용한 어둠
    private LayerBossDefinition _boss; // 문을 연 순간 결정한 보스

    private bool IsSelene => _boss.style == LayerBossStyle.Selene;
    private AudioClip Music => _boss.music != null ? _boss.music : _battleMusic;
    private AudioClip Cue => _boss.cue != null ? _boss.cue : _gazeSound;
    public Image Portrait => _portrait;
    public bool IsShowingResult => _bannerRoutine != null;
    public Button.ButtonClickedEvent RetreatRequested => _retreatButton.onClick;
    public MonsterBackdrop Backdrop => new(_aura, _portrait, _core.position);

    /// <summary>기본 클로즈업 구도를 기억하고 초상과 안개, 명패를 준비한다.</summary>
    private void Awake()
    {
        _auraImage = _aura.GetComponent<Image>();
        _originalClosePosition = _closePortrait.rectTransform.anchoredPosition;
        _originalCloseColor = _closePortrait.color;
        PrepareAtmosphere();
        _motion = new SeleneMotion(_portrait, _auraImage, _rays);
        _bossTitle = new LayerBossTitle(_title, _epithet, _nameplate);
    }

    /// <summary>전용 안개 머티리얼을 준비하고 셰이더를 지원하지 않으면 씬의 기본 안개를 유지한다.</summary>
    private void PrepareAtmosphere()
    {
        Image mist = _veil.GetComponent<Image>();
        _mistRenderer = mist.canvasRenderer;
        Shader shader = Resources.Load<Shader>("Background/LayerBossAtmosphere");
        if (shader == null || !shader.isSupported)
        {
            return;
        }

        _atmosphere = new Material(shader);
        mist.material = _atmosphere;
    }

    /// <summary>전투 화면을 떠날 때 계층 보스용 안개 머티리얼을 해제한다.</summary>
    private void OnDestroy()
    {
        if (_atmosphere != null)
        {
            Destroy(_atmosphere);
        }
    }

    /// <summary>등장과 승리 연출을 건너뛰는 입력을 연결한다.</summary>
    private void OnEnable()
    {
        _skip.onClick.AddListener(RequestSkip);
    }

    /// <summary>비활성화 시 입력과 영상 출력을 중단하고 결과 안내를 기다리는 팝업을 해제한다.</summary>
    private void OnDisable()
    {
        if (IsShowingResult)
        {
            ResetBanner();
        }
        else
        {
            _intro?.StopVideo();
        }
        _skip.onClick.RemoveListener(RequestSkip);
    }

    /// <summary>건너뛰기 안내가 표시된 동안에만 요청을 받아 처치 직후의 연타를 걸러 낸다.</summary>
    private void RequestSkip()
    {
        if (_skipLabel.activeSelf)
        {
            _skipRequested = true;
        }
    }

    /// <summary>전투 중에만 던전 입구를 후퇴 버튼으로 교체한다.</summary>
    public void SetRetreatVisible(bool visible)
    {
        _dungeonButton.SetActive(!visible);
        _retreatButton.gameObject.SetActive(visible);
    }

    /// <summary>승리와 시간 초과, 중도 이탈 시 던전 입구와 전투 연출, 음악, HUD를 복원한다.</summary>
    public void Hide()
    {
        AudioManager.Instance?.RestoreGameMusic(Music);
        _motion.ResetPose();
        _rig.ResetPose();
        _backdrop.localScale = Vector3.one;
        _portrait.color = Color.white;
        _auraImage.color = Color.white;
        _mistRenderer.SetAlpha(1f);
        ResetBanner();
        _backdrop.gameObject.SetActive(false);
        _seconds.gameObject.SetActive(false);
        SetRetreatVisible(false);
        SetBattleHudVisible(true);
        _boss = null;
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

    /// <summary>이번 도전에 사용할 보스와 등급을 컷신과 후경에 적용한다.</summary>
    public void PrepareChallenge(LayerBossChallenge challenge)
    {
        ResetBanner();
        _boss = challenge.Boss;
        _bossTitle.SetBoss(challenge);
        PreparePortrait(challenge);
    }

    /// <summary>컷신과 전투에 같은 원화를 연결하고 보스별 피격 지점, 후광과 안개를 배치한다.</summary>
    private void PreparePortrait(LayerBossChallenge challenge)
    {
        _closePortrait.sprite = challenge.Portrait;
        _portrait.sprite = challenge.Portrait;
        _portrait.color = Color.Lerp(Color.white, challenge.RankColor, 0.24f);
        _auraImage.color = challenge.RankColor;
        if (!IsSelene)
        {
            _rig.Begin(_boss);
        }
        _line.gameObject.SetActive(false);
        _backdrop.sizeDelta = Vector2.one * _boss.size;
        _backdrop.anchoredPosition = _boss.position;
        _core.anchorMin = _core.anchorMax = _boss.target;
        _core.anchoredPosition = Vector2.zero;
        _aura.runtimeAnimatorController = _boss.monster.monsterAOC;
        _auraImage.canvasRenderer.SetAlpha(1f);
        _rays.gameObject.SetActive(IsSelene);
        SetMistBounds();
    }

    /// <summary>세레네의 안개는 원화에 맞추고 나머지 보스의 안개는 전장 양쪽 끝까지 펼친다.</summary>
    private void SetMistBounds()
    {
        if (_atmosphere == null)
        {
            return;
        }

        if (IsSelene)
        {
            _veil.anchoredPosition = Vector2.zero;
            _veil.sizeDelta = _backdrop.sizeDelta;
            return;
        }

        RectTransform battlefield = (RectTransform)_backdrop.parent;
        _veil.anchoredPosition = new Vector2(-_backdrop.anchoredPosition.x, 0f);
        _veil.sizeDelta = new Vector2(battlefield.rect.width + 2f * MistSideMargin, _backdrop.sizeDelta.y);
    }

    /// <summary>세레네는 기존 눈빛을 켜고, 다른 보스는 상징물에서 눈으로 카메라를 이동한다.</summary>
    private void UpdateCloseUp(float time)
    {
        float open = Mathf.SmoothStep(0f, 1f, (time - 0.6f) / 1.16f);
        _slit.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Lerp(0f, 780f, open));
        if (IsSelene)
        {
            _face.localScale = Vector3.one * Mathf.Lerp(1.2f, 1f, time / RevealTime);
            _eyes.alpha = Mathf.SmoothStep(0f, 1f, (time - 1.21f) / 0.34f);
            return;
        }

        float focus = Mathf.SmoothStep(0f, 1f, (time - 0.92f) / 1.03f);
        Vector2 point = Vector2.Lerp(_boss.detail, _boss.eyes, focus);
        RectTransform portrait = _closePortrait.rectTransform;
        portrait.anchoredPosition = Vector2.Scale(Vector2.one * 0.5f - point, portrait.rect.size);
        _face.localScale = Vector3.one * Mathf.Lerp(1.19f, 0.88f, focus);
        _closePortrait.color = Color.Lerp(new Color(0.44f, 0.39f, 0.5f), Color.white, open);
    }

    /// <summary>보스별로 망치, 진주, 숲, 시간 정지, 흑일의 움직임에 상징음을 맞춘다.</summary>
    private float GetIntroCueTime()
    {
        return _boss.style switch
        {
            LayerBossStyle.Nereia => 1.31f,
            LayerBossStyle.Erdanok => 1.02f,
            LayerBossStyle.Chronos => 1.69f,
            LayerBossStyle.Selene => 2.1f,
            _ => 1.27f
        };
    }

    /// <summary>출력 지연이나 디코더 오류가 발생하면 같은 시각부터 대사 없는 초상과 섬광을 표시한다.</summary>
    private bool UpdateIntroFrame(float elapsed, bool playing)
    {
        if (playing)
        {
            float opacity = Mathf.SmoothStep(1f, 0f, (elapsed - 6.18f) / 0.32f);
            if (_intro.TryShowFrame(elapsed, opacity))
            {
                _skip.image.color = new Color(0f, 0f, 0f, opacity);
                return true;
            }
            _intro.StopVideo();
        }

        _skip.image.color = Color.clear;
        if (elapsed < RevealTime)
        {
            _closeUp.SetActive(true);
            UpdateCloseUp(elapsed);
        }
        Color flash = _boss.accent;
        flash.a = Mathf.Clamp01(1f - Mathf.Abs(elapsed - RevealTime) / 0.24f);
        _flash.color = flash;
        return false;
    }

    /// <summary>건너뛰기를 먼저 열고 전용 영상과 전투곡을 시작한다. 재생 불가 시 같은 시각의 초상을 표시한다.</summary>
    public IEnumerator PlayIntro()
    {
        _skipRequested = false;
        SetBattleHudVisible(false);
        _skip.gameObject.SetActive(true);
        _skip.image.color = Color.black;
        _flash.color = Color.clear;
        _closeUp.SetActive(false);
        _closePortrait.rectTransform.anchoredPosition = _originalClosePosition;
        _closePortrait.color = _originalCloseColor;
        _eyes.alpha = 0f;
        _title.alpha = 0f;
        _introElapsed = 0f;
        _intro ??= new LayerBossIntro((RectTransform)_skip.transform);
        _intro.PrepareVideo(_boss.intro);
        while (!_skipRequested && _intro.IsPreparing)
        {
            yield return null;
        }

        bool playing = !_skipRequested && _intro.TryPlayVideo();
        if (!playing)
        {
            _intro.StopVideo();
        }
        float cueTime = GetIntroCueTime();
        bool cuePlayed = false;
        bool revealed = false;
        AudioManager.Instance?.PlayBackgroundMusic(Music, _musicVolume);
        if (IsSelene && !_skipRequested)
        {
            AudioManager.Instance?.PlaySoundEffect(_eclipseSound);
        }
        for (float t = 0f; t < IntroDuration && !_skipRequested; t += Time.deltaTime)
        {
            playing = UpdateIntroFrame(t, playing);
            if (!cuePlayed && t >= cueTime)
            {
                cuePlayed = true;
                AudioManager.Instance?.PlaySoundEffect(Cue);
            }
            if (!revealed && t >= RevealTime)
            {
                revealed = true;
                _closeUp.SetActive(false);
                _backdrop.gameObject.SetActive(true);
                if (IsSelene)
                {
                    AudioManager.Instance?.PlaySoundEffect(_dawnSound);
                }
                if (!playing)
                {
                    ScreenShakeManager.Instance.Shake();
                }
            }

            if (revealed && !IsSelene)
            {
                float settle = Mathf.SmoothStep(0f, 1f, (t - RevealTime) / 0.83f);
                _backdrop.localScale = Vector3.one * Mathf.Lerp(1.09f, 1f, settle);
                _introElapsed = t - RevealTime;
                _rig.UpdateIdle(_introElapsed);
            }
            _bossTitle.UpdateIntro(t);
            yield return null;
        }

        if (_skipRequested)
        {
            AudioManager.Instance?.SkipMusicIntro(Music, IntroDuration);
        }
        _intro.StopVideo();
        _skip.image.color = Color.clear;
        _skip.gameObject.SetActive(false);
        SetBattleHudVisible(true);
        _lastSeconds = -1;
        _seconds.gameObject.SetActive(true);
        _backdrop.gameObject.SetActive(true);
        _backdrop.localScale = Vector3.one;
        if (!revealed)
        {
            AudioManager.Instance?.PlaySoundEffect(_dawnSound);
        }
    }

    /// <summary>세레네는 첫 외형 단계로, 다른 보스는 전주에서 이어진 자세로 전투를 시작한다.</summary>
    public void BeginBattle()
    {
        if (IsSelene)
        {
            _motion.BeginBattle(0);
        }
        else
        {
            _rig.UpdateIdle(_introElapsed);
        }
    }

    /// <summary>패턴 조건과 별개로 현재 체력에 맞춰 외형과 발광을 갱신한다.</summary>
    public void UpdateHealth(double ratio)
    {
        if (IsSelene)
        {
            _motion.SetHealthPhase(ratio switch
            {
                <= 0.15d => 3,
                <= 0.40d => 2,
                <= 0.70d => 1,
                _ => 0
            });
        }
        else
        {
            _rig.SetWoundRatio((float)(1d - ratio));
        }
    }

    /// <summary>같은 시전 진행도를 각 보스의 상징물과 고유 강화 동작에 전달한다.</summary>
    public void UpdatePose(float elapsed, BossGesture gesture, float strength, bool hasHit)
    {
        if (IsSelene)
        {
            _motion.UpdatePose(elapsed, gesture, strength, hasHit);
        }
        else
        {
            _rig.UpdatePose(elapsed + _introElapsed, gesture, strength, hasHit);
        }
    }

    /// <summary>보스마다 다른 소멸을 보여 주고 잔광이 남을 때부터 건너뛰기를 허용한다.</summary>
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
            if (IsSelene)
            {
                _motion.UpdateDefeat(t);
            }
            else
            {
                _rig.UpdateDefeat(t, ShatterTime);
                _auraImage.canvasRenderer.SetAlpha(Mathf.SmoothStep(1f, 0f, (t - ShatterTime) / 0.48f));
            }
            _mistRenderer.SetAlpha(Mathf.SmoothStep(1f, 0f, (t - ShatterTime) / 0.92f));
            if (t >= 1.2f && !_skipLabel.activeSelf)
            {
                _skipLabel.SetActive(true);
            }
            if (!shattered && t >= ShatterTime)
            {
                shattered = true;
                AudioManager.Instance?.PlaySoundEffect(Cue);
                ScreenShakeManager.Instance.Shake();
            }

            float flare = Mathf.Clamp01(1f - Mathf.Abs(t - ShatterTime) / 0.17f);
            float night = Mathf.SmoothStep(0f, 1f, (t - 1.48f) / 0.6f);
            Color light = IsSelene ? new Color(1f, 0.86f, 0.55f) : _boss.accent;
            light.a = flare * 0.45f;
            _flash.color = Color.Lerp(light, _night, night);
            yield return null;
        }
    }

    /// <summary>도전 종료 전에 받은 보스 이름으로 새 계층을 알린다.</summary>
    public void ShowLayerStart(string bossName, int layer)
    {
        PrepareResultBanner();
        _bossTitle.ShowVictory(bossName, layer);
        AudioManager.Instance?.PlaySoundEffect(_dawnSound);
        _bannerRoutine = StartCoroutine(ShowResultRoutine());
    }

    /// <summary>복귀가 끝난 전장 위에서 시간 초과와 복귀 위치를 알린다.</summary>
    public void ShowTimeout(string destination)
    {
        PrepareResultBanner();
        _showingTimeout = true;
        _bossTitle.ShowTimeout(destination);
        _bannerRoutine = StartCoroutine(ShowResultRoutine());
    }

    /// <summary>새 전장 또는 훈련으로 전환할 때 남아 있는 시간 초과 안내만 닫는다.</summary>
    public void DismissTimeout()
    {
        if (_showingTimeout)
        {
            ResetBanner();
        }
    }

    /// <summary>기존 명패를 정리하고 결과 표시 중에도 전투와 계층 선택 입력을 허용한다.</summary>
    private void PrepareResultBanner()
    {
        if (IsShowingResult)
        {
            ResetBanner();
        }
        _skip.image.raycastTarget = false;
        _skipLabel.SetActive(false);
        _skip.gameObject.SetActive(true);
        _closeUp.SetActive(false);
        _flash.color = Color.clear;
    }

    /// <summary>시간 초과는 붉은 잔광으로 시작하고 격파는 기존 암전에서 이어진다.</summary>
    private IEnumerator ShowResultRoutine()
    {
        float duration = _showingTimeout ? 2.25f : 1.85f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, t / 0.32f);
            float detail = Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.28f);
            float fade = Mathf.SmoothStep(0f, 1f, (t - (duration - 0.6f)) / 0.6f);
            Color shade = _night;
            if (_showingTimeout)
            {
                shade = Color.Lerp(new Color(0.47f, 0.04f, 0.035f), _night, reveal);
                shade.a = 0.32f + 0.16f * reveal;
            }
            else
            {
                shade.a = 1f - 0.32f * reveal;
            }
            shade.a *= 1f - fade;
            _skip.image.color = shade;
            _bossTitle.UpdateResult(reveal, detail, fade);
            yield return null;
        }
        _bannerRoutine = null;
        ResetBanner();
    }

    /// <summary>진행 중인 안내를 중단하고 다음 컷신의 입력과 명패를 복원한다.</summary>
    private void ResetBanner()
    {
        _showingTimeout = false;
        _intro?.StopVideo();
        if (_bannerRoutine != null)
        {
            StopCoroutine(_bannerRoutine);
            _bannerRoutine = null;
        }
        _skip.gameObject.SetActive(false);
        _skip.image.raycastTarget = true;
        _skip.image.color = Color.clear;
        _skipLabel.SetActive(true);
        _bossTitle.ResetTitle();
    }
}
