using UnityEngine;
using UnityEngine.UI;

public class BasicAttackImpact : MonoBehaviour, IPoolable
{
    [SerializeField] private Image _image; // 검기 적중 프레임을 표시하는 UI 이미지다.
    [SerializeField] private Sprite[] _frames; // 섬광부터 파편이 사라질 때까지의 순서다.
    [SerializeField, Min(1)] private int _framesPerSecond = 32; // 게임 시간 1초에 표시할 프레임 수다.

    private float _startTime; // 이번 적중 연출을 시작한 게임 시각이다.
    private int _frameIndex; // 현재 표시하는 프레임 번호다.

    /// <summary>발사 시 검기의 분노색을 모든 적중 프레임에 적용하고 도착 위치에서 첫 섬광을 표시한다.</summary>
    public void PlayImpact(Vector3 worldPosition, Color slashColor, float scale = 1f)
    {
        _image.color = slashColor;
        _image.rectTransform.localScale = Vector3.one * scale;
        _image.rectTransform.position = worldPosition;
        _startTime = Time.time;
        _frameIndex = 0;
        _image.sprite = _frames[0];
    }

    /// <summary>경과 시간에 맞춰 파편 프레임을 바꾸고 마지막 프레임이 끝나면 풀에 반환한다.</summary>
    private void Update()
    {
        int nextFrame = Mathf.FloorToInt((Time.time - _startTime) * _framesPerSecond);
        if (nextFrame >= _frames.Length)
        {
            PoolManager.Instance.Return(this);
            return;
        }

        if (nextFrame != _frameIndex)
        {
            _frameIndex = nextFrame;
            _image.sprite = _frames[nextFrame];
        }
    }

    /// <summary>풀에서 꺼낸 임팩트를 활성화한다.</summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    /// <summary>임팩트를 비활성화해 프레임 갱신을 중단한다.</summary>
    public void OnReturnToPool()
    {
        gameObject.SetActive(false);
    }
}
