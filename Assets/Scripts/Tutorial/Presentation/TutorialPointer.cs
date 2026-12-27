using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>손끝을 기준점으로 한 픽셀 손가락을 그리고 보이는 동안에만 터치 동작을 반복한다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialPointer : MaskableGraphic
{
    private static readonly string[] _pixels = // 위에서 아래로 읽는 손가락 윤곽과 명암
    {
        "   0000", "  011110", "  012210", "  012210", "  012210",
        "  01221000", "  01221011000", "  0122112111100", "  01221221210110",
        "00012212212212210", "01112222222212210", "01222222222222210",
        " 0122222222222210", "  012222222222210", "   0112222222110",
        "    01122222110", "     011111110", "     033333330", "     044444440", "     000000000"
    };
    private static readonly Color32[] _palette = // 외곽선, 그림자, 손등, 소매 그림자와 금빛 소매
    {
        new(23, 14, 37, 255), new(232, 189, 127, 255), new(255, 248, 219, 255),
        new(150, 99, 41, 255), new(255, 225, 132, 255)
    };
    private Tween _press; // 이 손가락에만 적용하는 반복 동작
    private bool _showRing; // 넓은 터치 영역에만 손끝의 파문을 표시한다.

    /// <summary>결제 금액이나 버튼 이름 위에는 파문을 그리지 않는다.</summary>
    internal void SetRingVisible(bool visible)
    {
        if (_showRing != visible)
        {
            _showRing = visible;
            SetVerticesDirty();
        }
    }

    /// <summary>대상 위치를 정하는 부모와 분리해 손가락 크기만 애니메이션한다.</summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        if (Application.isPlaying)
        {
            rectTransform.localScale = Vector3.one;
            _press = rectTransform.DOScale(0.84f, 0.38f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
        }
    }

    /// <summary>화면 종료와 다른 안내로 전환할 때 반복 동작을 해제한다.</summary>
    protected override void OnDisable()
    {
        _press?.Kill();
        _press = null;
        base.OnDisable();
    }

    /// <summary>손끝에 두 겹의 터치 표시를 놓고 같은 색의 가로 픽셀을 묶어 손 모양을 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_showRing)
        {
            AddRing(mesh, 48f, 4f, new Color32(255, 248, 186, 235));
            AddRing(mesh, 64f, 2f, new Color32(255, 202, 101, 178));
        }
        Rect rect = rectTransform.rect;
        float cell = rect.width / 17f;
        for (int row = 0; row < _pixels.Length; row++)
        {
            string line = _pixels[row];
            for (int x = 0; x < line.Length; x++)
            {
                char pixel = line[x];
                if (pixel == ' ')
                {
                    continue;
                }
                int start = x;
                while (x + 1 < line.Length && line[x + 1] == pixel)
                {
                    x++;
                }
                TutorialSpotlight.AddBox(mesh, rect.xMin + start * cell, rect.yMax - (row + 1) * cell,
                    (x - start + 1) * cell, cell, _palette[pixel - '0']);
            }
        }
    }

    /// <summary>손끝을 중심으로 원의 안쪽과 바깥쪽 꼭짓점을 연결한다.</summary>
    private static void AddRing(VertexHelper mesh, float radius, float width, Color32 tint)
    {
        const int segments = 40;
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * (2f * Mathf.PI / segments);
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            int index = mesh.currentVertCount;
            mesh.AddVert(direction * radius, tint, Vector2.zero);
            mesh.AddVert(direction * (radius + width), tint, Vector2.zero);
            if (i > 0)
            {
                mesh.AddTriangle(index - 2, index - 1, index);
                mesh.AddTriangle(index, index - 1, index + 1);
            }
        }
    }
}
