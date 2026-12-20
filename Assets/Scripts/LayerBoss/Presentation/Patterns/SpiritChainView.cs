using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>정령 위에 겹쳐진 두 줄의 사슬을 그리고 해제 입력을 배경 평타와 구분한다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SpiritChainView : MaskableGraphic, IPointerDownHandler
{
    [SerializeField] private RectTransform _spirit; // 구속 중 따라다닐 정령의 위치
    private int _hits; // 자물쇠 아래에 표시할 남은 터치 수
    public event Action Tapped; // 전투가 진행 중인 동안만 연결하는 해제 입력

    /// <summary>구속이 풀리면 그림과 터치 영역을 동시에 제거한다.</summary>
    public void SetHits(int hits)
    {
        _hits = hits;
        gameObject.SetActive(hits > 0);
        if (hits > 0)
        {
            FollowSpirit();
            SetVerticesDirty();
        }
    }

    /// <summary>전투 화면이 흔들릴 때도 사슬이 정령의 중심을 따라가게 한다.</summary>
    private void LateUpdate()
    {
        FollowSpirit();
    }

    /// <summary>정령 중심을 사슬의 월드 위치에 맞춘다.</summary>
    private void FollowSpirit()
    {
        rectTransform.position = _spirit.TransformPoint(_spirit.rect.center);
    }

    /// <summary>사슬 터치를 배경으로 넘기지 않고 일시정지가 아닐 때만 해제 횟수를 차감한다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        eventData.Use();
        if (!GameManager.Instance.IsPaused)
        {
            Tapped?.Invoke();
        }
    }

    /// <summary>교차한 사슬과 중앙 자물쇠, 남은 터치 수를 작은 눈금으로 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Color32 edge = new(30, 17, 52, 255);
        Color32 steel = new(177, 170, 255, 255);
        Color32 gold = new(255, 198, 79, 255);
        for (int row = -1; row <= 1; row += 2)
        {
            Vector2 axis = new Vector2(1f, row * 0.63f).normalized;
            for (int link = -3; link <= 3; link++)
            {
                Vector2 center = axis * (link * 19f);
                float width = link % 2 == 0 ? 9f : 6f;
                DrawBar(mesh, center, axis, 15f, width + 2f, edge);
                DrawBar(mesh, center, axis, 12f, width, steel);
                DrawBar(mesh, center, axis, 7f, width - 4f, edge);
            }
        }
        DrawBar(mesh, Vector2.up * 8f, Vector2.right, 14f, 17f, edge);
        DrawBar(mesh, Vector2.up * 8f, Vector2.right, 10f, 13f, gold);
        DrawBar(mesh, Vector2.up * 8f, Vector2.right, 5f, 8f, edge);
        DrawBar(mesh, Vector2.down * 8f, Vector2.right, 21f, 16f, edge);
        DrawBar(mesh, Vector2.down * 8f, Vector2.right, 17f, 12f, gold);
        DrawBar(mesh, Vector2.down * 8f, Vector2.right, 4f, 7f, edge);
        int marks = Mathf.Min(_hits, 10);
        for (int i = 0; i < marks; i++)
        {
            Vector2 center = new((i - (marks - 1) * 0.5f) * 14f, -58f);
            DrawBar(mesh, center, Vector2.right, 7f, 8f, edge);
            DrawBar(mesh, center, Vector2.right, 4f, 5f, gold);
        }
    }

    /// <summary>주어진 방향과 중심을 기준으로 사슬 한 부분을 그린다.</summary>
    private static void DrawBar(VertexHelper mesh, Vector2 center, Vector2 axis, float halfLength, float halfWidth, Color32 tint)
    {
        Vector2 along = axis * halfLength;
        Vector2 across = new Vector2(-axis.y, axis.x) * halfWidth;
        int index = mesh.currentVertCount;
        mesh.AddVert(center - along - across, tint, Vector2.zero);
        mesh.AddVert(center - along + across, tint, Vector2.zero);
        mesh.AddVert(center + along + across, tint, Vector2.zero);
        mesh.AddVert(center + along - across, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
