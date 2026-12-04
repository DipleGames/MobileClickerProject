using UnityEngine;

public class AudioManager : SingleTon<AudioManager>
{
    [SerializeField] private AudioSource _bgmSource;
    [SerializeField] private AudioSource _sfxSource;

    /// <summary>
    /// 게임 시작 시 배경 음악을 재생한다.
    /// </summary>
    void Start()
    {
        PlayBackgroundMusic();
    }

    /// <summary>
    /// 전달받은 효과음을 한 번 재생한다.
    /// </summary>
    public void PlaySoundEffect(AudioClip sfx)
    {
        _sfxSource.PlayOneShot(sfx);
    }

    /// <summary>
    /// 연결된 오디오 소스로 배경 음악을 재생한다.
    /// </summary>
    public void PlayBackgroundMusic()
    {
        _bgmSource.Play();
    }
}
