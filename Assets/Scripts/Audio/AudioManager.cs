using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : SingleTon<AudioManager>
{
    public float BgmVolume => _userBgmVolume;
    public float SfxVolume => _sfxSource.volume;
    public bool IsMuted => _bgmSource.mute;

    [Header("Audio Source")]
    [SerializeField] private AudioSource _bgmSource;
    [SerializeField] private AudioSource _sfxSource;
    private float _userBgmVolume = 1f; // 씬 이동 중 유지할 사용자 배경음 슬라이더 값이다.
    private float _sceneBgmVolume = 1f; // 현재 씬에 설정된 배경음 기본 볼륨이다.

    private SoundEffectCatalog _soundEffects; // 게임 효과음 클립 설정이다.
    private float _nextAttackImpactTime; // 기본 공격 소리의 다음 재생 가능 시각이다.
    [SerializeField, Min(0f)] private float _attackImpactInterval = 0.08f; // 기본 공격 소리의 최소 재생 간격이다.

    [Header("Lobby BGM")]
    [SerializeField] private AudioClip _lobbyBGM;
    [SerializeField, Range(0f, 1f)] private float _lobbyVolume = 0.5f;

    [Header("Game BGM")]
    [SerializeField] private AudioClip _gameBGM;
    [SerializeField, Range(0f, 1f)] private float _gameVolume = 0.3f;

    /// <summary>첫 씬의 UI가 활성화되기 전에 배경음과 효과음 소스가 연결된 공용 프리팹을 생성한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateManager()
    {
        if (Instance != null)
        {
            return;
        }

        GameObject prefab = Resources.Load<GameObject>("Audio/AudioManager");
        if (prefab == null || !prefab.TryGetComponent<AudioManager>(out _))
        {
            Debug.LogError("Resources/Audio/AudioManager 프리팹과 AudioManager 컴포넌트를 확인하세요.");
            return;
        }

        Instantiate(prefab).name = nameof(AudioManager);
    }

    /// <summary>대표 인스턴스에 효과음 설정을 연결하고 첫 씬부터 배경음 변경을 구독한다.</summary>
    protected override void Awake()
    {
        base.Awake();

        if (Instance != this)
        {
            return;
        }

        _soundEffects = Resources.Load<SoundEffectCatalog>("Audio/SoundEffectCatalog");
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>씬 로드 알림 구독과 싱글톤 참조를 해제한다.</summary>
    protected override void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        base.OnDestroy();
    }

    /// <summary>
    /// 로비와 전투의 배경 음악을 선택하고 훈련에서 실전까지 같은 곡을 사용한다.
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        switch (scene.name)
        {
            case "Lobby":
                PlayBackgroundMusic(_lobbyBGM, _lobbyVolume);
                break;

            case "TutorialScene":
            case "GameScene":
                PlayBackgroundMusic(_gameBGM, _gameVolume);
                break;
        }
    }

    /// <summary>
    /// 전달받은 효과음을 한 번 재생한다.
    /// </summary>
    public void PlaySoundEffect(AudioClip sfx)
    {
        if (sfx == null || _sfxSource == null)
        {
            return;
        }

        _sfxSource.PlayOneShot(sfx);
    }

    /// <summary>대상 전용음과 기본 타격음에 같은 연타 간격을 적용한다.</summary>
    public void PlayAttackImpact(AudioClip impact)
    {
        if (Time.unscaledTime < _nextAttackImpactTime)
        {
            return;
        }

        if (impact == null || _sfxSource == null)
        {
            return;
        }

        _nextAttackImpactTime = Time.unscaledTime + _attackImpactInterval;
        PlaySoundEffect(impact);
    }

    /// <summary>
    /// 카탈로그의 효과음을 재생하며 기본 타격음은 전용음과 같은 재생 간격을 사용한다.
    /// </summary>
    public void PlaySoundEffect(SoundEffectId id)
    {
        if (_soundEffects == null)
        {
            return;
        }

        AudioClip clip = _soundEffects.GetClip(id);
        if (clip == null || _sfxSource == null)
        {
            return;
        }

        if (id == SoundEffectId.AttackImpact)
        {
            PlayAttackImpact(clip);
            return;
        }

        PlaySoundEffect(clip);
    }

    /// <summary>
    /// 씬 기본 볼륨에 사용자 설정을 반영하고 배경 음악을 재생한다.
    /// </summary>
    public void PlayBackgroundMusic(AudioClip bgm, float volume)
    {
        if (bgm == null)
        {
            return;
        }

        _sceneBgmVolume = Mathf.Clamp01(volume);
        _bgmSource.volume = _sceneBgmVolume * _userBgmVolume;

        if (_bgmSource.clip == bgm && _bgmSource.isPlaying)
        {
            return;
        }

        _bgmSource.Stop();
        _bgmSource.clip = bgm;
        _bgmSource.loop = true;
        _bgmSource.Play();
    }

    /// <summary>연출을 건너뛰면 같은 곡을 재시작하지 않고 전주가 끝나는 위치로 이동한다.</summary>
    public void SkipMusicIntro(AudioClip clip, float introSeconds)
    {
        if (clip != null && _bgmSource.clip == clip && _bgmSource.time < introSeconds && introSeconds < clip.length)
        {
            _bgmSource.time = introSeconds;
        }
    }

    /// <summary>전용 음악이 계속 재생 중인 경우에만 일반 전투 음악과 기본 음량을 복구한다.</summary>
    public void RestoreGameMusic(AudioClip battleMusic)
    {
        if (battleMusic != null && _bgmSource.clip == battleMusic)
        {
            PlayBackgroundMusic(_gameBGM, _gameVolume);
        }
    }

    /// <summary>씬별 배경음 배율과 사용자 음량을 유지하면서 배경음과 효과음 출력을 함께 전환한다.</summary>
    public void SetMuted(bool muted)
    {
        _bgmSource.mute = muted;
        _sfxSource.mute = muted;
    }

    /// <summary>배경음 슬라이더 값을 유지하고 현재 씬의 기본 볼륨에 곱해 적용한다.</summary>
    public void SetBgmVolume(float volume)
    {
        _userBgmVolume = Mathf.Clamp01(volume);
        _bgmSource.volume = _sceneBgmVolume * _userBgmVolume;
    }

    public void SetSfxVolume(float volume)
    {
        _sfxSource.volume = Mathf.Clamp01(volume);
    }
}
