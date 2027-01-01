using UnityEngine;
using UnityEngine.UI;

/// <summary>전체 유물 수집률을 열 칸에 연속으로 표시하고 완성 시 끝에 별빛을 그린다.</summary>
public sealed class ArtifactCollectionGauge : MaskableGraphic
{
    private const int Segments = 10; // 카탈로그 크기와 무관하게 유지할 눈금 수다.
    private float _progress; // 보유 상태나 효과 필터에 영향을 받지 않는 전체 수집 비율이다.

    /// <summary>수집률이 달라졌을 때만 게이지 메시를 갱신한다.</summary>
    internal void SetProgress(int collected, int total)
    {
        float progress = total > 0 ? Mathf.Clamp01((float)collected / total) : 0f;
        if (_progress == progress)
        {
            return;
        }
        _progress = progress;
        SetVerticesDirty();
    }

    /// <summary>테두리와 빈 눈금 위에 채운 부분만 그리고 마지막 칸까지 찼을 때 빛을 더한다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect area = rectTransform.rect;
        if (area.width <= 0f || area.height <= 0f)
        {
            return;
        }

        float unit = area.height / 20f;
        float step = (area.width - 6f * unit) / Segments;
        float width = step - 4f * unit;
        if (width <= 0f)
        {
            return;
        }

        float y = area.center.y;
        AddRect(mesh, area.xMin, y, area.width, area.height, new Color32(55, 32, 66, 255));
        AddRect(mesh, area.xMin + 2f * unit, y, area.width - 4f * unit, 16f * unit, new Color32(16, 9, 29, 255));
        for (int i = 0; i < Segments; i++)
        {
            float x = area.xMin + 5f * unit + i * step;
            AddRect(mesh, x, y, width, 10f * unit, new Color32(53, 32, 57, 255));
            float fill = width * Mathf.Clamp01(_progress * Segments - i);
            if (fill <= 0f)
            {
                continue;
            }
            AddRect(mesh, x, y, fill, 12f * unit, new Color32(170, 92, 36, 255));
            AddRect(mesh, x, y + unit, fill, 8f * unit, new Color32(240, 168, 54, 255));
            AddRect(mesh, x, y + 4f * unit, fill, 3f * unit, new Color32(255, 227, 160, 255));
        }
        if (_progress >= 1f)
        {
            float tip = area.xMax - 6f * unit;
            AddRect(mesh, tip - unit, y + 2f * unit, 2f * unit, 14f * unit, new Color32(249, 186, 92, 255));
            AddRect(mesh, tip - 6f * unit, y + 2f * unit, 12f * unit, 2f * unit, new Color32(255, 218, 121, 255));
            AddRect(mesh, tip - 2.5f * unit, y + 2f * unit, 5f * unit, 5f * unit, new Color32(255, 252, 209, 255));
        }
    }

    /// <summary>왼쪽 끝과 세로 중심을 기준으로 단색 사각형을 같은 메시에 추가한다.</summary>
    private static void AddRect(VertexHelper mesh, float left, float center, float width, float height, Color32 tint)
    {
        int start = mesh.currentVertCount;
        float bottom = center - height * 0.5f;
        float top = center + height * 0.5f;
        mesh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
        mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(left + width, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(left + width, bottom), tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
