using UnityEngine;
using UnityEngine.UI;

public class VolumeView : MonoBehaviour
{
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _sfxSlider;

    private void Start()
    {
        _bgmSlider.SetValueWithoutNotify(AudioManager.Instance.BgmVolume);
        _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);

        _bgmSlider.onValueChanged.AddListener(HandleBgmVolumeChanged);
        _sfxSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
    }

    private void OnDestroy()
    {
        _bgmSlider.onValueChanged.RemoveListener(HandleBgmVolumeChanged);
        _sfxSlider.onValueChanged.RemoveListener(HandleSfxVolumeChanged);
    }

    private void HandleBgmVolumeChanged(float volume)
    {
        AudioManager.Instance.SetBgmVolume(volume);
    }

    private void HandleSfxVolumeChanged(float volume)
    {
        AudioManager.Instance.SetSfxVolume(volume);
    }
}