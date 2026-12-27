using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

internal enum MonsterDefeatTheme
{
    Flame,
    Ice,
    Forest,
    Sand,
    Shadow
}

/// <summary>처치 시점의 한 장을 보관하고, 다음 적 뒤에서 원래 몸의 조각을 흩어지게 한다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MonsterDefeatGraphic : MaskableGraphic
{
    private const int _size = 256; // 잔해에만 사용하는 복사 텍스처의 한 변이다.
    private const int _maxColumns = 10; // 모래가 가장 잘게 부서질 때의 가로 분할 수다.
    private const int _maxRows = 9; // 모래가 가장 잘게 부서질 때의 세로 분할 수다.
    private const int _framesPerSecond = 30; // 두 슬롯이 같은 시간 간격으로 메시를 갱신하는 빈도다.
    private const float _splitStart = 0.11f; // 첫 조각이 분리되기 전까지 한 장으로 그리는 진행률이다.
    private static readonly int _flash = Shader.PropertyToID("_FlashAmount"); // 마지막 타격 직후의 섬광 세기다.

    private readonly Vector2[,] _grid = new Vector2[_maxColumns + 1, _maxRows + 1]; // 이웃한 두 조각이 공유할 절단선의 꼭짓점이다.
    private readonly Shard[] _shards = new Shard[_maxColumns * _maxRows]; // 처치마다 새 배열을 만들지 않고 조각을 재사용한다.
    private readonly System.Random _random = new(); // 전투와 드롭의 난수 흐름에 관여하지 않는 슬롯 전용 난수다.
    private int _count; // 이번 소재에 필요한 조각 수다.
    private RenderTexture _pose; // 원본 편성의 번들을 반환한 뒤에도 남는 피격 자세다.
    private Material _highlight; // 저주와 연소를 물려받지 않는 섬광 전용 머티리얼이다.
    private MonsterDefeatParticles _particles; // 불씨, 잎, 모래 등 몸통과 다른 속도로 사라지는 입자다.
    private MonsterDefeatTheme _theme; // 이번 처치의 파손 방식이다.
    private bool _rapid; // 같은 테마의 연속 처치에서 직전 절단선을 다시 쓸지 결정한다.
    private double _start; // 일시정지를 따르는 연출 시작 시각이다.
    private long _lastFrame; // 두 슬롯이 공유하는 시간 기준에서 마지막으로 그린 프레임 번호다.
    private float _duration; // 보스의 무게감을 반영한 몸통 소멸 시간이다.
    private float _progress; // 몸통이 완전히 사라질 때까지의 진행률이다.
    private Rect _bounds; // 원본 UI Image가 패딩을 제외하고 실제로 그리던 범위다.

    private struct Shard
    {
        public Vector2 A, B, C, D; // 조각의 왼쪽 아래부터 시계 방향으로 저장한 UV다.
        public Vector2 Center; // 회전과 축소의 중심이다.
        public Vector2 Velocity; // 한 주기 동안 이동할 정규화 좌표 거리다.
        public float Spin; // 한 주기 동안 회전할 각도다.
        public float Delay; // 타격 직후 자세를 유지하는 구간이다.
        public float Lifetime; // 분리된 뒤 사라질 때까지의 진행률 폭이다.
    }

    public override Texture mainTexture => _pose != null ? _pose : base.mainTexture;

    /// <summary>일반 적은 십의 자리, 구간 보스는 백의 자리로 같은 지역의 소재를 고른다.</summary>
    internal static MonsterDefeatTheme GetTheme(int id)
    {
        int region = id >= 100 ? id / 100 : id / 10;
        return region switch
        {
            1 => MonsterDefeatTheme.Flame,
            2 => MonsterDefeatTheme.Ice,
            3 => MonsterDefeatTheme.Forest,
            4 => MonsterDefeatTheme.Sand,
            _ => MonsterDefeatTheme.Shadow
        };
    }

    /// <summary>첫 처치 이전에 전용 캔버스 아래에 슬롯과 입자, 섬광 머티리얼과 복사 텍스처를 준비한다.</summary>
    internal static MonsterDefeatGraphic Create(Image source, RectTransform parent)
    {
        var root = new GameObject("MonsterDefeat", typeof(RectTransform), typeof(CanvasRenderer));
        root.layer = source.gameObject.layer;
        root.transform.SetParent(parent, false);
        var graphic = root.AddComponent<MonsterDefeatGraphic>();
        graphic.raycastTarget = false;
        graphic._particles = MonsterDefeatParticles.Create(graphic.rectTransform);
        if (source.material.HasProperty(_flash))
        {
            graphic._highlight = new Material(source.material.shader);
            graphic.material = graphic._highlight;
        }
        graphic._pose = new RenderTexture(_size, _size, 0, RenderTextureFormat.ARGB32)
        {
            name = "MonsterDefeatPose",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        graphic._pose.Create();
        root.SetActive(false);
        return graphic;
    }

    /// <summary>교체 전 피격 자세를 복사하고 같은 소재를 연속 처치하면 슬롯에 남은 간소화된 조각을 재사용한다.</summary>
    internal bool TryPlay(Image source, MonsterData target, MonsterDefeatTheme theme, bool rapid)
    {
        Sprite sprite = source.overrideSprite;
        if (sprite == null || sprite.texture == null)
        {
            return false;
        }

        // 앱 복귀 등으로 GPU 리소스가 사라진 경우에만 다시 만든다.
        if (!_pose.IsCreated() && !_pose.Create())
        {
            return false;
        }

        // 원본 편성이 다음 단계에서 바로 반환되므로 프레임 참조를 보관하지 않는다.
        Vector4 uv = DataUtility.GetOuterUV(sprite);
        RenderTexture previous = RenderTexture.active;
        try
        {
            Graphics.Blit(sprite.texture, _pose, new Vector2(uv.z - uv.x, uv.w - uv.y), new Vector2(uv.x, uv.y));
        }
        finally
        {
            RenderTexture.active = previous;
        }

        MatchImage(source.rectTransform, sprite);
        _duration = target.isBoss ? 0.46f : 0.32f;
        _start = Time.timeAsDouble;
        _lastFrame = (long)(_start * _framesPerSecond);
        _progress = 0f;
        if (!rapid || !_rapid || _theme != theme)
        {
            _theme = theme;
            _rapid = rapid;
            PrepareShards(_random);
        }
        _particles.Prepare(theme, target.isBoss, rapid, _random);
        gameObject.SetActive(true);
        UpdateFrame(0f);
        return true;
    }

    /// <summary>전용 캔버스 안에서 최근 잔해를 앞에 놓고 피벗, 피격 밀림, 크기와 투명 여백을 반영한다.</summary>
    private void MatchImage(RectTransform source, Sprite sprite)
    {
        rectTransform.SetAsLastSibling();
        rectTransform.anchorMin = source.anchorMin;
        rectTransform.anchorMax = source.anchorMax;
        rectTransform.pivot = source.pivot;
        rectTransform.sizeDelta = source.sizeDelta;
        rectTransform.anchoredPosition3D = source.anchoredPosition3D;
        rectTransform.localScale = source.localScale;
        rectTransform.localRotation = source.localRotation;

        Rect rect = source.rect;
        Vector4 padding = DataUtility.GetPadding(sprite);
        float x = rect.width / sprite.rect.width;
        float y = rect.height / sprite.rect.height;
        _bounds = Rect.MinMaxRect(rect.xMin + x * padding.x, rect.yMin + y * padding.y,
            rect.xMax - x * padding.z, rect.yMax - y * padding.w);
    }

    /// <summary>소재별 파편 비율을 유지하면서 연속 처치 시 분할 수를 줄이고 각 조각의 절단선과 궤적을 정한다.</summary>
    private void PrepareShards(System.Random random)
    {
        (int columns, int rows) = _theme switch
        {
            MonsterDefeatTheme.Forest => _rapid ? (7, 4) : (9, 5),
            MonsterDefeatTheme.Ice => _rapid ? (8, 5) : (10, 6),
            MonsterDefeatTheme.Sand => _rapid ? (9, 6) : (_maxColumns, _maxRows),
            _ => _rapid ? (7, 6) : (9, 8)
        };
        for (int y = 0; y <= rows; y++)
        {
            for (int x = 0; x <= columns; x++)
            {
                float u = x == 0 || x == columns ? x : x + ((float)random.NextDouble() - 0.5f) * 0.55f;
                float v = y == 0 || y == rows ? y : y + ((float)random.NextDouble() - 0.5f) * 0.55f;
                _grid[x, y] = new Vector2(u / columns, v / rows);
            }
        }

        _count = 0;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                ref Shard part = ref _shards[_count++];
                part.A = _grid[x, y];
                part.B = _grid[x, y + 1];
                part.C = _grid[x + 1, y + 1];
                part.D = _grid[x + 1, y];
                part.Center = (part.A + part.B + part.C + part.D) * 0.25f;
                Vector2 radial = part.Center - Vector2.one * 0.5f;
                float speed = (float)random.NextDouble();
                float lift = (float)random.NextDouble();
                part.Velocity = _theme switch
                {
                    MonsterDefeatTheme.Forest => new Vector2(0.12f + speed * 0.32f + radial.x * 0.7f, lift * 0.26f),
                    MonsterDefeatTheme.Ice => radial * (0.64f + speed) + new Vector2(0.21f, lift * 0.44f),
                    MonsterDefeatTheme.Sand => new Vector2(0.08f + speed * 0.45f, lift * 0.13f),
                    MonsterDefeatTheme.Shadow => new Vector2(-radial.x * 0.8f, 0.18f + lift * 0.5f),
                    _ => radial * 0.55f + new Vector2(0.2f + speed * 0.55f, lift * 0.56f)
                };
                part.Spin = (speed - 0.5f) * 4f;
                part.Delay = _splitStart + (float)random.NextDouble() * 0.09f;
                part.Lifetime = 0.55f + (float)random.NextDouble() * 0.25f;
            }
        }
    }

    /// <summary>두 슬롯의 메시 갱신 시점을 맞추고, 종료 여부는 프레임 생략과 관계없이 실제 경과 시간으로 정한다.</summary>
    private void Update()
    {
        if (Time.deltaTime <= 0f)
        {
            return;
        }
        double now = Time.timeAsDouble;
        float elapsed = (float)(now - _start);
        if (elapsed >= _particles.Duration)
        {
            gameObject.SetActive(false);
            return;
        }
        long frame = (long)(now * _framesPerSecond);
        if (frame != _lastFrame)
        {
            _lastFrame = frame;
            UpdateFrame(elapsed);
        }
    }

    /// <summary>몸통이 먼저 사라진 뒤에는 남은 입자만 갱신한다.</summary>
    private void UpdateFrame(float elapsed)
    {
        if (_progress < 1f)
        {
            _progress = Mathf.Clamp01(elapsed / _duration);
            if (_highlight != null)
            {
                _highlight.SetFloat(_flash, 0.54f * Mathf.Clamp01(1f - elapsed / 0.074f));
            }
            SetVerticesDirty();
        }
        _particles.UpdateFrame(elapsed);
    }

    /// <summary>반동은 사각형 하나로 그리고 분리 시점부터 흙과 나무는 가라앉히고 어둠은 위로 말아 올린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_progress >= 1f)
        {
            return;
        }

        float recoil = 0.065f * Mathf.SmoothStep(0f, 1f, _progress * 7f);
        if (_progress <= _splitStart)
        {
            Vector2 offset = Vector2.right * (recoil * _bounds.width);
            mesh.AddVert(_bounds.min + offset, Color.white, Vector2.zero);
            mesh.AddVert(new Vector2(_bounds.xMin, _bounds.yMax) + offset, Color.white, Vector2.up);
            mesh.AddVert(_bounds.max + offset, Color.white, Vector2.one);
            mesh.AddVert(new Vector2(_bounds.xMax, _bounds.yMin) + offset, Color.white, Vector2.right);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
            return;
        }

        for (int i = 0; i < _count; i++)
        {
            ref Shard part = ref _shards[i];
            float t = Mathf.Max(0f, (_progress - part.Delay) / part.Lifetime);
            if (t >= 1f)
            {
                continue;
            }
            Vector2 center = part.Center + part.Velocity * t;
            center.x += recoil;
            if (_theme == MonsterDefeatTheme.Shadow)
            {
                center.x += Mathf.Sin(6f * t + part.Center.y * 5f) * t * 0.24f;
            }
            else
            {
                bool heavy = _theme == MonsterDefeatTheme.Forest || _theme == MonsterDefeatTheme.Sand;
                center.y -= (heavy ? 1.45f : 0.81f) * t * t;
                float ground = Mathf.Min(part.Center.y, 0.12f);
                if (center.y < ground)
                {
                    float bounce = _theme == MonsterDefeatTheme.Sand ? 0f : 0.23f;
                    center.y = ground + Mathf.Min(0.06f, (ground - center.y) * bounce) * (1f - t);
                }
            }

            float scale = 1f - t * t;
            float angle = part.Spin * t;
            Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * scale;
            Color32 tint = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 2.7f));
            int first = mesh.currentVertCount;
            AddCorner(mesh, part.A, part.Center, center, axis, tint);
            AddCorner(mesh, part.B, part.Center, center, axis, tint);
            AddCorner(mesh, part.C, part.Center, center, axis, tint);
            AddCorner(mesh, part.D, part.Center, center, axis, tint);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }

    /// <summary>원본 UV를 유지하면서 조각의 중심을 기준으로 회전하고 축소한 꼭짓점을 추가한다.</summary>
    private void AddCorner(VertexHelper mesh, Vector2 uv, Vector2 origin, Vector2 center, Vector2 axis, Color32 tint)
    {
        Vector2 v = uv - origin;
        float x = center.x + v.x * axis.x - v.y * axis.y;
        float y = center.y + v.x * axis.y + v.y * axis.x;
        mesh.AddVert(_bounds.min + Vector2.Scale(new Vector2(x, y), _bounds.size), tint, uv);
    }

    /// <summary>씬이나 슬롯이 파괴될 때 복사한 자세와 전용 섬광 머티리얼을 해제한다.</summary>
    protected override void OnDestroy()
    {
        if (_pose != null)
        {
            _pose.Release();
            Destroy(_pose);
        }
        if (_highlight != null)
        {
            Destroy(_highlight);
        }
        base.OnDestroy();
    }
}
