using UnityEngine;
using DG.Tweening;

public class Popup : MonoBehaviour
{
    [SerializeField] protected GameObject overlay;
    [SerializeField] private RectTransform content;

    [SerializeField] private float duration = 0.3f;
    [SerializeField] private float startScale = 0.5f;


    public virtual void Open()
    {
        content.DOKill();
        content.localScale = Vector3.one * startScale;

        overlay.SetActive(true);

        content.DOScale(Vector3.one, duration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);
    }

    public virtual void Close()
    {
        content.DOKill();
        overlay.SetActive(false);
        content.localScale = Vector3.one;
    }
}
