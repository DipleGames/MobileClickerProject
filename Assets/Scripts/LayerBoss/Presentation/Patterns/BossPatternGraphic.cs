using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PatternMesh;

/// <summary>상단 예고와 전투 중인 효과만 전용 캔버스에 모아 그린다. 모든 좌표는 이 레이어 기준이다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed partial class BossPatternGraphic : MaskableGraphic
{
    private static readonly Color Red = new Color32(255, 93, 100, 255); // 용사 약화와 봉인
    private const float Circle = 2f * Mathf.PI; // 한 바퀴의 라디안
    private LayerBossDefinition _boss; // 원화별 상징과 공격 지점
    private RectTransform _portrait; // 현재 전투 초상
    private RectTransform _hero; // 용사 상태 표시 기준
    private RectTransform _spirit; // 실제 정령 중심
    private RectTransform _health; // 상단 시전 표시의 기준이 되는 체력바
    private TMP_Text _title; // 시전 중 한 번만 설정하는 이름
    private TMP_Text _blocks; // 방어 횟수
    private PartyDebuffs _party; // 아군 시간으로 남아 있는 상태
    private BossDefense _defense; // 보스 시간으로 남아 있는 강화
    private List<SkillExecutor> _slots; // 스킬 사용 및 교란 위치를 얻을 실제 장착 칸
    private BossPattern _casting; // 적중 전 예고 중인 패턴
    private float _progress; // 실제 선딜레이 기준 진행률
    private float _pose; // 보스 관절에 적용된 자세 보간값
    private BossGesture _gesture; // 이번 보스 동작
    private float _time; // 빙결 동안 정지하는 보스 시각
    private float _titleWidth; // 이름이 바뀔 때만 구한 폭
    private float _shieldRatio; // 보호막이 깨지면 광륜도 동시에 해제한다.
    private float _shieldStart; // 장막이 펼쳐지기 시작한 시각
    private bool _eclipse; // 흑일과 스킬 사용으로 충전한 보호막을 구분한다.
    private float _rewind; // 즉발 회귀 시작 시각
    private float _blocked; // 실제 평타를 막은 시각
    private float _drained; // 정령의 공격을 흡수한 시각
    private float _healed; // 초재생으로 체력을 회복한 시각
    private float _recharged; // 역마력으로 보호막이 증가한 시각
    private Vector2 _skillOrigin; // 역마력에 반응한 장착 칸의 중심
    private bool _wasDrawing; // 마지막 효과가 사라진 직후 빈 메시를 한 번만 갱신한다.

    /// <summary>현재 보스와 전투 UI를 연결하고 이전 도전의 발동 시각을 초기화한다.</summary>
    public void Bind(LayerBossDefinition boss, RectTransform portrait, RectTransform hero, RectTransform spirit,
        RectTransform health, TMP_Text title, TMP_Text blocks, PartyDebuffs party, BossDefense defense)
    {
        _boss = boss;
        _portrait = portrait;
        _hero = hero;
        _spirit = spirit;
        _health = health;
        _title = title;
        _blocks = blocks;
        _party = party;
        _defense = defense;
        _slots = SkillLoadout.Instance.SkillExecutors;
        _shieldRatio = _time = _progress = _pose = 0f;
        _eclipse = false;
        _rewind = _blocked = _drained = _healed = _recharged = -10f;
        _gesture = BossGesture.Idle;
        _casting = null;
        _wasDrawing = false;
        raycastTarget = false;
        gameObject.SetActive(true);
    }

    /// <summary>화면과 상태 참조를 해제하고 대기 중에는 메시 갱신을 멈춘다.</summary>
    public void Unbind()
    {
        gameObject.SetActive(false);
        _party = null;
        _defense = null;
        _casting = null;
        _counters = null;
        _flames = null;
        _slots = null;
    }

    /// <summary>유효한 디버프가 남은 동안 아군의 독립적인 시간 흐름을 반영한다.</summary>
    public void UpdateParty()
    {
        if (_party.Active.Count > 0)
        {
            SetVerticesDirty();
        }
    }

    /// <summary>실제 시전 타이머, 장착된 보스 모션, 강화의 수명에 맞춰 표시를 갱신한다.</summary>
    public void UpdateCast(BossPatternController controller, float elapsed)
    {
        _time = elapsed;
        _gesture = controller.Gesture;
        _pose = controller.Pose;
        _progress = controller.GetCastProgress(elapsed);
        BossPattern next = controller.HasHit ? null : controller.Current;
        if (_casting != next)
        {
            _casting = next;
            _title.gameObject.SetActive(next != null);
            if (next != null)
            {
                _title.text = next.displayName;
                _titleWidth = _title.preferredWidth;
            }
        }
        UpdateCounter();
        bool visible = _counters?.Showing == true || _casting != null || _defense.Active.Count > 0 || _shieldRatio > 0f
            || _time - _rewind < 1.35f || _time - _blocked < 0.42f || _time - _drained < 0.53f
            || _time - _healed < 0.42f || _time - _recharged < 0.88f;
        if (visible || _wasDrawing)
        {
            SetVerticesDirty();
        }
        _wasDrawing = visible;
    }

    /// <summary>레이아웃 갱신 후 시전명과 남은 방어 횟수를 실제 화면 좌표에 맞춘다.</summary>
    private void LateUpdate()
    {
        if (_casting != null)
        {
            _title.rectTransform.anchoredPosition = GetCenter(_health) + new Vector2(30f, -98f);
        }
        else if (_counters?.Showing == true)
        {
            _title.rectTransform.anchoredPosition = GetCenter(_health) + Vector2.down * 98f;
        }
        if (_blocks.gameObject.activeSelf)
        {
            _blocks.rectTransform.anchoredPosition = GetPalm() + Vector2.right * 42f;
        }
    }

    /// <summary>즉발 회귀와 시전 시점부터 적용되는 보호막을 구분한다.</summary>
    public void PlayImpact(BuffPattern buff)
    {
        if (buff.kind == BuffKind.TimeRewind)
        {
            _rewind = _time;
        }
        if (buff.kind == BuffKind.Shield)
        {
            _shieldStart = _time;
            _eclipse = _boss.style == LayerBossStyle.Selene;
        }
    }

    /// <summary>시전 성공이 확정된 실제 슬롯만 역마력의 출발점으로 쓴다.</summary>
    public void TrackSkill(SkillConfig config)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Skill?.Config == config)
            {
                _skillOrigin = GetCenter((RectTransform)_slots[i].transform);
                return;
            }
        }
    }

    /// <summary>세레네의 스킬 흡수는 실제 보호막 증가 시에만 재생한다.</summary>
    public void UpdateShield(float ratio)
    {
        if (ratio > _shieldRatio && _boss.style == LayerBossStyle.Selene && _casting is not BuffPattern { kind: BuffKind.Shield })
        {
            _recharged = _time;
        }
        _shieldRatio = ratio;
        if (ratio <= 0f)
        {
            _eclipse = false;
        }
    }

    /// <summary>방어와 흡수, 실제 회복에 대응하는 짧은 반응을 예약한다.</summary>
    public void PlayReaction(BuffKind kind)
    {
        switch (kind)
        {
            case BuffKind.AttackAbsorption:
                _blocked = _time;
                break;
            case BuffKind.SoulFeast:
                _drained = _time;
                break;
            case BuffKind.Regeneration:
                _healed = _time;
                break;
        }
    }

    /// <summary>캔버스 비율과 화면 흔들림을 반영한 대상의 중심을 구한다.</summary>
    private Vector2 GetCenter(RectTransform target)
    {
        return rectTransform.InverseTransformPoint(target.TransformPoint(target.rect.center));
    }

    /// <summary>원화 정규화 좌표를 전투 레이어의 실제 좌표로 변환한다.</summary>
    private Vector2 GetPoint(Vector2 normalized)
    {
        Vector2 point = Rect.NormalizedToPoint(_portrait.rect, normalized);
        return rectTransform.InverseTransformPoint(_portrait.TransformPoint(point));
    }

    /// <summary>볼카튼 왼손의 전진과 회수를 손바닥 관절의 셰이더 변위에 맞춘다.</summary>
    private Vector2 GetPalm()
    {
        float reach = _gesture == BossGesture.Burst ? _pose : 0f;
        // LayerBossMotion.cginc의 reach 중심은 상단 기준이므로 원화의 아래쪽 기준으로 뒤집는다.
        return GetPoint(new Vector2(0.79f, 0.32f) + new Vector2(-49f, 57f) * (reach / 950f));
    }

    /// <summary>모션 종류와 원화의 상징 위치를 이용해 시전 광원의 중심을 구한다.</summary>
    private Vector2 GetOrigin()
    {
        if (_gesture == BossGesture.Burst && _boss.style == LayerBossStyle.Volkarn)
        {
            return GetPalm();
        }
        Vector2 offset = _boss.style switch
        {
            LayerBossStyle.Volkarn => new Vector2(-6f, _gesture == BossGesture.Guard ? 32f : 78f),
            LayerBossStyle.Nereia => new Vector2(16f, 48f),
            LayerBossStyle.Erdanok => new Vector2(0f, 25f),
            LayerBossStyle.Chronos => new Vector2(0f, 32f),
            _ => new Vector2(0f, 40f)
        };
        return GetPoint(_boss.detail + offset * (_pose / 950f));
    }

    /// <summary>시전, 중첩 가능한 아군 상태, 보스 강화를 한 정점 버퍼로 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_defense == null)
        {
            return;
        }
        var pen = new PatternMesh(mesh);
        DrawBossEffects(pen);
        for (int i = 0; i < _party.Active.Count; i++)
        {
            DebuffPattern debuff = _party.Active[i].pattern;
            DrawDebuff(pen, debuff, debuff.duration - _party.GetRemainingSeconds(i));
        }
        if (_casting != null)
        {
            DrawCast(pen);
        }
        else if (_counters?.Showing == true)
        {
            DrawCounter(pen);
        }
    }
}
