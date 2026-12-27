using UnityEngine;
using UnityEngine.UI;

/// <summary>실제 조작 영역을 비워 둔 네 면과 금빛 모서리를 한 번에 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialSpotlight : MaskableGraphic
{
    [SerializeField] private Color _accent = new Color32(255, 211, 119, 255); // 조작 대상의 테두리
    private Rect _focus; // 이 그래픽의 로컬 좌표로 환산한 대상 영역
    private float _opacity; // 단계별 암전 강도
    private bool _outline; // 첫 몬스터에는 사각 테두리를 표시하지 않는다.

    /// <summary>배치 또는 강조 방식이 실제로 바뀔 때만 메시를 다시 만든다.</summary>
    internal void SetFocus(Rect focus, float opacity, bool outline)
    {
        if (_focus == focus && _opacity == opacity && _outline == outline)
        {
            return;
        }
        _focus = focus;
        _opacity = opacity;
        _outline = outline;
        SetVerticesDirty();
    }

    /// <summary>화면 안쪽으로 강조 영역을 제한하고 네 모서리에 밝은 금선을 더한다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        Color shade = color;
        shade.a *= _opacity;
        if (_focus.width <= 0f || _focus.height <= 0f)
        {
            AddBox(mesh, bounds.xMin, bounds.yMin, bounds.width, bounds.height, shade);
            return;
        }
        float left = Mathf.Max(bounds.xMin, _focus.xMin);
        float right = Mathf.Min(bounds.xMax, _focus.xMax);
        float top = Mathf.Min(bounds.yMax, _focus.yMax);
        float bottom = Mathf.Max(bounds.yMin, _focus.yMin);
        if (left >= right || top <= bottom)
        {
            return;
        }
        AddBox(mesh, bounds.xMin, bounds.yMin, bounds.width, bottom - bounds.yMin, shade);
        AddBox(mesh, bounds.xMin, top, bounds.width, bounds.yMax - top, shade);
        AddBox(mesh, bounds.xMin, bottom, left - bounds.xMin, top - bottom, shade);
        AddBox(mesh, right, bottom, bounds.xMax - right, top - bottom, shade);
        if (!_outline)
        {
            return;
        }
        Color line = _accent;
        line.a *= 0.6f;
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? left : right - 3f;
            AddBox(mesh, x, bottom, 3f, top - bottom, line);
            AddBox(mesh, left, i == 0 ? bottom : top - 3f, right - left, 3f, line);
            for (int j = 0; j < 2; j++)
            {
                float y = j == 0 ? bottom : top - 6f;
                AddBox(mesh, i == 0 ? left : right - 30f, y, 30f, 6f, _accent);
                AddBox(mesh, i == 0 ? left : right - 6f, j == 0 ? bottom : top - 23f, 6f, 23f, _accent);
                AddBox(mesh, x - 2f, y - 1f, 8f, 8f, Color.white);
            }
        }
    }

    /// <summary>텍스처 없는 사각형을 두 삼각형으로 추가한다.</summary>
    internal static void AddBox(VertexHelper mesh, float x, float y, float width, float height, Color32 tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector2(x, y), tint, Vector2.zero);
        mesh.AddVert(new Vector2(x, y + height), tint, Vector2.zero);
        mesh.AddVert(new Vector2(x + width, y + height), tint, Vector2.zero);
        mesh.AddVert(new Vector2(x + width, y), tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
