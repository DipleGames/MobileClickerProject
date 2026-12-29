using UnityEngine;
using UnityEngine.UI;

/// <summary>공격 기준점과 자식 이펙트는 그대로 두고 일반 몬스터 이미지의 자세만 바꾼다.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class MonsterBodyMotion : BaseMeshEffect
{
    // 뒤쪽의 피격일수록 우선순위가 높다. 연타로 같은 반동을 처음부터 반복하지 않는다.
    private enum Pose
    {
        Idle,
        Enter,
        SpiritHit,
        Hit,
        HeavyHit
    }

    private static readonly int _idleHash = Animator.StringToHash("Idle"); // 기본 호흡과 세부 움직임에 쓰는 기존 대기 클립이다.
    private static readonly int _hitHash = Animator.StringToHash("Hit"); // 강한 피격 때만 사용하는 기존 반동 클립이다.
    private readonly MonsterDetailMotion _detail = new MonsterDetailMotion(); // 몸체 메시에서 따로 시간을 누적하는 구간별 재질 효과다.
    private Animator _animator; // 대기와 강한 피격의 스프라이트를 표시한다.
    private bool _flying; // 떠 있는 적은 지면에 고정하지 않고 공중에서 감속한다.
    private int _monsterId; // 대기 자세마다 상하 이동을 보정할 편성 ID다.
    private bool _winged; // 날갯짓은 호흡보다 빠르게 재생하고 상하 이동을 상쇄하지 않는다.
    private bool _rooted; // 땅에 붙은 적은 낙하 대신 아래에서 솟아오른다.
    private bool _boss; // 구간 보스는 반동을 줄이고 착지와 회복을 길게 한다.
    private float _breathPeriod; // 한 번 들이쉬고 내쉬고 쉬는 시간이다.
    private float _idleSpeed; // 강한 피격에서 돌아왔을 때 복원할 대기 클립의 배속이다.
    private float _breathPhase; // 피격 중에도 유지하는 호흡 주기의 위치다.
    private Pose _pose; // 현재 표시 중인 자세다.
    private float _elapsed; // 빙결과 일시정지를 제외한 자세 경과 시간이다.
    private float _duration; // 등장 또는 피격이 끝날 시각이다.
    private Vector4 _offset; // 화면 기준 전신 이동량 xy와 상체 기울임 및 높이 변화 zw다.

    /// <summary>원본 여섯 자세가 한 호흡을 이루도록 배속을 정하고 구간별 재질 효과를 함께 시작한다.</summary>
    internal void PlayEntrance(Animator animator, MonsterData target, bool rapid, Material hitMaterial)
    {
        int id = target.monsterID;
        _monsterId = id;
        _animator = animator;
        _detail.Begin(id, hitMaterial);
        _boss = target.isBoss;
        _winged = id is 12 or 22 or 32;
        _flying = _winged || id is 42 or 45 or 51 or 52 or 53 or 55 or 56 or 57 or 502;
        _rooted = id is 11 or 21 or 25 or 35 or 37 or 41 or 44;
        _breathPeriod = _boss ? 1.6f : 1.2f + (id % 5) * 0.06f;
        _breathPhase = 0f;
        _idleSpeed = _winged ? 0.8f : 0.5f / _breathPeriod;
        _animator.speed = _idleSpeed;
        _pose = Pose.Enter;
        _duration = rapid ? 0.14f : _boss ? 0.30f : 0.24f;
        _elapsed = 0f;
        UpdateEntrance(0f);
    }

    /// <summary>교체 전에 재질 합성과 자세, 클립 속도를 복원해 광맥이나 계층 전투로 넘기지 않는다.</summary>
    internal void StopMotion()
    {
        if (_detail.IsActive)
        {
            _detail.Stop();
            graphic.SetVerticesDirty();
        }
        if (_animator != null)
        {
            _animator.speed = 1f;
            _animator = null;
            SetOffset(Vector4.zero);
        }
    }

    /// <summary>등장과 약한 반동은 더 강한 타격이 끊을 수 있지만 같은 강도의 연타는 회복을 마친 뒤 다시 표시한다.</summary>
    internal void PlayHit(bool heavy, bool spirit)
    {
        Pose next = heavy ? Pose.HeavyHit : spirit ? Pose.SpiritHit : Pose.Hit;
        if (_animator == null || (int)next <= (int)_pose)
        {
            return;
        }

        _pose = next;
        _elapsed = 0f;
        _duration = heavy ? (_boss ? 0.30f : 0.26f) : spirit ? 0.12f : 0.16f;

        // 피격 애니메이션
        if (heavy)
        {
            // 6프레임 중 두 번째 자세부터 시작해 자동 대기 전환 전에 반동을 끝낸다.
            _animator.speed = 0.25f / _duration;
            _animator.Play(_hitHash, 0, 0.18f);
            _animator.Update(0f);
        }
        UpdateReaction(0f);
    }

    /// <summary>등장과 피격 중에도 호흡과 재질 효과의 박자를 유지하고 강한 반동이 끝나면 그 시점의 대기 자세로 돌아간다.</summary>
    internal void Tick(float deltaTime)
    {
        if (_animator == null)
        {
            return;
        }

        _detail.Tick(deltaTime);
        _elapsed += deltaTime;
        _breathPhase = Mathf.Repeat(_breathPhase + deltaTime / _breathPeriod, 1f);
        if (_pose != Pose.Idle && _elapsed >= _duration)
        {
            if (_pose == Pose.HeavyHit)
            {
                _animator.speed = _idleSpeed;
                _animator.Play(_idleHash, 0, _winged ? 0f : _breathPhase);
                _animator.Update(0f);
            }
            _pose = Pose.Idle;
        }

        if (_pose == Pose.Enter)
        {
            UpdateEntrance(_elapsed / _duration);
            return;
        }

        if (_pose == Pose.Idle)
        {
            SetOffset(GetBreath());
        }
        else
        {
            UpdateReaction(_elapsed / _duration);
        }
    }

    /// <summary>원본 프레임 사이를 들숨과 날숨으로 이어 주고 몸을 낮추는 적은 원래 자세와 같은 방향으로 움직인다.</summary>
    private Vector4 GetBreath()
    {
        float breath = _breathPhase < 0.43f
            ? Mathf.SmoothStep(0f, 1f, _breathPhase / 0.43f)
            : Mathf.SmoothStep(1f, 0f, (_breathPhase - 0.43f) / 0.52f);
        if (_flying)
        {
            return new Vector4(0f, breath * (_winged ? 4f : 11f), 0f, 0f);
        }
        float lift = _monsterId is 13 or 37 or 44 ? -9f : _boss ? 8f : 10f;
        return new Vector4(0f, 0f, -breath * 3f, breath * lift);
    }

    /// <summary>착지·솟기·비행 진입이 끝날수록 진행 중인 기본 호흡의 자세에 가까워진다.</summary>
    private void UpdateEntrance(float t)
    {
        float strength = _duration < 0.2f ? 0.45f : 1f;
        if (_flying)
        {
            float glide = (1f - t) * (1f - t);
            SetOffset(new Vector4(68f * glide, 48f * glide - 10f * Mathf.Sin(t * Mathf.PI), 0f, 0f) * strength + GetBreath() * t);
            return;
        }

        float fall = Mathf.Clamp01(t / 0.46f);
        float height = (_boss ? 66f : 52f) * (1f - fall * fall);
        float settle = Mathf.SmoothStep(0f, 1f, (t - 0.46f) / 0.54f);
        float compression = -Mathf.Sin(settle * Mathf.PI * 1.5f) * 49f * (1f - settle);
        if (_rooted)
        {
            float rise = Mathf.SmoothStep(0f, 1f, t / 0.62f);
            height = 0f;
            compression = -110f * (1f - rise) + Mathf.Sin(Mathf.PI * t) * 14f;
        }
        SetOffset(new Vector4(0f, height, 0f, compression) * strength + GetBreath() * t);
    }

    /// <summary>초반의 짧은 반동과 뒤따르는 작은 복원 동작을 한 번만 계산한다.</summary>
    private void UpdateReaction(float t)
    {
        bool heavy = _pose == Pose.HeavyHit;
        float strength = heavy ? 1f : _pose == Pose.SpiritHit ? 0.24f : 0.53f;
        float recoil = t < 0.20f
            ? Mathf.SmoothStep(0.45f, 1f, t / 0.20f)
            : Mathf.SmoothStep(1f, 0f, (t - 0.20f) / 0.62f);
        float rebound = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.64f) / 0.36f)) * 0.12f;
        float force = (recoil - rebound) * strength * (_boss ? 0.57f : 1f);

        // 피격 밀림
        Vector4 offset = GetBreath();
        offset.x += (_flying ? 27f : heavy ? 15f : 0f) * force;
        offset.y += _flying ? 10f * force : 0f;
        offset.z += (_flying ? 5f : 17f) * force;

        // 피격 크기 변화
        offset.w -= (heavy ? 6f : 13f) * force;
        SetOffset(offset);
    }

    /// <summary>600 기준 UI 단위의 움직임을 반 픽셀 단위로 묶어 같은 자세에서는 메시를 갱신하지 않는다.</summary>
    private void SetOffset(Vector4 offset)
    {
        for (int i = 0; i < 4; i++)
        {
            offset[i] = Mathf.Round(offset[i] * 2f) * 0.5f;
        }
        if (_offset == offset)
        {
            return;
        }
        _offset = offset;
        graphic.SetVerticesDirty();
    }

    /// <summary>대기 자세의 들썩임을 일부 상쇄하고 같은 메시 뒤에 현재 대기·피격 자세의 재질 효과를 붙인다.</summary>
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || _animator == null || mesh.currentVertCount != 4)
        {
            return;
        }

        float correction = 0f;
        int spritePose = -1;
        if (_detail.IsActive || (!_winged && _pose != Pose.HeavyHit))
        {
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            bool idle = state.shortNameHash == _idleHash;
            if (idle && !_winged && _pose != Pose.HeavyHit)
            {
                correction = MonsterIdleLift.GetCorrection(_monsterId, state.normalizedTime);
            }
            if (_detail.IsActive && (idle || state.shortNameHash == _hitHash))
            {
                float phase = idle ? Mathf.Repeat(state.normalizedTime, 1f) : Mathf.Clamp01(state.normalizedTime);
                spritePose = (idle ? 0 : 6) + Mathf.Min(5, Mathf.FloorToInt(phase * 6f));
            }
        }
        if (_offset == Vector4.zero && correction == 0f && spritePose < 0)
        {
            return;
        }

        UIVertex bottomLeft = default, topLeft = default, topRight = default, bottomRight = default;
        mesh.PopulateUIVertex(ref bottomLeft, 0);
        mesh.PopulateUIVertex(ref topLeft, 1);
        mesh.PopulateUIVertex(ref topRight, 2);
        mesh.PopulateUIVertex(ref bottomRight, 3);
        mesh.Clear();
        Rect rect = graphic.rectTransform.rect;
        // 재분리한 프레임의 여백 차이를 상쇄해 발과 부착점이 함께 움직이도록 한다.
        Vector2 margin = GetFrameMargin(_monsterId, spritePose);
        if (margin != Vector2.zero)
        {
            Vector3 shift = new Vector3(margin.x * rect.width, margin.y * rect.height) / 362f;
            bottomLeft.position += shift;
            topLeft.position += shift;
            bottomRight.position += shift;
            topRight.position += shift;
            rect.position += (Vector2)shift;
        }
        for (int row = 0; row <= 6; row++)
        {
            float t = row / 6f;
            float y = Mathf.Lerp(bottomLeft.position.y, topLeft.position.y, t);
            float weight = GetWeight(rect, y);
            AddVertex(mesh, bottomLeft, topLeft, t, weight, correction, rect);
            AddVertex(mesh, bottomRight, topRight, t, weight, correction, rect);
            if (row > 0)
            {
                int start = (row - 1) * 2;
                mesh.AddTriangle(start, start + 2, start + 3);
                mesh.AddTriangle(start, start + 3, start + 1);
            }
        }
        if (spritePose >= 0)
        {
            _detail.Append(mesh, this, rect, bottomLeft.color, correction, spritePose);
        }
    }

    /// <summary>수정·뿔 위의 3px 여백과 드래곤 오른쪽 날개의 5px 여백을 원래 표시 기준에 맞춘다.</summary>
    private static Vector2 GetFrameMargin(int id, int pose)
    {
        return (id, pose) switch
        {
            (25, 2) or (27, 3) or (201, 2) or (201, 8) => new Vector2(0f, 3f),
            (202, 7) or (202, 8) => new Vector2(5f, 0f),
            _ => Vector2.zero
        };
    }

    /// <summary>지면은 고정하고 상체일수록 기울기와 높이 변화를 크게 적용한다.</summary>
    private static float GetWeight(Rect rect, float y)
    {
        return Mathf.SmoothStep(0f, 1f, (Mathf.InverseLerp(rect.yMin, rect.yMax, y) - 0.18f) / 0.59f);
    }

    /// <summary>원화 좌상단 기준의 재질 효과 정점에 몸체와 같은 등장·호흡·피격 변형을 적용한다.</summary>
    internal Vector3 GetDetailPosition(Vector2 pixel, Rect rect, float correction)
    {
        Vector3 point = new Vector3(rect.xMin + pixel.x * rect.width / 362f, rect.yMax - pixel.y * rect.height / 362f);
        return GetPosedPosition(point, rect, GetWeight(rect, point.y), correction);
    }

    /// <summary>몸체와 재질 효과에 공통으로 이동과 압축을 적용하고 프레임 보정은 높이에만 더한다.</summary>
    private Vector3 GetPosedPosition(Vector3 point, Rect rect, float weight, float correction)
    {
        float vertical = _offset.y + weight * _offset.w + (_flying ? correction : correction * weight);
        float spread = (point.x - rect.center.x) * Mathf.Max(0f, -_offset.w) * 0.0006f;
        point.x += (_offset.x + weight * _offset.z) * rect.width / 600f + spread * weight;
        point.y += vertical * rect.height / 600f;
        return point;
    }

    /// <summary>몸체의 각 행에 자세를 적용하고 UV는 원본 스프라이트의 범위를 유지한다.</summary>
    private void AddVertex(VertexHelper mesh, UIVertex bottom, UIVertex top, float t, float weight, float correction, Rect rect)
    {
        bottom.position = GetPosedPosition(Vector3.Lerp(bottom.position, top.position, t), rect, weight, correction);
        bottom.uv0 = Vector4.Lerp(bottom.uv0, top.uv0, t);
        mesh.AddVert(bottom);
    }
}
