using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>계층 보스 영상의 출력 크기와 디코더 수명을 관리한다. 명패와 입력은 기존 컷신 UI를 쓴다.</summary>
public sealed class LayerBossIntro
{
    private const float PrepareLimit = 1.5f; // 영상 준비를 기다리는 최대 시간(초)
    private const float FrameLimit = 0.75f; // 영상 지연 시 실시간 초상으로 전환할 기준(초)
    private readonly VideoPlayer _player; // 도전마다 해당 보스의 무음 영상만 연결한다.
    private readonly RawImage _screen; // 플레이어가 제공하는 텍스처를 명패 아래에 표시한다.
    private float _deadline; // 준비가 끝나지 않아도 도전을 계속할 시각
    private bool _failed; // 디코더 오류가 난 도전에서는 다시 재생하지 않는다.

    public bool IsPreparing => !_failed && !_player.isPrepared && Time.realtimeSinceStartup < _deadline;

    /// <summary>동영상 크기에 맞춰 조절할 출력면 하나를 기존 건너뛰기 버튼 안쪽에 준비한다.</summary>
    public LayerBossIntro(RectTransform parent)
    {
        GameObject surface = new GameObject("LayerBossIntro", typeof(RectTransform), typeof(RawImage));
        surface.layer = parent.gameObject.layer;
        _screen = surface.GetComponent<RawImage>();
        _screen.raycastTarget = false;
        _screen.enabled = false;
        _screen.rectTransform.SetParent(parent, false);
        _screen.rectTransform.SetAsFirstSibling();

        _player = surface.AddComponent<VideoPlayer>();
        _player.playOnAwake = false;
        _player.renderMode = VideoRenderMode.APIOnly;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.timeUpdateMode = VideoTimeUpdateMode.GameTime;
        _player.isLooping = false;
        _player.errorReceived += HandlePlaybackError;
    }

    /// <summary>부모 영역 안에 원본 전체가 들어오도록 비율을 유지하고 첫 프레임을 준비한다.</summary>
    public void PrepareVideo(VideoClip clip)
    {
        _failed = clip == null || clip.width == 0 || clip.height == 0;
        if (_failed)
        {
            return;
        }

        Rect viewport = ((RectTransform)_screen.transform.parent).rect;
        Vector2 size = new Vector2(clip.width, clip.height);
        _screen.rectTransform.sizeDelta = size * Mathf.Min(viewport.width / size.x, viewport.height / size.y);
        _deadline = Time.realtimeSinceStartup + PrepareLimit;
        _player.clip = clip;
        _player.Prepare();
    }

    /// <summary>준비된 영상만 전투곡과 같은 프레임에서 재생한다.</summary>
    public bool TryPlayVideo()
    {
        if (_failed || !_player.isPrepared)
        {
            return false;
        }

        _player.Play();
        return !_failed;
    }

    /// <summary>현재 프레임을 표시하고 영상이 멈추거나 늦어지면 대체 연출을 요청한다.</summary>
    public bool TryShowFrame(float elapsed, float opacity)
    {
        if (_failed || elapsed - Mathf.Max(0f, (float)_player.time) > FrameLimit)
        {
            return false;
        }

        _screen.texture = _player.texture;
        _screen.enabled = _screen.texture != null && _player.frame >= 0;
        _screen.color = new Color(1f, 1f, 1f, opacity);
        return _screen.enabled || elapsed < FrameLimit;
    }

    /// <summary>건너뛰기와 강제 종료를 포함해 도전이 끝나면 출력과 디코더를 함께 비운다.</summary>
    public void StopVideo()
    {
        if (_player == null || _player.clip == null)
        {
            return;
        }

        _screen.enabled = false;
        _screen.texture = null;
        _player.Stop();
        _player.clip = null;
    }

    /// <summary>해당 영상의 재생 실패를 기록하고 다음 갱신에서 초상으로 전환한다.</summary>
    private void HandlePlaybackError(VideoPlayer player, string message)
    {
        _failed = true;
        Debug.LogWarning($"계층 보스 영상 재생 실패 ({player.clip}) {message}", player);
    }
}
