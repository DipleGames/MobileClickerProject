using UnityEngine;
using UnityEngine.UI;

/// <summary>체력바 위에 남은 보호막만 은색으로 표시한다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ShieldBar : MaskableGraphic
{
    private float _ratio; // 이번 보호막 최대치에 대한 잔량이다.

    /// <summary>잔량이 바뀔 때만 도형을 갱신하고 소진 시 숨긴다.</summary>
    public void SetRatio(float ratio)
    {
        _ratio = Mathf.Clamp01(ratio);
        gameObject.SetActive(_ratio > 0f);
        SetVerticesDirty();
    }

    /// <summary>보호막 구간은 높이를 모두 채우고 소진된 구간은 원래 체력바가 보이도록 비운다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float width = rect.width * _ratio;
        Color32 silver = new(203, 216, 233, 255);
        Color32 shade = new(99, 115, 143, 255);

        DrawBand(mesh, rect, width, 0f, 1f, shade);
        DrawBand(mesh, rect, width, 0.10f, 0.23f, new Color32(151, 168, 193, 255));
        DrawBand(mesh, rect, width, 0.47f, 0.92f, silver);
        DrawBand(mesh, rect, width, 0.68f, 0.86f, Color.white);
    }

    /// <summary>체력바 높이에 비례하는 가로 띠를 왼쪽부터 채운다.</summary>
    private static void DrawBand(VertexHelper mesh, Rect rect, float width, float bottom, float top, Color32 tint)
    {
        float left = rect.xMin;
        float right = left + width;
        float low = rect.yMin + rect.height * bottom;
        float high = rect.yMin + rect.height * top;
        int i = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, low), tint, Vector2.zero);
        mesh.AddVert(new Vector3(left, high), tint, Vector2.zero);
        mesh.AddVert(new Vector3(right, high), tint, Vector2.zero);
        mesh.AddVert(new Vector3(right, low), tint, Vector2.zero);
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i + 2, i + 3, i);
    }
}
