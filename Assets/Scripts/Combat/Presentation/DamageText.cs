using BreakInfinity;
using TMPro;
using UnityEngine;
using DG.Tweening;

public enum DamageType
{
    Attack,
    CriticalAttack,
    SpiritAttack,
    SpiritCriticalAttack,
    Skill
}

public class DamageText : MonoBehaviour, IPoolable
{
    [SerializeField] private TextMeshProUGUI _text;

    /// <summary>
    /// 피해량을 분산해 표시하고 오브젝트가 파괴되면 이동과 페이드 연출을 중단한다.
    /// </summary>
    public void SetText(BigDouble amount, Vector3 healthBarBottom, DamageType damageType)
    {
        CanvasGroup cg = _text.GetComponent<CanvasGroup>();
        cg.alpha = 1f;

        _text.color = damageType switch
        {
            DamageType.Attack => new Color32(255, 233, 200, 255),
            DamageType.CriticalAttack => new Color32(255, 70, 70, 255),
            DamageType.SpiritAttack => new Color32(198, 160, 255, 255),
            DamageType.SpiritCriticalAttack => new Color32(100, 255, 120, 255),
            DamageType.Skill => new Color32(151, 217, 255, 255),
            _ => Color.white
        };

        _text.text = NumberFormatter.Format(amount);

        RectTransform rt = _text.rectTransform;
        RectTransform parent = (RectTransform)rt.parent;

        float ceiling = parent.InverseTransformPoint(healthBarBottom).y - parent.rect.center.y - rt.rect.height * 0.6f - 16f;
        float startY = Mathf.Min(Random.Range(220f, 260f), ceiling - 45f);
        float endY = Mathf.Min(startY + Random.Range(155f, 205f), ceiling);
        float startX = Random.Range(-110f, 110f);
        float endX = startX + Random.Range(-90f, 90f);

        rt.rotation = Quaternion.identity;
        rt.anchoredPosition = new Vector2(startX, startY);

        rt.localScale = Vector3.one * (damageType switch
        {
            DamageType.CriticalAttack => 1.25f,
            DamageType.SpiritCriticalAttack => 1.25f,
            DamageType.Skill => 1.3f,
            _ => 1f
        });

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        seq.Append(rt.DOAnchorPos(new Vector2(endX, endY), 1.25f).SetEase(Ease.OutQuad));
        seq.Insert(0.3f, cg.DOFade(0f, 0.95f).SetEase(Ease.InQuad));

        seq.OnComplete(() => PoolManager.Instance.Return<DamageText>(this));
    }

    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    public void OnReturnToPool()
    {
        gameObject.SetActive(false);
    }
}
