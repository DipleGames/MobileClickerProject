using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 골드 드롭과 정산 이벤트를 구독해 바닥 동전 생성 및 플레이어 흡수 연출을 담당한다.
/// </summary>
public class CoinEffectManager : MonoBehaviour
{
    [SerializeField] private DropManager _dropManager; // 임시 골드 드롭 이벤트를 전달하는 매니저다.
    [SerializeField] private StageManager _stageManager; // 골드 정산 이벤트를 전달하는 매니저다.
    [SerializeField] private RectTransform _dropPoint; // 일반 몬스터의 초기 배치에서 동전 착지 높이를 정하는 기준점이다.
    [SerializeField, Range(0f, 1f)] private float _spawnHeightRatio = 0.5f; // 몬스터 영역의 아래부터 위까지 중 동전이 생성될 높이 비율이다.
    [SerializeField] private RectTransform _collectionTarget; // 같은 캔버스에 있는 플레이어의 흡수 위치다.
    [SerializeField, Min(1)] private int _maxGroundCoins = 32; // 골드 누적량과 별개로 표시할 바닥 동전의 최대 수다.
    [SerializeField, Min(0f)] private float _collectionStagger = 0.015f; // 동전이 차례로 흡수되기 시작하는 간격이다.

    private float _groundOffsetY; // 전투 패널 지면선과 동전 중심 사이의 높이 차이다.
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

    /// <summary>후경 보스의 조준점으로 몬스터가 이동하기 전에 씬의 착지 높이를 지면 기준으로 기억한다.</summary>
    private void Start()
    {
        if (_dropPoint == null || _stageManager == null || _stageManager.CurrentMonster == null)
        {
            return;
        }

        Monster monster = _stageManager.CurrentMonster;
        Vector3 offset = _dropPoint.TransformPoint(_dropPoint.rect.center) - monster.GroundPoint;
        _groundOffsetY = monster.transform.parent.InverseTransformVector(offset).y;
    }

    /// <summary>동전은 현재 몬스터에서 튀어나오고 착지 높이는 몬스터의 이동과 무관하게 지면을 따른다.</summary>
    private void HandleGoldDropped()
    {
        if (_dropPoint == null || _collectionTarget == null || _groundCoins.Count >= _maxGroundCoins)
        {
            return;
        }

        if (_stageManager == null || _stageManager.CurrentMonster == null)
        {
            return;
        }

        PoolManager poolManager = PoolManager.Instance;
        if (poolManager == null || !poolManager.HasPool<CoinEffect>())
        {
            return;
        }

        Monster monster = _stageManager.CurrentMonster;
        RectTransform monsterRect = (RectTransform)monster.transform;
        Rect bounds = monsterRect.rect;
        Vector3 spawnPosition = monsterRect.TransformPoint(new Vector3(bounds.center.x, Mathf.Lerp(bounds.yMin, bounds.yMax, _spawnHeightRatio), 0f));
        Vector3 groundPosition = _dropPoint.TransformPoint(_dropPoint.rect.center);
        groundPosition.y = monster.GroundPoint.y + monsterRect.parent.TransformVector(Vector3.up * _groundOffsetY).y;
        CoinEffect coin = poolManager.Get<CoinEffect>();
        coin.PlayDrop(spawnPosition, groundPosition);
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
