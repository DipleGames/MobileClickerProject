using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>구간별 재질 효과를 몸체 메시 끝에 붙이고 기존 피격 머티리얼로 함께 그린다.</summary>
internal sealed partial class MonsterDetailMotion
{
    // UIHitFlash의 종류 번호와 일치한다. Heat와 Lava는 같은 열기 시트를 밝기만 달리해 쓴다.
    private enum Detail
    {
        Plume,
        Heat,
        Lava,
        Frost,
        Leaf,
        Gold,
        Wisp
    }

    private const string _keyword = "MONSTER_DETAIL"; // 광맥과 계층 보스가 쓰는 변형과 동시에 켜지지 않는다.
    private static readonly int _atlasId = Shader.PropertyToID("_MonsterDetailAtlas"); // 24장씩 담은 구간 공용 시트다.
    private static readonly int _frameId = Shader.PropertyToID("_MonsterDetailFrame"); // 효과 정점에서 읽을 공통 재생 위치다.
    private static readonly int _blendId = Shader.PropertyToID("_MonsterSrcBlend"); // 일반 전투에서만 미리 알파를 곱한 색으로 합성한다.
    private Anchor[] _anchors; // 현재 몬스터의 부착 지점이다.
    private Material _material; // MonsterPresentation이 만든 전투 대상 전용 인스턴스다.
    private float _frame; // 0~24 사이의 소수 프레임을 유지해 낮은 프레임률에서도 재생 시간을 맞춘다.
    private int _startFrame; // 연속 교체와 같은 적의 재등장 때도 시작 박자를 분산한다.
    private float _fps; // 불꽃과 열기는 16장, 느린 재질 효과는 초당 10장씩 넘긴다.

    /// <summary>현재 몬스터에 함께 그릴 재질 효과가 있는지 반환한다.</summary>
    internal bool IsActive => _anchors != null;

    /// <summary>한 부위의 방향과 크기, 대기 및 피격 원화 12장의 기준점을 보관한다.</summary>
    private readonly struct Anchor
    {
        internal readonly Vector2 Right; // 시계 방향으로 회전한 시트 한 칸의 가로 벡터다.
        internal readonly Vector2 Down; // 원화의 아래쪽을 기준으로 한 세로 벡터다.
        internal readonly Detail Kind; // 부위마다 사용할 시트 영역과 합성 방식을 구분한다.
        internal readonly (int x, int y)[] Points; // 362px 원화 좌상단 기준 Idle 01~06, Hit 01~06 순서다.

        /// <summary>공유 좌표표를 만들 때만 각도와 크기를 두 축의 길이로 환산한다.</summary>
        internal Anchor(float angle, float scale, Detail kind, params (int x, int y)[] points)
        {
            float radians = angle * Mathf.Deg2Rad;
            float size = kind == Detail.Plume ? 96f : kind is Detail.Heat or Detail.Lava ? 64f : 48f;
            Right = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (scale * size);
            Down = new Vector2(-Right.y, Right.x);
            Kind = kind;
            Points = points;
        }
    }

    /// <summary>스테이지 편성에만 효과를 붙이고 전투용 난수에 영향을 주지 않도록 시작 프레임을 순환한다.</summary>
    internal void Begin(int id, Material material)
    {
        int index = MonsterIdleLift.GetRow(id);
        if (index < 0 || material == null || !material.HasProperty(_atlasId) || material.GetTexture(_atlasId) == null)
        {
            return;
        }

        _anchors = _tracks[index];
        _fps = index < 10 ? 16f : 10f;
        _material = material;
        _material.EnableKeyword(_keyword);
        _material.SetFloat(_blendId, (float)BlendMode.One);
        _startFrame = (_startFrame + 7) % 24;
        _frame = (id * 4 + _startFrame) % 24;
        _material.SetFloat(_frameId, _frame);
    }

    /// <summary>대상을 교체하기 전에 기본 피격 합성으로 되돌리고 이전 자세의 부착점을 놓는다.</summary>
    internal void Stop()
    {
        if (_material != null)
        {
            _material.DisableKeyword(_keyword);
            _material.SetFloat(_blendId, (float)BlendMode.SrcAlpha);
            _material = null;
        }
        _anchors = null;
    }

    /// <summary>표시 프레임이 넘어갈 때만 시트 위치를 갱신해 UI 메시 재생성을 피한다.</summary>
    internal void Tick(float deltaTime)
    {
        if (_anchors == null)
        {
            return;
        }

        int previous = (int)_frame;
        _frame = Mathf.Repeat(_frame + deltaTime * _fps, 24f);
        if (previous != (int)_frame)
        {
            _material.SetFloat(_frameId, (int)_frame);
        }
    }

    /// <summary>현재 클립의 원화 번호에 맞춰 각 부위의 효과를 네 정점으로 붙인다.</summary>
    internal void Append(VertexHelper mesh, MonsterBodyMotion body, Rect rect, Color32 color, float correction, int pose)
    {
        for (int i = 0; i < _anchors.Length; i++)
        {
            ref readonly Anchor anchor = ref _anchors[i];
            var point = anchor.Points[pose];
            Vector2 origin = new Vector2(point.x, point.y) - anchor.Right * 0.5f - anchor.Down * (anchor.Kind == Detail.Plume ? 80f / 96f : 0.5f);
            int start = mesh.currentVertCount;
            // UV0.x의 정수부는 2부터 시작하는 부위 번호, 소수부는 가로 방향이다. 세로 방향은 종류별로 두 칸씩 쓴다.
            float u = 2f + i;
            float v = 2f * (int)anchor.Kind;
            mesh.AddVert(body.GetDetailPosition(origin, rect, correction), color, new Vector2(u, v));
            mesh.AddVert(body.GetDetailPosition(origin + anchor.Right, rect, correction), color, new Vector2(u + 0.5f, v));
            mesh.AddVert(body.GetDetailPosition(origin + anchor.Right + anchor.Down, rect, correction), color, new Vector2(u + 0.5f, v + 1f));
            mesh.AddVert(body.GetDetailPosition(origin + anchor.Down, rect, correction), color, new Vector2(u, v + 1f));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
