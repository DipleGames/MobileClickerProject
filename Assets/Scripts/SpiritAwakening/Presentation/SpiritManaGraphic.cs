using UnityEngine;
using UnityEngine.UI;

/// <summary>정령 외곽의 구슬과 평타 강화 고리를 한 UI 메시로 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SpiritManaGraphic : MaskableGraphic
{
    private static readonly Color _blue = new Color32(36, 190, 255, 255); // 마력 충전과 일반 방출의 빛이다.
    private static readonly Color _violet = new Color32(191, 95, 255, 255); // 폭주 준비와 발동의 빛이다.
    private static readonly Color _gold = new Color32(255, 191, 55, 255); // 정령 평타가 강화되는 동안의 빛이다.
    private const float PulseDuration = 0.24f; // 방출 파동이 사라지기까지의 전투 시간이다.
    private float _charge; // 모여드는 입자의 밝기다.
    private int _orbs; // 공전하는 방출 구슬 수다.
    private bool _ready; // 다음 방출이 폭주인지 나타낸다.
    private bool _attuned; // 정령에게 마력 주입이 적용 중인지 나타낸다.
    private Vector2 _ringCenter; // 정령 중심을 기준으로 한 금빛 고리의 위치다.
    private float _pulseLeft; // 진행 중인 방출 파동의 남은 시간이다.
    private Color _pulseColor; // 발사 직후 누적이 바뀌어도 유지할 이번 방출의 색이다.

    /// <summary>정령의 마력 주입 고리 위치를 갱신하고 표시할 상태가 있을 때만 연출을 활성화한다.</summary>
    public void SetManaState(float charge, int orbs, bool ready, bool attuned, Vector2 ringCenter)
    {
        _charge = charge;
        _orbs = orbs;
        _ready = ready;
        _attuned = attuned;
        _ringCenter = ringCenter;
        gameObject.SetActive(charge > 0f || orbs > 0 || attuned || _pulseLeft > 0f);
    }

    /// <summary>방출한 탄에 맞춰 짧은 파동을 시작한다.</summary>
    public void PlayPulse(bool overload)
    {
        _pulseLeft = PulseDuration;
        _pulseColor = overload ? _violet : _blue;
        gameObject.SetActive(true);
    }

    /// <summary>비활성화한 연출이 다음 전투에 이어지지 않도록 파동 시간을 지운다.</summary>
    protected override void OnDisable()
    {
        _pulseLeft = 0f;
        base.OnDisable();
    }

    /// <summary>일시정지 중에는 연출 시간을 멈추고 마지막 파동이 끝나면 빈 메시 갱신을 중단한다.</summary>
    private void LateUpdate()
    {
        if (!Application.isPlaying || Time.deltaTime <= 0f)
        {
            return;
        }
        _pulseLeft = Mathf.Max(0f, _pulseLeft - Time.deltaTime);
        if (_pulseLeft == 0f && _charge == 0f && _orbs == 0 && !_attuned)
        {
            gameObject.SetActive(false);
            return;
        }
        SetVerticesDirty();
    }

    /// <summary>정령의 각성 크기에 맞춘 궤도와 발사 파동, 평타 강화 고리를 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * 0.5f + 10f;
        float time = Time.time;
        Color tint = _ready ? _violet : _blue;
        if (_charge > 0f)
        {
            DrawCharge(mesh, time, radius, tint);
        }
        for (int i = 0; i < _orbs; i++)
        {
            float phase = time * 2.6f + i * 2f * Mathf.PI / _orbs;
            DrawOrb(mesh, phase, radius, tint);
        }
        if (_pulseLeft > 0f)
        {
            DrawPulse(mesh, radius, 1f - _pulseLeft / PulseDuration);
        }
        if (_attuned)
        {
            DrawAttunement(mesh, time, radius);
        }
    }

    /// <summary>작은 별빛을 바깥에서 안으로 모으되 용사의 머리와 가까운 오른쪽 아래는 비운다.</summary>
    private void DrawCharge(VertexHelper mesh, float time, float radius, Color tint)
    {
        for (int i = 0; i < 8; i++)
        {
            float progress = Mathf.Repeat(time * 1.4f + i * 0.37f, 1f);
            float angle = i * 0.66f + progress * 0.25f;
            Vector2 point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius + 15f - 24f * progress);
            DrawSpark(mesh, point, tint, _charge * Mathf.Sin(progress * Mathf.PI));
        }
    }

    /// <summary>구슬의 꼬리를 짧게 남기고 궤도의 아래쪽을 들어 올려 정령 아래를 비운다.</summary>
    private static void DrawOrb(VertexHelper mesh, float phase, float radius, Color tint)
    {
        for (int i = 10; i >= 0; i--)
        {
            float angle = phase - i * 0.052f;
            Vector2 point = new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.87f + 8f);
            if (i > 0)
            {
                DrawPixel(mesh, point, 3f, 3f, tint, (11 - i) * 0.07f);
                continue;
            }
            DrawPixel(mesh, point, 22f, 14f, tint, 0.12f);
            DrawPixel(mesh, point, 14f, 22f, tint, 0.12f);
            DrawPixel(mesh, point, 14f, 10f, tint, 0.9f);
            DrawPixel(mesh, point, 10f, 14f, tint, 0.9f);
            DrawPixel(mesh, point, 8f, 6f, Color.white, 1f);
            DrawPixel(mesh, point, 6f, 8f, Color.white, 1f);
        }
    }

    /// <summary>발사 방향으로 퍼졌다가 사라지는 얇은 빛의 호를 그린다.</summary>
    private void DrawPulse(VertexHelper mesh, float radius, float progress)
    {
        Vector2 center = Vector2.right * (radius - 10f + 32f * progress);
        for (int i = -12; i <= 12; i++)
        {
            float angle = i * 0.16f;
            Vector2 point = center + new Vector2(Mathf.Cos(angle) * 12f, Mathf.Sin(angle) * 27f) * (0.4f + progress);
            DrawPixel(mesh, point, 3f, 4f, _pulseColor, 1f - progress);
        }
    }

    /// <summary>마력 주입 중 정령 하단을 감싸는 금빛 고리와 양옆으로 올라오는 불티를 그린다.</summary>
    private void DrawAttunement(VertexHelper mesh, float time, float radius)
    {
        float width = radius - 16f;
        for (int i = 0; i < 80; i++)
        {
            float angle = i * Mathf.PI / 40f;
            Vector2 point = _ringCenter + new Vector2(width * Mathf.Cos(angle), 8f * Mathf.Sin(angle));
            float light = 0.65f + 0.3f * Mathf.Cos(angle * 2f - time * 5f);
            DrawPixel(mesh, point, 5f, 5f, _gold, light * 0.2f);
            DrawPixel(mesh, point, 5f, 2f, _gold, light);
        }
        for (int i = 0; i < 6; i++)
        {
            float rise = Mathf.Repeat(time * 0.9f + i * 0.37f, 1f);
            float side = i % 2 == 0 ? 1f : -1f;
            Vector2 point = _ringCenter + new Vector2(side * (width + 4f * Mathf.Sin(i + time * 3f)), rise * 54f);
            DrawSpark(mesh, point, _gold, Mathf.Sin(rise * Mathf.PI));
        }
    }

    /// <summary>픽셀 십자와 밝은 중심을 겹쳐 반짝이는 점을 만든다.</summary>
    private static void DrawSpark(VertexHelper mesh, Vector2 point, Color tint, float light)
    {
        DrawPixel(mesh, point, 8f, 2f, tint, light);
        DrawPixel(mesh, point, 2f, 9f, tint, light);
        DrawPixel(mesh, point, 3f, 3f, Color.white, light);
    }

    /// <summary>도트의 경계를 정수 좌표에 맞춰 단색 사각형 하나를 추가한다.</summary>
    private static void DrawPixel(VertexHelper mesh, Vector2 point, float width, float height, Color tint, float opacity)
    {
        float x = Mathf.Round(point.x - width * 0.5f);
        float y = Mathf.Round(point.y - height * 0.5f);
        tint.a = opacity;
        int index = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x, y + height), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x + width, y + height), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x + width, y), tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
