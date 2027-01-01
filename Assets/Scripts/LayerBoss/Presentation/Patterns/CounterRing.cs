using UnityEngine;
using static PatternMesh;

/// <summary>터치 판정과 동일한 반경에 픽셀 테두리와 네 방향의 보석을 그린다.</summary>
internal static class CounterRing
{
    private const float Step = 3f; // 캔버스 단위의 도트 간격

    /// <summary>행별 외곽을 짧은 띠 두 개로 연결해 대각선에 빈 픽셀이 생기지 않게 한다.</summary>
    internal static void Draw(PatternMesh pen, Vector2 center, float radius, Color color, float time)
    {
        float pulse = 0.5f + 0.5f * Mathf.Cos(time * 7.4f);
        pen.Disc(center, radius, Tint(Ink, 0.4f), false);
        pen.Disc(center, radius, Tint(color, 0.12f + pulse * 0.08f), false);
        int size = Mathf.RoundToInt(radius / Step);
        for (int y = -size; y <= size; y++)
        {
            int x = Mathf.RoundToInt(Mathf.Sqrt(size * size - y * y));
            int inner = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0, (size - 2) * (size - 2) - y * y)));
            float width = (x - inner + 1) * Step;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 point = center + new Vector2(side * (x + inner) * Step * 0.5f, y * Step);
                pen.Band(point, width + 4f, Step, Ink);
                pen.Band(point, width, Step, color);
                pen.Band(point, width * 0.55f, Step, Tint(Highlight, 0.17f + pulse * 0.29f));
            }
        }
        for (int i = 0; i < 4; i++)
        {
            Vector2 point = center + Direction(Mathf.PI * 0.5f * i) * (size - 1) * Step;
            pen.Gem(point, 13f, Ink);
            pen.Gem(point, 9f, color);
        }
    }
}
