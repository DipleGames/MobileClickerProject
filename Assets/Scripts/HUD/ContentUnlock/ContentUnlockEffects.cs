using UnityEngine;
using UnityEngine.UI;

/// <summary>한 UI 메시로 회전하는 두 광륜, 모이는 빛, 비행 잔상과 도착 섬광을 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ContentUnlockEffects : MaskableGraphic
{
    [SerializeField] private Color _light = new Color32(117, 247, 255, 255); // 안쪽 광륜과 궤적의 빛이다.
    [SerializeField] private Color _accent = new Color32(255, 210, 115, 255); // 바깥 별과 도착 지점의 빛이다.
    [SerializeField] private Color _aura = new Color32(136, 65, 255, 255); // 배경 위로 퍼지는 색이다.

    private float _time; // 등장 이후의 실제 시간이다.
    private float _art; // 중앙 장식의 불투명도다.
    private float _pulse; // 처음 아이콘을 드러내는 섬광이다.
    private float _flight; // 현재 비행 진행률이다.
    private Vector2 _target; // 광륜 중심에서 HUD까지의 거리다.
    private float _arrival; // 도착 후 잔광의 진행률이다.

    /// <summary>아이콘과 장식이 같은 경로를 따라가도록 현재 프레임의 값을 전달한다.</summary>
    internal void SetFrame(float time, float art, float pulse, float flight, Vector2 target, float arrival)
    {
        _time = time;
        _art = art;
        _pulse = pulse;
        _flight = flight;
        _target = target;
        _arrival = arrival;
        SetVerticesDirty();
    }

    /// <summary>긴 화면에서도 아이콘이 가장자리를 벗어나지 않도록 휘어지는 거리를 제한한다.</summary>
    internal static Vector2 GetFlightOffset(Vector2 target, float flight)
    {
        Vector2 bend = Vector2.ClampMagnitude(new Vector2(target.y, -target.x) * 0.30f, 156f);
        return target * flight + bend * (4f * flight * (1f - flight));
    }

    /// <summary>아이콘이 중앙에 있을 때와 버튼으로 이동할 때 필요한 장식만 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_art > 0f)
        {
            DrawHalo(mesh);
            DrawSparks(mesh);
        }
        if (_flight > 0f)
        {
            DrawTrail(mesh);
        }
    }

    /// <summary>바깥쪽으로 사라지는 보랏빛과 반대 방향으로 회전하는 두 원을 그린다.</summary>
    private void DrawHalo(VertexHelper mesh)
    {
        AddGlow(mesh, Vector2.zero, new Vector2(488, 488), _aura, 0.68f * _art);
        AddGlow(mesh, Vector2.zero, new Vector2(236, 236), _light, 0.54f * _art);
        float opening = Mathf.SmoothStep(0f, 1f, (_time - 0.64f) / 0.48f);
        float opacity = _art * opening;
        for (int ring = 0; ring < 2; ring++)
        {
            float angle = _time * (ring == 0 ? 0.28f : -0.28f);
            float radius = (182f + 23f * ring + 24f * _pulse) * opening;
            Color tint = ring == 0 ? _light : _accent;
            for (int i = 0; i < 128; i++)
            {
                float start = angle + i * Mathf.PI / 64f;
                Vector2 a = Direction(start);
                if (i % 16 == 0)
                {
                    AddStar(mesh, a * radius, 10f, tint, opacity);
                    continue;
                }
                Vector2 b = Direction(start + Mathf.PI / 64f);
                AddBand(mesh, a, b, radius, radius + 2f, tint, opacity * 0.65f, opacity * 0.65f);
                if (ring == 0 && i % 4 == 2)
                {
                    AddBand(mesh, a, b, 93f, 265f + 89f * Mathf.Sin(i), _light, opacity * 0.31f, 0f);
                }
            }
        }
        AddGlow(mesh, Vector2.zero, new Vector2(578, 56), Color.white, _pulse);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 start = new Vector2(247f * side, -306f);
            AddStar(mesh, start, 19f, _accent, opacity);
            AddGlow(mesh, start + Vector2.right * (98f * side), new Vector2(116f, 2f), _accent, opacity);
        }
    }

    /// <summary>고정된 위상으로 별빛이 중심에 모였다가 위로 흩어지도록 한다.</summary>
    private void DrawSparks(VertexHelper mesh)
    {
        for (int i = 0; i < 76; i++)
        {
            float phase = Mathf.Repeat(i * 0.618f, 1f);
            if (_time < 1.12f)
            {
                float inward = Mathf.SmoothStep(0f, 1f, (_time - phase * 0.39f) / 0.73f);
                Vector2 point = Direction(i * 2.4f + inward * 1.9f) * (450f * (1f - inward));
                AddStar(mesh, point, 7f + 5f * phase, _light, Mathf.Sin(inward * Mathf.PI));
            }
            float rise = Mathf.Repeat(phase + _time * (0.07f + 0.023f * (i % 5)), 1f);
            float x = Mathf.Sin(i * 2.39f) * 474f + 18f * Mathf.Sin(i + _time * 2f);
            Vector2 pos = new Vector2(x, Mathf.Lerp(-650f, 420f, rise));
            float alpha = Mathf.Sin(rise * Mathf.PI) * _art;
            if (pos.y < -240f && Mathf.Abs(x) < 400f)
            {
                alpha *= 0.15f;
            }
            AddStar(mesh, pos, i % 7 == 0 ? 10f : 4f, i % 5 == 0 ? _accent : _light, alpha);
        }
    }

    /// <summary>이동 경로에 짧은 빛을 남기고 실제 버튼에 도달하면 별빛을 퍼뜨린다.</summary>
    private void DrawTrail(VertexHelper mesh)
    {
        float fade = 1f - _arrival;
        for (int i = 0; i < 26; i++)
        {
            float phase = i / 26f;
            float progress = Mathf.Max(0f, _flight - phase * 0.47f * fade);
            Vector2 point = GetFlightOffset(_target, progress);
            float alpha = (1f - phase) * fade;
            AddGlow(mesh, point, Vector2.one * (48f - 36f * phase), _light, 0.26f * alpha);
            point += Direction(i * 3.8f) * (48f * phase);
            AddStar(mesh, point, 6f, i % 4 == 0 ? _accent : _light, alpha);
        }
        if (_arrival > 0f)
        {
            AddGlow(mesh, _target, new Vector2(185, 34), _accent, fade);
            for (int i = 0; i < 14; i++)
            {
                Vector2 pos = _target + Direction(i * Mathf.PI / 7f) * (47f + 79f * _arrival);
                AddStar(mesh, pos, 14f * fade, i % 2 == 0 ? _accent : _light, fade);
            }
        }
    }

    /// <summary>라디안 각도를 단위 방향 벡터로 바꾼다.</summary>
    private static Vector2 Direction(float angle)
    {
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    /// <summary>두 방향 사이의 원호 조각에 안쪽과 바깥쪽 밝기를 지정한다.</summary>
    private static void AddBand(VertexHelper mesh, Vector2 a, Vector2 b, float inner, float outer, Color tint, float start, float end)
    {
        int index = mesh.currentVertCount;
        tint.a = start;
        mesh.AddVert(a * inner, tint, Vector2.zero);
        mesh.AddVert(b * inner, tint, Vector2.zero);
        tint.a = end;
        mesh.AddVert(b * outer, tint, Vector2.zero);
        mesh.AddVert(a * outer, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }

    /// <summary>투명한 가장자리까지 중심 색이 퍼지는 타원을 만든다.</summary>
    private static void AddGlow(VertexHelper mesh, Vector2 center, Vector2 size, Color tint, float alpha)
    {
        int index = mesh.currentVertCount;
        tint.a = alpha;
        mesh.AddVert(center, tint, Vector2.zero);
        tint.a = 0f;
        for (int i = 0; i <= 32; i++)
        {
            mesh.AddVert(center + Vector2.Scale(size, Direction(i * Mathf.PI / 16f)), tint, Vector2.zero);
            if (i > 0)
            {
                mesh.AddTriangle(index, index + i + 1, index + i);
            }
        }
    }

    /// <summary>교차하는 두 마름모로 픽셀 별을 그린다.</summary>
    private static void AddStar(VertexHelper mesh, Vector2 position, float size, Color tint, float alpha)
    {
        tint.a = Mathf.Clamp01(alpha);
        for (int i = 0; i < 2; i++)
        {
            Vector2 x = Vector2.right * (i == 0 ? size : size * 0.24f);
            Vector2 y = Vector2.up * (i == 0 ? size * 0.24f : size);
            int index = mesh.currentVertCount;
            mesh.AddVert(position + y, tint, Vector2.zero);
            mesh.AddVert(position + x, tint, Vector2.zero);
            mesh.AddVert(position - y, tint, Vector2.zero);
            mesh.AddVert(position - x, tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
