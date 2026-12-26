using UnityEngine;
using UnityEngine.UI;

/// <summary>대형 초상에 관절을 움직일 정점을 추가하고 보스 시간에 맞춰 동작과 소멸을 재생한다.</summary>
[RequireComponent(typeof(Image))]
public sealed class LayerBossPortrait : BaseMeshEffect
{
    private const int Columns = 48; // 원화의 관절과 소품이 움직일 격자 해상도
    private static readonly int _castId = Shader.PropertyToID("_LayerCast"); // 들어 올리기, 방어, 방출, 적중 잔광
    private static readonly int _poseId = Shader.PropertyToID("_LayerPose"); // 호흡과 소품의 회전 위상
    private static readonly int _lightId = Shader.PropertyToID("_LayerLight"); // 발광 세기와 처치 연출 진행도
    private static readonly int _accentId = Shader.PropertyToID("_LayerAccent"); // 보스별 잔광 색
    private static readonly int _targetId = Shader.PropertyToID("_LayerTarget"); // 소멸이 시작될 핵의 위치

    private Material _material; // 현재 몬스터의 피격 및 저주 머티리얼
    private string _keyword; // 현재 초상의 관절 배치
    private int _frame; // 직전에 표시한 도트 애니메이션 프레임
    private float _woundRatio; // 잃은 체력에 따른 핵의 발광 강도
    private Vector4 _cast; // 퇴장으로 이어질 마지막 시전 자세
    private Vector4 _light; // 마지막 전투 프레임에서 퇴장으로 이어지는 빛

    /// <summary>원화와 피격 셰이더가 지원하는 관절만 켜고, 사용할 수 없으면 원화를 그대로 표시한다.</summary>
    public void Begin(LayerBossDefinition boss)
    {
        Material material = graphic.material;
        if (material == null || !material.HasProperty(_poseId))
        {
            return;
        }

        _keyword = boss.style switch
        {
            LayerBossStyle.Volkarn => "VOLKARN_PORTRAIT",
            LayerBossStyle.Nereia => "NEREIA_PORTRAIT",
            LayerBossStyle.Erdanok => "ERDANOK_PORTRAIT",
            LayerBossStyle.Chronos => "CHRONOS_PORTRAIT",
            _ => null
        };
        if (_keyword == null)
        {
            return;
        }

        _material = material;
        _material.EnableKeyword(_keyword);
        _material.SetColor(_accentId, boss.accent);
        _material.SetVector(_targetId, new Vector4(boss.target.x, 1f - boss.target.y, 0f, 0f));
        _cast = Vector4.zero;
        _material.SetVector(_castId, _cast);
        _light = Vector4.zero;
        _woundRatio = 0f;
        _frame = -1;
        graphic.SetVerticesDirty();
    }

    /// <summary>원화 교체 때만 사각형을 세분화한다. 프레임별 관절 계산은 정점 셰이더에서 처리한다.</summary>
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (_material == null || !IsActive() || mesh.currentVertCount != 4)
        {
            return;
        }

        UIVertex start = default;
        UIVertex end = default;
        mesh.PopulateUIVertex(ref start, 0);
        mesh.PopulateUIVertex(ref end, 2);
        mesh.Clear();
        int stride = Columns + 1;
        for (int row = 0; row <= Columns; row++)
        {
            float v = (float)row / Columns;
            for (int column = 0; column <= Columns; column++)
            {
                float u = (float)column / Columns;
                UIVertex vertex = start;
                vertex.position.x = Mathf.Lerp(start.position.x, end.position.x, u);
                vertex.position.y = Mathf.Lerp(start.position.y, end.position.y, v);
                vertex.uv0.x = Mathf.Lerp(start.uv0.x, end.uv0.x, u);
                vertex.uv0.y = Mathf.Lerp(start.uv0.y, end.uv0.y, v);
                mesh.AddVert(vertex);
                if (row > 0 && column > 0)
                {
                    int index = row * stride + column;
                    mesh.AddTriangle(index - stride - 1, index - 1, index);
                    mesh.AddTriangle(index, index - stride, index - stride - 1);
                }
            }
        }
    }

    /// <summary>남은 체력에 따라 맥동의 세기를 정한다.</summary>
    public void SetWoundRatio(float ratio)
    {
        _woundRatio = Mathf.Clamp01(ratio);
    }

    /// <summary>등장 연출에서는 호흡과 소품의 대기 동작만 재생한다.</summary>
    public void UpdateIdle(float elapsed)
    {
        UpdatePose(elapsed, BossGesture.Idle, 0f, false);
    }

    /// <summary>호흡과 시전을 같은 12fps에 맞추고 동작 정점부터 잔광을 줄인다.</summary>
    public void UpdatePose(float elapsed, BossGesture gesture, float strength, bool hasHit)
    {
        int frame = Mathf.FloorToInt(elapsed * 12f);
        if (_material == null || _frame == frame)
        {
            return;
        }

        _frame = frame;
        _cast = new Vector4(
            gesture == BossGesture.Raise ? strength : 0f,
            gesture == BossGesture.Guard ? strength : 0f,
            gesture == BossGesture.Burst ? strength : 0f,
            hasHit ? strength * strength : 0f);
        _material.SetVector(_castId, _cast);

        float t = frame / 12f;
        float breath = t * 1.92f;
        _material.SetVector(_poseId, new Vector4(
            Mathf.Sin(breath), Mathf.Sin(breath - 0.9f), Mathf.Sin(t * 2.76f), Mathf.Sin(t * 3.53f - 0.6f)));
        _light.x = (0.52f + 0.36f * Mathf.Sin(breath * 2f) + 0.12f * Mathf.Sin(t * 9f)) * (0.55f + _woundRatio);
        _light.y = Mathf.Repeat(t, 1f);
        _material.SetVector(_lightId, _light);
    }

    /// <summary>마지막 시전 자세를 거두며 핵을 밝힌 뒤 보스별 방향으로 흩어지게 한다.</summary>
    public void UpdateDefeat(float time, float shatterTime)
    {
        if (_material == null)
        {
            return;
        }

        _light.z = Mathf.SmoothStep(0f, 1f, time / shatterTime);
        _material.SetVector(_castId, _cast * (1f - _light.z));
        _light.w = Mathf.Clamp01((time - shatterTime) / 1.15f);
        _material.SetVector(_lightId, _light);
    }

    /// <summary>공용 머티리얼을 일반 전투로 넘기기 전에 원화 전용 셰이더를 끈다.</summary>
    public void ResetPose()
    {
        if (_material == null)
        {
            return;
        }
        _material.SetVector(_castId, Vector4.zero);
        _material.DisableKeyword(_keyword);
        _material = null;
        graphic.SetVerticesDirty();
    }
}
