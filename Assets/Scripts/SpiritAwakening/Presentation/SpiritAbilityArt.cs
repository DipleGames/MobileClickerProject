using UnityEngine;
using UnityEngine.UI;

/// <summary>한 정령의 초월 준비와 잔상을 공용 PixelFX 시트의 셀로 조합한다.</summary>
internal readonly partial struct SpiritAbilityArt
{
    // 생성기의 동작 순서와 같은 8프레임 묶음의 시작 위치다.
    private enum Cell
    {
        Orb = 0, Sigil = 8, Blast = 16, Aim = 24, Pierce = 32, Thorn = 40, Fracture = 48,
        Clock = 56, Break = 64, Twins = 72, Cross = 80, Windup = 88, Smash = 96,
        BlueEcho = 104, VioletEcho = 112, Mark = 120, Trail, Arrow, Hand, GoldStar, SilverStar, RoseStar
    }

    private const int Frames = 8; // 동작 하나가 차지하는 프레임 수다.
    private const int Columns = 16; // 시트 가로 셀 수다.
    private const int Rows = 8; // 시트 세로 셀 수다.
    private readonly VertexHelper _mesh; // 정령의 초월 표시 하나가 소유하는 버퍼다.
    private readonly int _frame; // 구슬과 문양의 반복 모션을 위한 공통 시간 순번이다.

    /// <summary>현재 프레임의 메시와 일시정지를 따르는 전투 시간을 받는다.</summary>
    public SpiritAbilityArt(VertexHelper mesh, float time)
    {
        _mesh = mesh;
        _frame = GetLoopFrame(time);
    }

    /// <summary>메시 갱신 판정과 그리기에서 같은 반복 프레임을 사용한다.</summary>
    internal static int GetLoopFrame(float time)
    {
        return Mathf.FloorToInt(time * 16f) % Frames;
    }

    /// <summary>정규화된 재생 시간을 한 번만 재생할 시트의 프레임으로 바꾼다.</summary>
    private static int GetFrame(float progress)
    {
        return Mathf.Clamp((int)(Frames * progress), 0, Frames - 1);
    }

    /// <summary>도트 경계에 맞춘 정사각형 한 장을 그린다.</summary>
    private void DrawCell(Cell cell, Vector2 center, float size, int frame = 0, float alpha = 1f)
    {
        DrawQuad(cell, center, Vector2.right, size, size, frame, alpha);
    }

    /// <summary>셀 한 장을 방향과 가로세로 크기에 맞춰 기존 버텍스 버퍼에 추가한다.</summary>
    private void DrawQuad(Cell cell, Vector2 center, Vector2 direction, float width, float height, int frame = 0, float alpha = 1f)
    {
        if (alpha <= 0f || width <= 0f || height <= 0f)
        {
            return;
        }
        const float du = 1f / Columns;
        const float dv = 1f / Rows;
        int index = (int)cell + frame;
        float u = index % Columns * du;
        float v = 1f - (index / Columns + 1) * dv;
        Vector2 x = direction * (width * 0.5f);
        Vector2 y = Vector2.Perpendicular(direction) * (height * 0.5f);
        Color32 color = new(255, 255, 255, (byte)(255f * Mathf.Clamp01(alpha)));
        int start = _mesh.currentVertCount;
        _mesh.AddVert(center - x - y, color, new Vector2(u, v));
        _mesh.AddVert(center - x + y, color, new Vector2(u, v + dv));
        _mesh.AddVert(center + x + y, color, new Vector2(u + du, v + dv));
        _mesh.AddVert(center + x - y, color, new Vector2(u + du, v));
        _mesh.AddTriangle(start, start + 1, start + 2);
        _mesh.AddTriangle(start + 2, start + 3, start);
    }

    /// <summary>적중 수만큼 은색 결정을 밝히고 조준이 끝날 때 중심으로 수렴시킨다.</summary>
    public void DrawMarks(Vector2 center, int count, float collapse)
    {
        int visible = Mathf.Min(count, 8);
        for (int i = 0; i < visible; i++)
        {
            Vector2 offset = new((i - (visible - 1) * 0.5f) * 31f, 98f);
            DrawCell(Cell.Mark, center + offset * (1f - collapse), 43f, alpha: 1f - collapse);
        }
    }

    /// <summary>조준선이 좁아지면서 정령 앞에서 은빛 화살이 가속한다.</summary>
    public void DrawAim(Vector2 center, int count, float t)
    {
        float focus = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.76f, t));
        DrawMarks(center, count, focus);
        DrawCell(Cell.Aim, center, Mathf.Lerp(232f, 118f, focus), GetFrame(t));
        Vector2 dir = center.normalized;
        Vector2 start = dir * 53f;
        float travel = Mathf.InverseLerp(0.63f, 1f, t);
        Vector2 tip = Vector2.Lerp(start + dir * 43f, center, travel * travel);
        DrawCell(Cell.SilverStar, start, 28f + 28f * focus);
        DrawArrow(start, tip, dir, 1f);
    }

    /// <summary>발사점에서 화살촉까지 사거리에 맞춰 잔광을 늘린다.</summary>
    private void DrawArrow(Vector2 start, Vector2 tip, Vector2 direction, float fade)
    {
        DrawQuad(Cell.Trail, (start + tip) * 0.5f, direction, Vector2.Distance(start, tip), 80f, alpha: fade);
        DrawQuad(Cell.Arrow, tip - direction * 23f, direction, 57f, 56f, alpha: fade);
    }

    /// <summary>관통점에 발사 방향을 따라 사라지는 은빛 파편을 그린다.</summary>
    public void DrawPierce(Vector2 center, float extension, float t)
    {
        Vector2 dir = center.normalized;
        float fade = 1f - t;
        Vector2 tip = center + dir * extension * Mathf.Clamp01(t * 4f + 0.3f);
        DrawArrow(center * (t * t), tip, dir, fade);
        DrawQuad(Cell.Pierce, center, dir, 210f, 155f, GetFrame(t), fade);
    }

    /// <summary>부채꼴의 마력구를 차례대로 점등하고 이미 발사한 구슬은 제외한다.</summary>
    public void DrawVolley(ProjectileAction volley, int launched, float t)
    {
        for (int i = launched; i < volley.Count; i++)
        {
            float charge = Mathf.Clamp01(t * 2.1f - (float)i / volley.Count);
            Vector2 point = volley.GetOrigin(i) * Mathf.Lerp(0.56f, 1f, Mathf.SmoothStep(0f, 1f, charge));
            DrawCell(Cell.Orb, point, 40f + 28f * charge, (_frame + i) % Frames, charge);
        }
    }

    /// <summary>발밑의 이중 고리와 별을 회전시키고 주변 입자를 중심으로 빨아들인다.</summary>
    public void DrawSigil(Vector2 center, float t, float fade)
    {
        float width = Mathf.Lerp(405f, 350f, t);
        DrawQuad(Cell.Sigil, center, Vector2.right, width, width * 0.32f, _frame, fade);
        for (int i = 0; i < 6; i++)
        {
            float u = Mathf.Repeat(i * 0.381f - t * 1.24f, 1f);
            Vector2 from = new((i - 2.5f) * 58f, 63f + i % 3 * 44f);
            DrawCell(Cell.RoseStar, center + from * u, 16f, alpha: fade * Mathf.Sin(u * Mathf.PI));
        }
    }

    /// <summary>타격 순서에 따라 커지는 자수정 파편과 타원형 충격파를 그린다.</summary>
    public void DrawBlast(Vector2 center, float power, float t)
    {
        float size = Mathf.Lerp(186f, 382f, power * power);
        DrawCell(Cell.Blast, center, size, GetFrame(t), 1f - t * t);
    }
}
