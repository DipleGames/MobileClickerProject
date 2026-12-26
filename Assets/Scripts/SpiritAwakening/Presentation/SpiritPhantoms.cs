using UnityEngine;
using UnityEngine.UI;

/// <summary>원본 이미지의 현재 프레임만 공유하는 환영 두 장을 재사용한다.</summary>
internal sealed class SpiritPhantoms
{
    private readonly Image _source; // 정령의 현재 애니메이션 프레임이다.
    private readonly Image[] _copies = new Image[2]; // 별도 애니메이터가 없는 환영이다.
    private float _start; // 소환진에서 펼쳐지는 시작 시각이다.

    /// <summary>첫 소환에서만 비상호작용 이미지를 두 장 만든다.</summary>
    public SpiritPhantoms(RectTransform root)
    {
        _source = root.parent.GetComponent<Image>();
        for (int i = 0; i < _copies.Length; i++)
        {
            GameObject copy = new GameObject("Spirit Echo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            copy.transform.SetParent(root, false);
            Image image = copy.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = _source != null ? _source.rectTransform.rect.size * 0.76f : Vector2.one * 76f;
            _copies[i] = image;
        }
    }

    /// <summary>소환 시각을 갱신하거나 잔영을 숨기고 마지막 정령 프레임의 참조를 해제한다.</summary>
    internal void SetVisible(bool visible)
    {
        _start = Time.time;
        foreach (Image image in _copies)
        {
            if (image != null)
            {
                image.gameObject.SetActive(visible);
                if (!visible)
                {
                    image.sprite = null;
                }
            }
        }
        if (visible)
        {
            UpdateFrames();
        }
    }

    /// <summary>본체의 스프라이트를 공유하고 소환 시 두 색의 잔영을 펼친다.</summary>
    internal void UpdateFrames()
    {
        if (_source == null)
        {
            return;
        }
        float t = Mathf.SmoothStep(0f, 1f, (Time.time - _start) * 6f);
        for (int i = 0; i < _copies.Length; i++)
        {
            Image image = _copies[i];
            image.sprite = _source.overrideSprite;
            image.rectTransform.anchoredPosition = PhantomShotAction.GetOrigin(i) * t;
            image.color = i == 0 ? new Color(0.42f, 1f, 1f, 0.73f * t) : new Color(0.81f, 0.53f, 1f, 0.78f * t);
        }
    }
}
