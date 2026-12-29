using System.Collections.Generic;
using UnityEngine;
using BreakInfinity;
using DG.Tweening;

/// <summary>
/// 골드 드롭과 정산 이벤트를 구독해 동전과 획득 문구, 정산음을 함께 관리한다.
/// </summary>
public class CoinEffectManager : MonoBehaviour
{
    [SerializeField] private DropManager _dropManager; // 동전 생성과 골드 정산 이벤트를 전달한다.
    [SerializeField] private StageManager _stageManager; // 동전이 떨어질 몬스터와 지면 위치를 제공한다.
    [SerializeField] private RectTransform _dropPoint; // 일반 몬스터의 초기 배치에서 동전 착지 높이를 정하는 기준점이다.
    [SerializeField, Range(0f, 1f)] private float _spawnHeightRatio = 0.5f; // 몬스터 영역의 아래부터 위까지 중 동전이 생성될 높이 비율이다.
    [SerializeField] private RectTransform _collectionTarget; // 같은 캔버스에 있는 플레이어의 흡수 위치다.
    [SerializeField] private RectTransform _hudGoldText; // 정산 시 잠시 확대할 상단 보유 골드 숫자다.
    [SerializeField, Min(1)] private int _maxGroundCoins = 32; // 골드 누적량과 별개로 표시할 바닥 동전의 최대 수다.
    [SerializeField, Min(0f)] private float _collectionStagger = 0.015f; // 동전이 차례로 흡수되기 시작하는 간격이다.

    private readonly object _settlementGroup = new(); // 진행 중인 동전 흡수를 함께 종료할 트윈 식별자다.
    private GoldGainText _gainText; // 연속 정산 동안 재사용하는 획득 표시 한 개다.
    private float _groundOffsetY; // 전투 패널 지면선과 동전 중심 사이의 높이 차이다.
    private readonly Queue<CoinEffect> _groundCoins = new(); // 정산 전 동전을 드롭 순서대로 보관해 가장 오래된 동전부터 재사용한다.

    /// <summary>
    /// 골드가 떨어지거나 정산될 때 동전 연출을 재생하도록 연결한다.
    /// </summary>
    private void OnEnable()
    {
        if (_dropManager != null)
        {
            _dropManager.OnGoldDropped += HandleGoldDropped;
            _dropManager.OnGoldSettled += HandleGoldSettled;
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

    /// <summary>현재 몬스터에서 지면으로 동전을 떨어뜨린다. 표시 한도에 도달하면 가장 오래된 동전으로 드롭을 다시 재생한다.</summary>
    private void HandleGoldDropped()
    {
        if (_dropPoint == null || _collectionTarget == null || _maxGroundCoins <= 0)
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
        CoinEffect coin = _groundCoins.Count >= _maxGroundCoins ? _groundCoins.Dequeue() : null;
        if (coin == null)
        {
            coin = poolManager.Get<CoinEffect>();
        }

        coin.PlayDrop(spawnPosition, groundPosition);
        _groundCoins.Enqueue(coin);
    }

    /// <summary>동전을 드롭 순서대로 흡수하고 첫 동전의 도착에 획득 표시를 맞춘다. 무연출 정산은 남은 표시만 정리한다.</summary>
    private void HandleGoldSettled(BigDouble amount, GoldSettlementMode mode)
    {
        if (mode == GoldSettlementMode.Silent)
        {
            ClearSettlementEffects();
            return;
        }

        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.GoldCollect);
        float arrivalDelay = 0f;
        int index = 0;
        while (_groundCoins.Count > 0)
        {
            CoinEffect coin = _groundCoins.Dequeue();
            if (coin != null)
            {
                if (index == 0)
                {
                    arrivalDelay = coin.CollectionDuration;
                }
                coin.PlayCollection(_collectionTarget, index * _collectionStagger, _settlementGroup);
                index++;
            }
        }
        ShowGoldGainText(amount, arrivalDelay);
    }

    /// <summary>용사 위 획득액과 상단 잔액 강조를 첫 동전의 도착에 맞춘다.</summary>
    private void ShowGoldGainText(BigDouble amount, float arrivalDelay)
    {
        if (_collectionTarget == null)
        {
            return;
        }
        if (_gainText == null)
        {
            _gainText = PoolManager.Instance.Get<GoldGainText>();
        }
        _gainText.SetText(amount, _collectionTarget, _hudGoldText, arrivalDelay);
    }

    /// <summary>정산 연출이 끝나면 상단 숫자 크기를 복원하고 문구를 반환한다.</summary>
    private void Update()
    {
        if (_gainText != null && Time.deltaTime > 0f && !_gainText.AdvanceAnimation(Time.deltaTime))
        {
            ReturnGoldGainText();
        }
    }

    /// <summary>씬 종료 중 풀이 먼저 사라져도 진행 중이던 획득 표시를 정리한다.</summary>
    private void ReturnGoldGainText()
    {
        if (_gainText == null)
        {
            return;
        }
        PoolManager pool = PoolManager.Instance;
        if (pool != null)
        {
            pool.Return(_gainText);
        }
        else
        {
            _gainText.OnReturnToPool();
        }
        _gainText = null;
    }

    /// <summary>흡수 중인 동전은 완료 콜백으로, 획득 문구와 바닥 동전은 직접 풀에 반환한다.</summary>
    private void ClearSettlementEffects()
    {
        ReturnGoldGainText();
        // 일시정지 중에도 대기 시간이 남은 흡수 연출까지 즉시 완료한다.
        DOTween.Complete(_settlementGroup);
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

    /// <summary>이벤트 구독을 해제하고 바닥 동전과 진행 중인 정산 연출을 정리한다.</summary>
    private void OnDisable()
    {
        if (_dropManager != null)
        {
            _dropManager.OnGoldDropped -= HandleGoldDropped;
            _dropManager.OnGoldSettled -= HandleGoldSettled;
        }

        ClearSettlementEffects();
    }
}
