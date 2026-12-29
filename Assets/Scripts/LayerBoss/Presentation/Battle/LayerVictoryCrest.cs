using UnityEngine;
using UnityEngine.UI;

/// <summary>격파에는 금빛 원과 날개를, 시간 초과에는 모래시계 주위에 붉은 장식을 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LayerVictoryCrest : MaskableGraphic
{
    private static readonly Color32 _gold = new(255, 217, 118, 255); // 문양과 구분선의 밝은 면
    private static readonly Color32 _bronze = new(180, 136, 67, 255); // 날개 아래쪽의 음영
    private static readonly Color32 _clearGold = new(255, 199, 85, 0); // 금빛이 사라지는 끝점
    private bool _isTimeout; // 시간 초과 때만 모래시계 주변의 붉은 선을 그린다.

    /// <summary>결과 종류가 바뀌면 기존 메시를 새 문양으로 교체한다.</summary>
    public void SetTimeoutStyle(bool isTimeout)
    {
        _isTimeout = isTimeout;
        SetVerticesDirty();
    }

    /// <summary>한 장의 메시로 시간 초과 장식 또는 격파 문양을 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_isTimeout)
        {
            AddTimeoutFrame(mesh);
            return;
        }

        AddGlow(mesh, Vector2.zero, new Vector2(630f, 435f), new Color32(105, 61, 11, 124));
        AddHalo(mesh);
        AddSparks(mesh);

        Vector2 center = Vector2.up * 119f;
        AddGlow(mesh, center, new Vector2(310f, 28f), new Color32(255, 183, 59, 65));
        AddWing(mesh, center, -1f);
        AddWing(mesh, center, 1f);
        AddDiamond(mesh, center, 22f, 48f, new Color32(255, 246, 207, 255));
        AddDiamond(mesh, center, 13f, 31f, new Color32(150, 82, 30, 255));
        AddDiamond(mesh, center, 6f, 20f, _gold);
        AddDiamond(mesh, Vector2.down * 94f, 6f, 6f, _gold);
    }

    /// <summary>모래시계 양옆과 복귀 안내 위에 끝이 가늘어지는 붉은 선과 마름모를 놓는다.</summary>
    private static void AddTimeoutFrame(VertexHelper mesh)
    {
        Color32 ember = new(255, 119, 86, 255);
        Color32 clear = new(162, 52, 41, 0);
        Vector2 center = Vector2.up * 119f;
        Vector2 rule = Vector2.down * 94f;
        AddGlow(mesh, Vector2.zero, new Vector2(620f, 405f), new Color32(32, 3, 12, 224));
        AddGlow(mesh, center, new Vector2(152f, 117f), new Color32(255, 72, 26, 132));
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 axis = Vector2.right * side;
            Vector2 start = center + axis * 72f;
            Vector2 joint = center + axis * 123f;
            Vector2 edge = center + axis * 458f;
            AddQuad(mesh, start, start, joint + Vector2.up * 3f, joint - Vector2.up * 3f, clear, ember);
            AddQuad(mesh, joint - Vector2.up * 3f, joint + Vector2.up * 3f, edge, edge, ember, clear);
            AddDiamond(mesh, joint, 7f, 7f, ember);
            Vector2 end = rule + axis * 330f;
            AddQuad(mesh, rule - Vector2.up, rule + Vector2.up, end + Vector2.up, end - Vector2.up, ember, clear);
        }
        AddDiamond(mesh, rule, 6f, 6f, ember);
    }

    /// <summary>글자 양옆에서 원이 희미해지도록 두 겹의 원과 눈금에 높이별 농도를 준다.</summary>
    private static void AddHalo(VertexHelper mesh)
    {
        const int segments = 128;
        Vector2 start = Vector2.right;
        for (int i = 0; i < segments; i++)
        {
            float angle = (i + 1) * (2f * Mathf.PI / segments);
            Vector2 end = new(Mathf.Cos(angle), Mathf.Sin(angle));
            float strength = Mathf.SmoothStep(0f, 1f, Mathf.Abs(start.y));
            Color32 rim = new(255, 207, 113, (byte)(90f * strength));
            AddQuad(mesh, start * 364f, start * 366f, end * 366f, end * 364f, rim, rim);
            AddQuad(mesh, start * 377f, start * 378f, end * 378f, end * 377f, rim, rim);
            if (i % 2 == 0)
            {
                Vector2 side = new(-start.y, start.x);
                Vector2 inner = start * (i % 8 == 0 ? 368f : 392f);
                Vector2 outer = start * 400f;
                AddQuad(mesh, inner - side, inner + side, outer + side, outer - side, rim, rim);
            }
            start = end;
        }
    }

    /// <summary>전투 난수에 영향을 주지 않는 일정한 분포로 문구 주변에 금빛 입자를 놓는다.</summary>
    private static void AddSparks(VertexHelper mesh)
    {
        for (int i = 1; i <= 92; i++)
        {
            float angle = i * 2.39996f;
            float radius = Mathf.Sqrt(i / 92f);
            Vector2 point = new Vector2(510f * Mathf.Cos(angle), 440f * Mathf.Sin(angle)) * radius;
            if (Mathf.Abs(point.y) < 65f || (point.y < -115f && point.y > -200f && Mathf.Abs(point.x) < 210f))
            {
                continue;
            }
            float size = i % 9 == 0 ? 3.5f : 1.5f;
            Color32 tint = new(255, 207, 110, (byte)(45 + i * 37 % 125));
            AddDiamond(mesh, point, size, size * 1.5f, tint);
            if (size > 3f)
            {
                AddGlow(mesh, point, new Vector2(14f, 14f), new Color32(255, 185, 59, 54));
            }
        }
    }

    /// <summary>중앙에서 양쪽으로 뻗는 날개와 위아래의 가는 금선을 좌우 대칭으로 그린다.</summary>
    private static void AddWing(VertexHelper mesh, Vector2 center, float direction)
    {
        Vector2 tip = center + new Vector2(direction * 88f, 32f);
        Vector2 root = center + new Vector2(direction * 22f, -9f);
        AddQuad(mesh, center + Vector2.down * 33f, center + new Vector2(direction * 18f, -1f),
            tip, root, _gold, _gold);
        AddQuad(mesh, center + new Vector2(direction * 14f, -29f), center + new Vector2(direction * 34f, -9f),
            center + new Vector2(direction * 69f, 3f), center + new Vector2(direction * 51f, -13f), _bronze, _bronze);

        Vector2 edge = center + Vector2.right * (direction * 458f);
        Vector2 joint = center + Vector2.right * (direction * 123f);
        Vector2 start = center + Vector2.right * (direction * 72f);
        AddQuad(mesh, start, start, joint + Vector2.up * 3f, joint - Vector2.up * 3f, _bronze, _gold);
        AddQuad(mesh, joint - Vector2.up * 3f, joint + Vector2.up * 3f, edge, edge, _gold, _clearGold);
        AddDiamond(mesh, joint, 7f, 7f, _gold);
        AddDiamond(mesh, joint + Vector2.right * (direction * 27f), 4f, 4f, _bronze);

        Vector2 line = Vector2.down * 94f;
        Vector2 end = line + Vector2.right * (direction * 330f);
        AddQuad(mesh, line - Vector2.up, line + Vector2.up, end + Vector2.up, end - Vector2.up, _bronze, _clearGold);
    }

    /// <summary>타원 중심에서 바깥으로 투명해지는 광채를 삼각형 부채꼴로 더한다.</summary>
    private static void AddGlow(VertexHelper mesh, Vector2 center, Vector2 radius, Color32 tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        tint.a = 0;
        for (int i = 0; i <= 32; i++)
        {
            float angle = i * (Mathf.PI / 16f);
            Vector2 point = new(radius.x * Mathf.Cos(angle), radius.y * Mathf.Sin(angle));
            mesh.AddVert(center + point, tint, Vector2.zero);
            if (i > 0)
            {
                mesh.AddTriangle(first, first + i, first + i + 1);
            }
        }
    }

    /// <summary>중심에서 가로와 세로 반경만큼 뻗는 마름모를 더한다.</summary>
    private static void AddDiamond(VertexHelper mesh, Vector2 center, float width, float height, Color32 tint)
    {
        AddQuad(mesh, center + Vector2.left * width, center + Vector2.up * height,
            center + Vector2.right * width, center + Vector2.down * height, tint, tint);
    }

    /// <summary>첫 두 꼭짓점에서 반대편 두 꼭짓점으로 색이 바뀌는 면을 더한다.</summary>
    private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 from, Color32 to)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, from, Vector2.zero);
        mesh.AddVert(b, from, Vector2.zero);
        mesh.AddVert(c, to, Vector2.zero);
        mesh.AddVert(d, to, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
