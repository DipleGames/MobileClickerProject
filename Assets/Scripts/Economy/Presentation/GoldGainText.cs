using BreakInfinity;
using TMPro;
using UnityEngine;
using DG.Tweening;

public class GoldGainText : MonoBehaviour, IPoolable
{
    [SerializeField] private TextMeshProUGUI _text; // 이번 정산에서 획득한 골드 표시다.

    private Sequence _sequence; // 골드 획득 문구를 띄우고 사라지게 하는 연출이다.

    /// <summary>
    /// 골드 획득량을 동전과 같은 정산 연출로 표시하고 오브젝트가 파괴되면 연출을 중단한다.
    /// </summary>
    public void SetText(BigDouble amount, object settlementGroup)
    {
        _sequence?.Kill();

        CanvasGroup canvasGroup = _text.GetComponent<CanvasGroup>();
        RectTransform textRect = _text.rectTransform;

        canvasGroup.alpha = 1f;

        _text.text = $"+{NumberFormatter.Format(amount)}";
        _text.color = new Color(1f, 0.8f, 0.15f);

        textRect.rotation = Quaternion.identity;
        textRect.localScale = Vector3.one * 0.4f;

        Vector2 startPosition = new Vector2(Random.Range(-170f, -65f), -65f);
        textRect.anchoredPosition = startPosition;

        _sequence = DOTween.Sequence().SetLink(gameObject).SetId(settlementGroup);

        // 1. 등장 순간 크게 팝업
        _sequence.Append(textRect.DOScale(1.2f, 0.15f).SetEase(Ease.OutBack));

        // 2. 원래 크기로 살짝 축소
        _sequence.Append(textRect.DOScale(1f, 0.1f).SetEase(Ease.OutQuad));

        // 3. 위로 떠오르면서 사라짐
        _sequence.Append(textRect.DOAnchorPosY(startPosition.y + 105f, 0.55f).SetEase(Ease.OutQuad));
        _sequence.Join(canvasGroup.DOFade(0f, 0.55f));

        _sequence.OnComplete(ReturnToPool);
    }

    /// <summary>정산 연출이 끝나면 문구를 반환하고 씬 종료 중 풀이 먼저 사라졌으면 숨긴다.</summary>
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

    /// <summary>풀에서 꺼낸 획득량 표시를 활성화한다.</summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    /// <summary>풀에 돌려줄 때 남은 연출과 참조를 정리하고 문구를 숨긴다.</summary>
    public void OnReturnToPool()
    {
        _sequence?.Kill();
        _sequence = null;
        gameObject.SetActive(false);
    }
}
