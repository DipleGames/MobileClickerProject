using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 골드 드롭과 정산 이벤트를 구독해 바닥 동전 생성 및 플레이어 흡수 연출을 담당한다.
/// </summary>
public class CoinEffectManager : MonoBehaviour
{
    [SerializeField] private DropManager _dropManager; // 임시 골드 드롭 이벤트를 전달하는 매니저다.
    [SerializeField] private StageManager _stageManager; // 골드 정산 이벤트를 전달하는 매니저다.
    [SerializeField] private RectTransform _dropPoint; // 전투 캔버스에서 동전이 쌓일 바닥 위치다.
    [SerializeField] private RectTransform _collectionTarget; // 같은 캔버스에 있는 플레이어의 흡수 위치다.
    [SerializeField, Min(1)] private int _maxGroundCoins = 32; // 골드 누적량과 별개로 표시할 바닥 동전의 최대 수다.
    [SerializeField, Min(0f)] private float _collectionStagger = 0.015f; // 동전이 차례로 흡수되기 시작하는 간격이다.

    private readonly List<CoinEffect> _groundCoins = new(); // 현재 정산을 기다리는 바닥 동전이다.

    /// <summary>
    /// 에디터에서 연결한 매니저들의 드롭과 정산 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_dropManager != null)
        {
            _dropManager.OnGoldDropped += HandleGoldDropped;
        }
        if (_stageManager != null)
        {
            _stageManager.OnGoldSettled += HandleGoldSettled;
        }
    }

    /// <summary>
    /// 동전 풀이 연결되어 있으면 드롭 위치에 동전을 꺼내 바닥에 쌓는다.
    /// </summary>
    private void HandleGoldDropped()
    {
        if (_dropPoint == null || _collectionTarget == null || _groundCoins.Count >= _maxGroundCoins)
        {
            return;
        }

        PoolManager poolManager = PoolManager.Instance;
        if (poolManager == null || !poolManager.HasPool<CoinEffect>())
        {
            return;
        }

        CoinEffect coin = poolManager.Get<CoinEffect>();
        coin.PlayDrop(_dropPoint.TransformPoint(_dropPoint.rect.center));
        _groundCoins.Add(coin);
    }

    /// <summary>
    /// 정산된 바닥 동전만 플레이어에게 흡수시키고 다음 몬스터의 동전 목록을 준비한다.
    /// </summary>
    private void HandleGoldSettled()
    {
        for (int i = 0; i < _groundCoins.Count; i++)
        {
            CoinEffect coin = _groundCoins[i];
            if (coin != null)
            {
                coin.PlayCollection(_collectionTarget, i * _collectionStagger);
            }
        }
        _groundCoins.Clear();
    }

    /// <summary>
    /// 이벤트 구독을 해제하고 아직 바닥에 남은 동전을 풀에 반환한다.
    /// </summary>
    private void OnDisable()
    {
        if (_dropManager != null)
        {
            _dropManager.OnGoldDropped -= HandleGoldDropped;
        }
        if (_stageManager != null)
        {
            _stageManager.OnGoldSettled -= HandleGoldSettled;
        }

        PoolManager poolManager = PoolManager.Instance;
        foreach (CoinEffect coin in _groundCoins)
        {
            if (coin != null && poolManager != null)
            {
                poolManager.Return(coin);
            }
        }
        _groundCoins.Clear();
    }
}
