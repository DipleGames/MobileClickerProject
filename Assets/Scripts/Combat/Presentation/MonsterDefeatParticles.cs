using UnityEngine;
using UnityEngine.UI;

/// <summary>처치된 적의 신체 파편과 함께 움직이는 소재별 입자를 단일 UI 메시로 표시한다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MonsterDefeatParticles : MaskableGraphic
{
    private struct Particle
    {
        public Vector2 Origin; // 몸통 사각형 안의 출발점이다.
        public Vector2 Velocity; // 초당 이동할 몸통 크기 비율이다.
        public float Delay; // 처치 후 입자가 출발할 때까지의 시간이다.
        public float Lifetime; // 출발부터 사라질 때까지의 시간이다.
        public float Radius; // 몸통 너비에 대한 입자 반지름의 비율이다.
        public float Phase; // 회전과 흔들림에 사용할 시작 각도다.
        public float Spin; // 초당 회전량이다.
        public bool Accent; // 큰 잎, 결정이나 별빛으로 그릴 입자를 구분한다.
    }

    private const int _regularCount = 36; // 일반 몬스터 한 마리의 기본 입자 수다.
    private const int _bossCount = 54; // 구간 보스 한 마리의 기본 입자 수다.
    private readonly Particle[] _particles = new Particle[_bossCount]; // 보스의 최대 입자 수만큼 한 번만 준비한다.
    private int _count; // 현재 처치에서 사용할 입자 개수다.
    private MonsterDefeatTheme _theme; // 파편의 궤적과 색상을 정하는 지역 소재다.
    private float _elapsed; // 몸통과 공유하는 처치 후 경과 시간이다.

    internal float Duration { get; private set; } // 마지막 입자까지 사라질 시각이다.

    /// <summary>몸통 슬롯과 같은 영역을 쓰는 입자 레이어를 만들고 터치 판정에서 제외한다.</summary>
    internal static MonsterDefeatParticles Create(RectTransform parent)
    {
        var layer = new GameObject("Debris", typeof(RectTransform), typeof(CanvasRenderer));
        layer.layer = parent.gameObject.layer;
        var rect = (RectTransform)layer.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        var particles = layer.AddComponent<MonsterDefeatParticles>();
        particles.raycastTarget = false;
        return particles;
    }

    /// <summary>전투 난수와 독립적으로 궤적을 정하고 연속 처치 때도 잎과 잔광의 비율을 유지하며 입자를 절반으로 줄인다.</summary>
    internal void Prepare(MonsterDefeatTheme theme, bool boss, bool rapid, System.Random random)
    {
        _theme = theme;
        _count = boss ? _bossCount : _regularCount;
        if (rapid)
        {
            _count /= 2;
        }
        Duration = boss ? 0.46f : 0.32f;
        for (int i = 0; i < _count; i++)
        {
            ref Particle p = ref _particles[i];
            float x = (float)random.NextDouble();
            float y = (float)random.NextDouble();
            float speed = (float)random.NextDouble();
            float size = (float)random.NextDouble();
            p.Accent = i % 3 == 0;
            p.Origin = new Vector2(0.28f + x * 0.49f, 0.23f + y * 0.42f);
            p.Velocity = new Vector2((x - 0.34f) * (2f + speed * 3f), 0.14f + 2.3f * y);
            p.Phase = size * Mathf.PI * 2f;
            p.Spin = (speed - 0.5f) * 32f;
            p.Delay = 0.025f + (float)random.NextDouble() * 0.057f;
            p.Lifetime = 0.17f + (float)random.NextDouble() * 0.19f;
            p.Radius = 0.005f + size * 0.009f;

            switch (theme)
            {
                case MonsterDefeatTheme.Forest when p.Accent:
                    p.Origin.y += 0.12f;
                    p.Velocity *= 0.77f;
                    p.Lifetime += 0.34f;
                    p.Radius *= 2.5f;
                    break;
                case MonsterDefeatTheme.Sand:
                    p.Origin.y = 0.12f + 0.17f * y;
                    p.Velocity.y *= 0.48f;
                    p.Delay += 0.05f;
                    p.Lifetime += 0.12f;
                    break;
                case MonsterDefeatTheme.Shadow:
                    p.Velocity = new Vector2((x - 0.5f) * 0.64f, 0.43f + 1.2f * speed);
                    p.Lifetime += 0.23f;
                    break;
            }
            if (boss)
            {
                p.Lifetime *= 1.2f;
                p.Radius *= 1.22f;
            }
            Duration = Mathf.Max(Duration, p.Delay + p.Lifetime);
        }
    }

    /// <summary>몸통에서 전달한 누적 시간으로 재사용한 입자의 재생 위치를 맞춘다.</summary>
    internal void UpdateFrame(float elapsed)
    {
        _elapsed = elapsed;
        SetVerticesDirty();
    }

    /// <summary>불씨와 결정은 튕겨 나가고 나뭇잎은 감속하며 떨어진다. 모래는 땅에 퍼지고 어둠은 피어오른다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        for (int i = 0; i < _count; i++)
        {
            ref Particle p = ref _particles[i];
            float time = _elapsed - p.Delay;
            float progress = time / p.Lifetime;
            if (progress < 0f || progress >= 1f)
            {
                continue;
            }

            float angle = p.Phase + p.Spin * time;
            Vector2 position = p.Origin + p.Velocity * time;
            if (_theme == MonsterDefeatTheme.Forest && p.Accent)
            {
                position = p.Origin + p.Velocity * (time / (1f + 4f * time));
                position.x += Mathf.Sin(11f * time) * Mathf.Cos(p.Phase) * 0.11f;
                position.y -= 1.7f * time * time;
            }
            else if (_theme == MonsterDefeatTheme.Shadow)
            {
                position.x += Mathf.Sin(angle) * 0.13f;
            }
            else
            {
                position.y -= (_theme == MonsterDefeatTheme.Sand ? 2.8f : 5.5f) * time * time;
            }

            position.y = Mathf.Max(0.13f, position.y);
            Vector2 center = rect.min + Vector2.Scale(position, rect.size);
            center = new Vector2(Mathf.Round(center.x), Mathf.Round(center.y));
            float radius = rect.width * p.Radius * (1f - progress * progress);
            float alpha = Mathf.Clamp01((1f - progress) * 3.5f);
            DrawParticle(mesh, center, radius, angle, alpha, p.Accent);
        }
    }

    /// <summary>얼음과 나무만 회전축을 계산하고 나머지는 고정 축으로 불씨, 모래 먼지와 잔광을 그린다.</summary>
    private void DrawParticle(VertexHelper mesh, Vector2 center, float radius, float angle, float alpha, bool accent)
    {
        Vector2 right = Vector2.right * radius;
        Vector2 up = Vector2.up * radius;
        if (_theme == MonsterDefeatTheme.Ice || _theme == MonsterDefeatTheme.Forest)
        {
            right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            up = new Vector2(-right.y, right.x);
        }
        switch (_theme)
        {
            case MonsterDefeatTheme.Flame:
                AddQuad(mesh, center, right * 1.9f, up * 1.9f, new Color(1f, 0.19f, 0.01f, alpha * 0.23f));
                AddQuad(mesh, center, right, up, new Color(1f, accent ? 0.9f : 0.49f, 0.12f, alpha));
                break;
            case MonsterDefeatTheme.Ice:
                AddDiamond(mesh, center, right * 2.4f, up, new Color(0.17f, 0.67f, 1f, alpha));
                AddDiamond(mesh, center + up * 0.23f, right * 1.8f, up * 0.47f, new Color(0.8f, 1f, 1f, alpha));
                break;
            case MonsterDefeatTheme.Forest:
                if (accent)
                {
                    AddDiamond(mesh, center, right, up * 0.61f, new Color(0.51f, 0.69f, 0.16f, alpha));
                    AddQuad(mesh, center, right * 0.78f, up * 0.09f, new Color(0.9f, 0.92f, 0.42f, alpha));
                }
                else
                {
                    AddQuad(mesh, center, right * 1.6f, up * 0.42f, new Color(0.81f, 0.53f, 0.3f, alpha));
                }
                break;
            case MonsterDefeatTheme.Sand:
                if (accent)
                {
                    AddQuad(mesh, center, right * 4f, up * 2f, new Color(0.91f, 0.6f, 0.3f, alpha * 0.26f));
                }
                AddQuad(mesh, center, right, up, new Color(1f, 0.82f, 0.46f, alpha));
                break;
            case MonsterDefeatTheme.Shadow:
                AddDiamond(mesh, center, right * 2f, up * 3f, new Color(0.45f, 0.24f, 0.66f, alpha * 0.54f));
                if (accent)
                {
                    AddDiamond(mesh, center, right, up * 1.7f, new Color(0.54f, 1f, 0.87f, alpha));
                }
                break;
        }
    }

    /// <summary>두 반축에 맞춰 두께가 일정한 사각형을 추가한다.</summary>
    private static void AddQuad(VertexHelper mesh, Vector2 center, Vector2 right, Vector2 up, Color32 tint)
    {
        AddDiamond(mesh, center, right + up, up - right, tint);
    }

    /// <summary>서로 마주 보는 두 쌍의 꼭짓점으로 마름모를 추가한다.</summary>
    private static void AddDiamond(VertexHelper mesh, Vector2 center, Vector2 axis, Vector2 normal, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center - axis, tint, Vector2.zero);
        mesh.AddVert(center + normal, tint, Vector2.zero);
        mesh.AddVert(center + axis, tint, Vector2.zero);
        mesh.AddVert(center - normal, tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
