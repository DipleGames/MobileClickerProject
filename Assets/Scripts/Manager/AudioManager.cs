using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : SingleTon<AudioManager>
{
    [Header("Audio Source")]
    [SerializeField] private AudioSource _bgmSource;
    [SerializeField] private AudioSource _sfxSource;

    [Header("Lobby BGM")]
    [SerializeField] private AudioClip _lobbyBGM;
    [SerializeField, Range(0f, 1f)] private float _lobbyVolume = 0.5f;

    [Header("Game BGM")]
    [SerializeField] private AudioClip _gameBGM;
    [SerializeField, Range(0f, 1f)] private float _gameVolume = 0.3f;

    protected override void Awake()
    {
        base.Awake();

        if (Instance != this) return;

        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// 씬에 맞는 배경 음악과 볼륨을 적용한다.
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        switch (scene.name)
        {
            case "Lobby":
                PlayBackgroundMusic(_lobbyBGM, _lobbyVolume);
                break;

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
        if (sfx == null) return;

        _sfxSource.PlayOneShot(sfx);
    }

    /// <summary>
    /// 배경 음악과 볼륨을 변경하고 재생한다.
    /// </summary>
    public void PlayBackgroundMusic(AudioClip bgm, float volume)
    {
        if (bgm == null) return;

        _bgmSource.volume = Mathf.Clamp01(volume);

        if (_bgmSource.clip == bgm && _bgmSource.isPlaying)
            return;

        _bgmSource.Stop();
        _bgmSource.clip = bgm;
        _bgmSource.loop = true;
        _bgmSource.Play();
    }
}