using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VolumeView : MonoBehaviour
{
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _bgmPercent; // 일시정지 창의 배경음 비율 표시다.
    [SerializeField] private TMP_Text _sfxPercent; // 일시정지 창의 효과음 비율 표시다.

    [SerializeField] private Button _muteButton; // 두 음원을 함께 끄거나 다시 켜는 공용 스피커 버튼이다.
    [SerializeField] private GameObject _muteMark; // 음소거 상태에서 스피커 위에 표시할 빗금이다.

    private AudioManager _audioManager; // 슬라이더 이벤트를 연결한 오디오 매니저다.

    /// <summary>설정 화면이 열릴 때 공용 음소거 상태와 음량을 표시하고 스피커 버튼과 두 슬라이더의 변경을 연결한다.</summary>
    private void OnEnable()
    {
        _audioManager = AudioManager.Instance;
        if (_audioManager == null || _bgmSlider == null || _sfxSlider == null || _muteButton == null || _muteMark == null)
        {
            Debug.LogError("오디오 매니저와 음량 슬라이더, 음소거 버튼 연결을 확인하세요.", this);
            return;
        }

        _muteMark.SetActive(_audioManager.IsMuted);
        _muteButton.onClick.AddListener(ToggleMute);
        _bgmSlider.SetValueWithoutNotify(_audioManager.BgmVolume);
        _sfxSlider.SetValueWithoutNotify(_audioManager.SfxVolume);
        _bgmSlider.onValueChanged.AddListener(_audioManager.SetBgmVolume);
        _sfxSlider.onValueChanged.AddListener(_audioManager.SetSfxVolume);
        if (_bgmPercent != null && _sfxPercent != null)
        {
            _bgmSlider.onValueChanged.AddListener(UpdateBgmPercent);
            _sfxSlider.onValueChanged.AddListener(UpdateSfxPercent);
            UpdateBgmPercent(_bgmSlider.value);
            UpdateSfxPercent(_sfxSlider.value);
        }
    }

    /// <summary>두 슬라이더의 설정값을 바꾸지 않고 전체 음소거와 스피커 표시를 전환한다.</summary>
    private void ToggleMute()
    {
        _audioManager.SetMuted(!_audioManager.IsMuted);
        _muteMark.SetActive(_audioManager.IsMuted);
    }

    /// <summary>배경음 슬라이더의 사용자 설정을 정수 백분율로 표시한다.</summary>
    private void UpdateBgmPercent(float value)
    {
        _bgmPercent.SetText("{0}%", Mathf.Round(value * 100f));
    }

    /// <summary>효과음 슬라이더의 사용자 설정을 정수 백분율로 표시한다.</summary>
    private void UpdateSfxPercent(float value)
    {
        _sfxPercent.SetText("{0}%", Mathf.Round(value * 100f));
    }

    /// <summary>설정 화면이 닫히면 음소거 버튼과 음량 변경 및 비율 표시 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_muteButton != null)
        {
            _muteButton.onClick.RemoveListener(ToggleMute);
        }
        if (_audioManager == null)
        {
            return;
        }

        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.RemoveListener(UpdateBgmPercent);
            _bgmSlider.onValueChanged.RemoveListener(_audioManager.SetBgmVolume);
        }
        if (_sfxSlider != null)
        {
            _sfxSlider.onValueChanged.RemoveListener(UpdateSfxPercent);
            _sfxSlider.onValueChanged.RemoveListener(_audioManager.SetSfxVolume);
        }
        _audioManager = null;
    }
}
