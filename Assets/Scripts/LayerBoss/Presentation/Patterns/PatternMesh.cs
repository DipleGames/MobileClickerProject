using UnityEngine;
using UnityEngine.UI;

/// <summary>공용 캔버스의 정점 버퍼에 광륜과 금속 장식을 직접 그린다.</summary>
internal readonly struct PatternMesh
{
    internal static readonly Color Ink = new Color32(25, 10, 36, 255); // 밝은 안개 위에서 형태를 분리하는 외곽선
    internal static readonly Color Highlight = new Color32(255, 247, 208, 255); // 보석과 불꽃 중심색
    internal static readonly Color Gold = new Color32(255, 202, 87, 255); // 사슬과 시계 장식
    internal static readonly Color Ember = new Color32(255, 133, 37, 255); // 망치와 사슬의 열기
    internal static readonly Color Aqua = new Color32(87, 231, 255, 255); // 정령 해방과 진주 장막
    internal static readonly Color Violet = new Color32(192, 132, 255, 255); // 마력 계열 효과
    private readonly VertexHelper _mesh; // 이번 메시 갱신에서만 유효한 UI 정점 버퍼

    /// <summary>한 프레임의 도형을 같은 버퍼에 모은다.</summary>
    internal PatternMesh(VertexHelper mesh)
    {
        _mesh = mesh;
    }

    /// <summary>라디안 기준 회전 방향을 구한다.</summary>
    internal static Vector2 Direction(float angle)
    {
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    /// <summary>원본 색의 불투명도를 조절한다.</summary>
    internal static Color Tint(Color color, float opacity)
    {
        color.a *= Mathf.Clamp01(opacity);
        return color;
    }

    /// <summary>불꽃 시트 한 칸을 그린다. 나머지 도형의 UV 원점에는 흰색 픽셀을 둔다.</summary>
    internal void Flame(Vector2 center, float time)
    {
        int index = Mathf.FloorToInt(time * 20f) % 28;
        float u = index % 7 / 7f;
        float v = 1f - (index / 7 + 1) * 0.25f;
        int n = _mesh.currentVertCount;
        _mesh.AddVert(center + new Vector2(-114f, -128f), Color.white, new Vector2(u, v));
        _mesh.AddVert(center + new Vector2(-114f, 128f), Color.white, new Vector2(u, v + 0.25f));
        _mesh.AddVert(center + new Vector2(114f, 128f), Color.white, new Vector2(u + 1f / 7f, v + 0.25f));
        _mesh.AddVert(center + new Vector2(114f, -128f), Color.white, new Vector2(u + 1f / 7f, v));
        _mesh.AddTriangle(n, n + 1, n + 2);
        _mesh.AddTriangle(n, n + 2, n + 3);
    }

    /// <summary>양 끝의 색을 보간하는 사각형을 추가한다.</summary>
    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color start, Color end)
    {
        int n = _mesh.currentVertCount;
        _mesh.AddVert(a, start, Vector2.zero);
        _mesh.AddVert(b, start, Vector2.zero);
        _mesh.AddVert(c, end, Vector2.zero);
        _mesh.AddVert(d, end, Vector2.zero);
        _mesh.AddTriangle(n, n + 1, n + 2);
        _mesh.AddTriangle(n, n + 2, n + 3);
    }

    /// <summary>중심과 크기를 기준으로 수평 띠를 그린다.</summary>
    internal void Band(Vector2 center, float width, float height, Color color)
    {
        var half = new Vector2(width, height) * 0.5f;
        var offset = Vector2.up * height;
        Quad(center - half, center - half + offset, center + half, center + half - offset, color, color);
    }

    /// <summary>가운데가 어둡고 양끝이 투명한 시전명 배경을 그린다.</summary>
    internal void Backdrop(Vector2 center, Color color)
    {
        Band(center, 322f, 93f, color);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 a = center + Vector2.right * (161f * i);
            Vector2 b = a + Vector2.right * (113f * i);
            Vector2 up = Vector2.up * 46.5f;
            Quad(a - up, a + up, b + up, b - up, color, Tint(color, 0f));
        }
    }

    /// <summary>두 점 사이를 주어진 굵기로 잇는다.</summary>
    internal void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 across = Vector2.Perpendicular(b - a).normalized * (width * 0.5f);
        Quad(a - across, a + across, b + across, b - across, color, color);
    }

    /// <summary>호의 안팎을 공유하는 정점으로 연속적인 원호를 그린다.</summary>
    internal void Arc(Vector2 center, float radius, float angle, float sweep, float width, Color color)
    {
        int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep) * Mathf.Sqrt(radius) * 0.77f), 3, 80);
        for (int i = 0; i <= steps; i++)
        {
            Vector2 dir = Direction(angle + sweep * i / steps);
            int n = _mesh.currentVertCount;
            _mesh.AddVert(center + dir * radius, color, Vector2.zero);
            _mesh.AddVert(center + dir * (radius - width), color, Vector2.zero);
            if (i > 0)
            {
                _mesh.AddTriangle(n - 2, n - 1, n);
                _mesh.AddTriangle(n, n - 1, n + 1);
            }
        }
    }

    /// <summary>중심에서 바깥으로 번지는 빛 또는 단색 원판을 그린다.</summary>
    internal void Disc(Vector2 center, float radius, Color color, bool glow = true)
    {
        int n = _mesh.currentVertCount;
        _mesh.AddVert(center, color, Vector2.zero);
        Color rim = glow ? Tint(color, 0f) : color;
        int steps = glow ? 12 : 32;
        for (int i = 0; i < steps; i++)
        {
            _mesh.AddVert(center + Direction(i * 2f * Mathf.PI / steps) * radius, rim, Vector2.zero);
            _mesh.AddTriangle(n, n + i + 1, n + (i + 1) % steps + 1);
        }
    }

    /// <summary>금속 테두리와 밝은 심지를 가진 마름모를 그린다.</summary>
    internal void Gem(Vector2 point, float size, Color color)
    {
        Vector2 x = Vector2.right * size;
        Vector2 y = Vector2.up * size;
        Quad(point - x, point + y, point + x, point - y, color, color);
        Band(point, size * 0.65f, size * 0.65f, Tint(Highlight, color.a));
    }

    /// <summary>가는 십자광과 마름모를 겹친다.</summary>
    internal void Star(Vector2 point, float size, Color color)
    {
        Band(point, size * 2f, 2f, color);
        Band(point, 2f, size * 2.65f, color);
        Gem(point, size * 0.43f, color);
    }

    /// <summary>사슬 한 고리를 어두운 윤곽, 구리색 면, 가장자리 반사광으로 쌓는다.</summary>
    internal void Link(Vector2 point, Vector2 axis, bool wide, float opacity)
    {
        Vector2 normal = Vector2.Perpendicular(axis);
        float width = wide ? 7f : 4.6f;
        for (int i = 0; i < 2; i++)
        {
            Vector2 along = axis * 8f;
            Vector2 side = normal * width;
            Vector2 cap = axis * (8f + width);
            float stroke = i == 0 ? 6f : 3.5f;
            Color tint = Tint(i == 0 ? Ink : Ember, opacity);
            Color bright = i == 0 ? tint : Tint(Highlight, opacity);
            Line(point - cap, point - along + side, stroke, bright);
            Line(point - along + side, point + along + side, stroke, bright);
            Line(point + along + side, point + cap, stroke, tint);
            Line(point + cap, point + along - side, stroke, tint);
            Line(point + along - side, point - along - side, stroke, tint);
            Line(point - along - side, point - cap, stroke, tint);
        }
    }

    /// <summary>경과 시간에 맞춰 빛과 금속 파편을 바깥으로 흩뿌린다.</summary>
    internal void Burst(Vector2 center, float age, float extent, Color color)
    {
        if (age < 0f || age >= 0.42f)
        {
            return;
        }
        float fade = 1f - age / 0.42f;
        Disc(center, extent, Tint(color, 0.63f * fade * fade));
        Star(center, 28f * fade * fade, Tint(Highlight, fade));
        for (int i = 0; i < 16; i++)
        {
            Vector2 dir = Direction(i * 2.4f);
            float distance = extent * (1f - fade * fade) * (0.5f + i % 5 * 0.14f);
            Vector2 point = center + dir * distance + Vector2.down * (age * age * 166f);
            Line(point, point + dir * (fade * 18f), 4f * fade, Tint(i % 3 == 0 ? Highlight : color, fade));
        }
    }

    /// <summary>회전하는 두 시곗바늘과 열두 눈금을 표시한다.</summary>
    internal void Clock(Vector2 center, float radius, float angle, Color color)
    {
        Disc(center, radius, Tint(Ink, radius > 100f ? 0.15f : 0.72f), false);
        Arc(center, radius, 0f, 2f * Mathf.PI, 3f, color);
        for (int i = 0; i < 12; i++)
        {
            Vector2 dir = Direction(i * Mathf.PI / 6f);
            Line(center + dir * radius, center + dir * radius * (i % 3 == 0 ? 0.72f : 0.87f), 3f, color);
        }
        Line(center, center + Direction(angle) * radius * 0.78f, 3f, color);
        Line(center, center + Direction(angle * 0.33f) * radius * 0.56f, 4f, color);
        Gem(center, 5f, color);
    }

    /// <summary>방패 모양의 방어 표식을 그린다.</summary>
    internal void Shield(Vector2 center, float size, Color color)
    {
        Disc(center, size * 1.32f, Tint(Ink, 0.94f));
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 top = center + Vector2.up * size;
            Vector2 side = center + new Vector2(0.82f * i, 0.57f) * size;
            Vector2 corner = center + new Vector2(0.64f * i, -0.39f) * size;
            Vector2 bottom = center - Vector2.up * size;
            Quad(top, side, corner, bottom, Tint(Ink, 0.94f), Tint(color, 0.47f));
            Line(top, side, 3f, color);
            Line(side, corner, 3f, color);
            Line(corner, bottom, 3f, color);
        }
        Gem(center, size * 0.52f, color);
    }
}
