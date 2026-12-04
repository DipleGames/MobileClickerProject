using DG.Tweening;
using UnityEngine;

/// <summary>
/// 풀에서 재사용되며 드롭, 대기 중 상하 움직임과 플레이어 흡수를 재생하는 동전이다.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CoinEffect : MonoBehaviour, IPoolable
{
    [SerializeField, Min(0f)] private float _spreadDistance = 80f; // 부모 UI 좌표계에서 바닥에 흩어지는 가로 범위다.
    [SerializeField, Min(0f)] private float _jumpHeight = 45f; // 드롭 시 바닥 위로 튀어 오르는 높이다.
    [SerializeField, Min(0.01f)] private float _dropDuration = 0.25f; // 바닥에 내려앉는 시간이다.
    [SerializeField, Min(0f)] private float _idleFloatHeight = 4f; // 내려앉은 위치에서 대기 중 위로 떠오르는 높이다.
    [SerializeField, Min(0.01f)] private float _idleFloatDuration = 0.6f; // 대기 중 위나 아래로 편도 이동하는 기본 시간이다.
    [SerializeField, Min(0.01f)] private float _collectionDuration = 0.4f; // 플레이어에게 가속하며 빨려 들어가는 시간이다.

    private RectTransform _rect; // 동전의 위치와 크기를 조절한다.
    private Vector3 _baseScale; // 풀에서 다시 꺼낼 때 복원할 프리팹의 크기다.
    private Sequence _sequence; // 현재 드롭 또는 흡수 연출이다.
    private Tween _idleTween; // 정산 전 상하로 반복 움직이는 대기 연출이다.

    /// <summary>
    /// 동전의 UI 트랜스폼과 에디터에서 정한 기본 크기를 저장한다.
    /// </summary>
    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _baseScale = _rect.localScale;
    }

    /// <summary>
    /// 바닥 위치에서 가로로 흩어지며 내려앉은 뒤 상하로 움직이며 정산을 기다린다.
    /// </summary>
    public void PlayDrop(Vector3 groundPosition)
    {
        _sequence?.Kill();
        StopIdleMotion();
        _rect.position = groundPosition;
        Vector3 landingPosition = _rect.localPosition;
        landingPosition.x += Random.Range(-_spreadDistance, _spreadDistance);

        _sequence = _rect.DOLocalJump(landingPosition, _jumpHeight, 1, _dropDuration).SetLink(gameObject);
        _sequence.OnComplete(PlayIdleMotion);
    }

    /// <summary>
    /// 착지 위치 위로 작게 떠올랐다 내려오는 동작을 동전마다 조금 다른 속도로 반복한다.
    /// </summary>
    private void PlayIdleMotion()
    {
        StopIdleMotion();
        if (_idleFloatHeight <= 0f)
        {
            return;
        }

        float duration = _idleFloatDuration * Random.Range(0.85f, 1.15f);
        _idleTween = _rect.DOLocalMoveY(_rect.localPosition.y + _idleFloatHeight, duration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    /// <summary>
    /// 현재 위치를 유지한 채 대기 움직임을 종료해 드롭이나 흡수 동작과 겹치지 않게 한다.
    /// </summary>
    private void StopIdleMotion()
    {
        _idleTween?.Kill();
        _idleTween = null;
    }

    /// <summary>
    /// 정산 시 플레이어의 현재 위치를 따라 가속 이동하고 작아진 뒤 풀로 돌아간다.
    /// </summary>
    public void PlayCollection(RectTransform target, float delay)
    {
        _sequence?.Kill();
        StopIdleMotion();
        if (target == null)
        {
            ReturnToPool();
            return;
        }

        Vector3 startPosition = _rect.position;
        float progress = 0f;
        _sequence = DOTween.Sequence().SetLink(gameObject);
        _sequence.AppendInterval(delay);
        _sequence.Append(DOTween.To(() => progress, value =>
        {
            progress = value;
            if (target == null)
            {
                ReturnToPool();
                return;
            }
            Vector3 targetPosition = target.TransformPoint(target.rect.center);
            _rect.position = Vector3.Lerp(startPosition, targetPosition, value);
        }, 1f, _collectionDuration).SetEase(Ease.InCubic));
        _sequence.Join(_rect.DOScale(_baseScale * 0.15f, _collectionDuration).SetEase(Ease.InCubic));
        _sequence.OnComplete(ReturnToPool);
    }

    /// <summary>
    /// 풀의 존재를 확인해 연출이 끝난 동전을 반환하거나 비활성화한다.
    /// </summary>
    private void ReturnToPool()
    {
        PoolManager poolManager = PoolManager.Instance;
        if (poolManager != null)
        {
            poolManager.Return(this);
        }
        else
        {
            OnReturnToPool();
        }
    }

    /// <summary>
    /// 풀에서 꺼낸 동전을 활성화하고 기본 크기로 복원한다.
    /// </summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
        _rect.localScale = _baseScale;
    }

    /// <summary>
    /// 드롭·대기·흡수 DOTween 연출을 모두 중단하고 동전을 비활성화한다.
    /// </summary>
    public void OnReturnToPool()
    {
        _sequence?.Kill();
        _sequence = null;
        StopIdleMotion();
        gameObject.SetActive(false);
    }
}
