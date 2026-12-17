using UnityEngine;
using UnityEngine.UI;

public class VolumeView : MonoBehaviour
{
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _sfxSlider;

    private AudioManager _audioManager; // 슬라이더 이벤트를 연결한 오디오 매니저다.

    /// <summary>설정 화면이 열릴 때 현재 음량을 표시하고 두 슬라이더의 변경을 연결한다.</summary>
    private void OnEnable()
    {
        _audioManager = AudioManager.Instance;
        if (_audioManager == null || _bgmSlider == null || _sfxSlider == null)
        {
            Debug.LogError("오디오 매니저와 배경음·효과음 슬라이더 연결을 확인하세요.", this);
            return;
        }

        _bgmSlider.SetValueWithoutNotify(_audioManager.BgmVolume);
        _sfxSlider.SetValueWithoutNotify(_audioManager.SfxVolume);
        _bgmSlider.onValueChanged.AddListener(_audioManager.SetBgmVolume);
        _sfxSlider.onValueChanged.AddListener(_audioManager.SetSfxVolume);
    }

    /// <summary>설정 화면이 닫히면 처음 연결한 매니저의 음량 변경 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_audioManager == null)
        {
            return;
        }

        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.RemoveListener(_audioManager.SetBgmVolume);
        }
        if (_sfxSlider != null)
        {
            _sfxSlider.onValueChanged.RemoveListener(_audioManager.SetSfxVolume);
        }
        _audioManager = null;
    }
}
