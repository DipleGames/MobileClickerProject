using UnityEngine;
using UnityEngine.UI;

/// <summary>아이콘 크기에 맞춰 등급별 방사형 빛과 눈금을 한 메시로 그린다.</summary>
public sealed class ArtifactHalo : MaskableGraphic
{
    private const int Segments = 96; // 원의 분할 수와 방사형 눈금 수다.

    private Color32 _accent = new(255, 211, 147, 255); // 원형 테두리와 눈금의 강조색이다.
    private Color32 _glow = new(164, 72, 235, 255); // 아이콘 중심에서 주변으로 퍼지는 등급색이다.

    /// <summary>새 유물을 표시할 때 광륜과 주변 빛을 같은 등급색으로 갱신한다.</summary>
    public void SetHaloColors(Color32 accent, Color32 glow)
    {
        _accent = accent;
        _glow = glow;
        SetVerticesDirty();
    }

    /// <summary>아이콘 중심과 외곽의 빛을 이어 그리고 등급색으로 눈금을 표시한다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.42f;
        Vector2 origin = rect.center;
        Color32 dim = new(_accent.r, _accent.g, _accent.b, 132);
        Color32 inner = new(_accent.r, _accent.g, _accent.b, 235);
        Color32 middle = new(_glow.r, _glow.g, _glow.b, 180);
        Color32 ambient = new(_glow.r, _glow.g, _glow.b, 73);
        Color32 edge = new(_glow.r, _glow.g, _glow.b, 20);
        Color32 outer = new(_glow.r, _glow.g, _glow.b, 0);
        Vector2 previous = Vector2.right;
        for (int i = 1; i <= Segments; i++)
        {
            float angle = 2f * Mathf.PI * i / Segments;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 a = previous * radius;
            Vector2 b = direction * radius;
            AddBand(mesh, origin, a, b, 0f, 0.78f, inner, middle);
            AddBand(mesh, origin, a, b, 0.78f, 1.45f, middle, ambient);
            AddBand(mesh, origin, a, b, 1.45f, 2.2f, ambient, edge);
            AddBand(mesh, origin, a, b, 2.2f, 3.3f, edge, outer);
            AddBand(mesh, origin, a, b, 0.91f, 0.916f, dim, dim);
            AddBand(mesh, origin, a, b, 0.99f, 1f, _accent, _accent);
            float length = i % 12 == 0 ? 1.32f : i % 3 == 0 ? 1.18f : 1.115f;
            Vector2 side = new Vector2(-direction.y, direction.x) * (radius * 0.007f);
            AddBand(mesh, origin, b - side, b + side, 1.06f, length, _accent, dim);
            if (i % 12 == 0)
            {
                AddBand(mesh, origin + b, side * 7f, b * 0.062f, 0f, 1f, _accent, _accent);
                AddBand(mesh, origin + b, -side * 7f, -b * 0.062f, 0f, 1f, _accent, _accent);
                AddBand(mesh, origin + b, b * 0.062f, -side * 7f, 0f, 1f, _accent, _accent);
                AddBand(mesh, origin + b, -b * 0.062f, side * 7f, 0f, 1f, _accent, _accent);
            }
            previous = direction;
        }
    }

    /// <summary>두 방향 사이를 안쪽과 바깥쪽 색으로 보간한 사각형으로 채운다.</summary>
    private static void AddBand(VertexHelper mesh, Vector2 origin, Vector2 a, Vector2 b,
        float start, float end, Color32 from, Color32 to)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(origin + a * start, from, Vector2.zero);
        mesh.AddVert(origin + b * start, from, Vector2.zero);
        mesh.AddVert(origin + b * end, to, Vector2.zero);
        mesh.AddVert(origin + a * end, to, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
