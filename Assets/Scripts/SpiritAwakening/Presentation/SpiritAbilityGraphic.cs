using UnityEngine;
using UnityEngine.UI;

/// <summary>정령 기준 좌표에 초월 준비와 잔상을 그린다. 전투 판정과 발사 순서는 실행기가 결정한다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SpiritAbilityGraphic : MaskableGraphic
{
    private Monster _target; // 준비 중인 효과가 따라갈 전투 대상이다.
    private MonsterData _targetData; // 다른 몬스터가 같은 오브젝트를 재사용하면 준비 표시를 지운다.
    private int _marks; // 현재 평타로 모은 표식 수다.
    private Vector2 _drawnCenter; // 마지막으로 표식을 그린 상대 위치다.
    private int _drawnFrame = -1; // 마지막으로 조립한 공용 시트 프레임이다.
    private int _aimMarks; // 조준 시작 때 수렴할 표식 수다.
    private float _start; // 이번 준비 연출의 시작 시각이다.
    private float _delay; // 첫 타격까지의 준비 시간이다.
    private ProjectileAction _volley; // 대기 구슬과 실제 탄의 출발 위치를 제공한다.
    private int _launched; // 이미 발사해 지울 구슬 수다.
    private float _sigilEnd; // 마법진이 마지막 폭발 뒤 사라지는 시각이다.
    private Vector2 _piercePoint; // 관통이 일어난 순간의 정령 기준 위치다.
    private float _extension; // 목표를 지난 화살 꼬리의 최대 연장 거리다.
    private float _pierceEnd; // 은빛 잔상이 사라지는 시각이다.
    private Vector2 _blastPoint; // 마지막 폭발이 발생한 위치다.
    private float _power; // 연속 타격에서 이번 폭발의 크기를 정하는 진행률이다.
    private float _blastEnd; // 충격파가 끝나는 시각이다.
    private const float TrailDuration = 0.23f; // 관통 잔상의 유지 시간이다.
    private const float BlastDuration = 0.34f; // 마지막 폭발의 충격파가 퍼지는 시간이다.

    private SpiritCue _focus; // 대상에 새긴 가시, 봉인, 별이다.
    private int _layers; // 화면에 보이는 중첩 수다.
    private float _focusStart; // 표식의 생성 시각이다.
    private float _focusDuration; // 시계 문양이 한 바퀴 도는 시간이다.
    private SpiritCue _aura; // 정령에 남는 천체나 환영이다.
    [SerializeField] private Texture2D _abilitySheet; // 포격, 표식, 환영과 적중 잔상을 공유하는 PixelFX 시트다.
    [SerializeField] private SpiritEclipseArt _eclipse = new(); // 해와 달의 전환, 축적과 두 적중을 그리는 전용 시트 설정이다.
    private float _charge; // 응축 평타 발사까지의 진행률이다.
    private SpiritPhantoms _phantoms; // 처음 소환한 뒤 재사용하는 두 잔영이다.
    private SpiritCue _burst; // 마지막 픽셀 폭발 종류다.
    private float _burstEnd; // 잔해가 사라질 시각이다.
    private Vector2 _contact; // 공격한 순간의 위치에 고정한 잔해 원점이다.
    private const float BurstDuration = 0.32f; // 한 폭발이 메시를 갱신하는 시간이다.

    public override Texture mainTexture => _eclipse != null && _eclipse.Active ? _eclipse.Sheet : _abilitySheet;

    /// <summary>대상 위에 표시할 문양과 중첩 수, 시작 시각을 갱신한다.</summary>
    internal void ShowFocus(Monster target, SpiritCue cue, int layers, float duration = 1f)
    {
        TrackTarget(target);
        _focus = cue;
        _layers = layers;
        _focusStart = Time.time;
        _focusDuration = Mathf.Max(0.01f, duration);
    }

    /// <summary>대상의 표식만 지우고 터진 파편과 정령 오라는 유지한다.</summary>
    internal void ClearFocus()
    {
        if (_focus != SpiritCue.None)
        {
            _focus = SpiritCue.None;
            SetVerticesDirty();
        }
    }

    /// <summary>천체의 활성 상태가 바뀔 때만 메시의 텍스처를 교체하고 분신은 기존 표시를 재사용한다.</summary>
    internal void ShowAura(SpiritCue cue, int light = 0)
    {
        _aura = cue;
        bool usedSheet = _eclipse.Active;
        _eclipse.SetPhase(cue, light);
        if (usedSheet != _eclipse.Active)
        {
            SetMaterialDirty();
        }
        if (cue == SpiritCue.Phantom)
        {
            _phantoms ??= new SpiritPhantoms(rectTransform);
        }
        _phantoms?.SetVisible(cue == SpiritCue.Phantom);
        SetVerticesDirty();
    }

    /// <summary>평타 발사 시계의 후반부에만 응축 입자를 그린다.</summary>
    internal void ShowCharge(float progress)
    {
        float next = Mathf.InverseLerp(0.32f, 1f, progress);
        if (_charge != next)
        {
            _charge = next;
            SetVerticesDirty();
        }
    }

    /// <summary>처치 전에 적중 위치를 기억하고 천체의 두 타격은 각각 독립적으로 남긴다.</summary>
    internal void PlayBurst(Monster target, SpiritCue cue)
    {
        Vector2 center = GetCenter((RectTransform)target.transform);
        if (cue is SpiritCue.Sun or SpiritCue.Moon)
        {
            _eclipse.PlayImpact(cue, center);
            SetVerticesDirty();
            return;
        }
        _burst = cue;
        _contact = center;
        _burstEnd = Time.time + BurstDuration;
        SetVerticesDirty();
    }

    /// <summary>대상이 바뀌면 준비 중인 표시만 지우고 이미 적중한 잔상은 유지한다.</summary>
    private void TrackTarget(Monster target)
    {
        if (target != _target || target.currentMonsterData != _targetData)
        {
            ClearPreparation();
            _target = target;
            _targetData = target.currentMonsterData;
        }
        SetVerticesDirty();
    }

    /// <summary>공격 대상의 중심을 정령 프리팹 내부 좌표로 옮긴다.</summary>
    private Vector2 GetCenter(RectTransform body)
    {
        return rectTransform.InverseTransformPoint(body.TransformPoint(body.rect.center));
    }

    /// <summary>현재 누적을 대상 위에 작은 은빛 표식으로 표시한다.</summary>
    public void ShowMarks(Monster target, int count)
    {
        TrackTarget(target);
        _marks = count;
    }

    /// <summary>표식을 조준으로 넘기고 다음 평타 누적은 별도로 받는다.</summary>
    public void Aim(Monster target, float delay)
    {
        TrackTarget(target);
        _aimMarks = Mathf.Max(1, _marks);
        _marks = 0;
        _start = Time.time;
        _delay = delay;
    }

    /// <summary>조준을 끝내고 관통 경로를 적중 순간의 위치에 고정한다.</summary>
    public void PlayPierce(Monster target, float extension)
    {
        _aimMarks = 0;
        _piercePoint = GetCenter((RectTransform)target.transform);
        _extension = extension;
        _pierceEnd = Time.time + TrailDuration;
        SetVerticesDirty();
    }

    /// <summary>정령 주위에 모든 탄의 대기 위치를 준비한다.</summary>
    public void FormVolley(Monster target, ProjectileAction volley)
    {
        TrackTarget(target);
        _volley = volley;
        _launched = 0;
        _start = Time.time;
        _delay = volley.Delay;
    }

    /// <summary>발사된 탄을 대형에서 제외한다.</summary>
    public void ReleaseOrb(int index)
    {
        _launched = index + 1;
        if (_volley != null && _launched >= _volley.Count)
        {
            _volley = null;
        }
        SetVerticesDirty();
    }

    /// <summary>발밑에 입자를 모으는 마법진을 마지막 타격까지 유지한다.</summary>
    public void FormSigil(Monster target, float delay, float repeats)
    {
        TrackTarget(target);
        _start = Time.time;
        _delay = delay;
        _sigilEnd = _start + delay + repeats + 0.16f;
    }

    /// <summary>이번 타격의 중심과 위력에 맞춰 충격파를 시작한다.</summary>
    public void PlayBlast(Monster target, float power)
    {
        _blastPoint = GetCenter((RectTransform)target.transform);
        _power = power;
        _blastEnd = Time.time + BlastDuration;
        SetVerticesDirty();
    }

    /// <summary>구속으로 예약이 취소되면 준비 표시만 지우고 정령의 소환 시간과 오라는 유지한다.</summary>
    internal void CancelWindup()
    {
        _aimMarks = 0;
        _volley = null;
        _sigilEnd = 0f;
        SetVerticesDirty();
    }

    /// <summary>대상에게 붙어 있는 표식과 대기 대형을 비운다.</summary>
    private void ClearPreparation()
    {
        _target = null;
        _targetData = null;
        _focus = SpiritCue.None;
        _marks = 0;
        _aimMarks = 0;
        _volley = null;
        _sigilEnd = 0f;
    }

    /// <summary>능력 교체와 전투 전환 시 표식, 환영과 잔해를 모두 없앤다.</summary>
    public void ClearEffects()
    {
        ClearPreparation();
        _charge = 0f;
        _burstEnd = 0f;
        ShowAura(SpiritCue.None);
        _pierceEnd = 0f;
        _blastEnd = 0f;
        SetVerticesDirty();
    }

    /// <summary>프리팹이 비활성화되면 남은 표시를 버린다.</summary>
    protected override void OnDisable()
    {
        ClearEffects();
        base.OnDisable();
    }

    /// <summary>연속 이동과 잔상은 매 프레임, 정지한 표식과 반복 모션은 위치나 시트가 바뀔 때만 다시 그린다.</summary>
    private void LateUpdate()
    {
        if (!Application.isPlaying || Time.deltaTime <= 0f)
        {
            return;
        }
        if (_eclipse.Active)
        {
            if (_eclipse.NeedsRedraw(Time.time))
            {
                SetVerticesDirty();
            }
            return;
        }
        if (_targetData != null && (_target == null || !_target.IsCurrentTarget(_targetData)))
        {
            ClearPreparation();
            SetVerticesDirty();
        }
        if (_aura == SpiritCue.Phantom)
        {
            _phantoms?.UpdateFrames();
        }
        float now = Time.time;
        if (NeedsRedraw(now))
        {
            if (now >= _burstEnd)
            {
                _burstEnd = 0f;
            }
            if (now >= _sigilEnd)
            {
                _sigilEnd = 0f;
            }
            if (now >= _pierceEnd)
            {
                _pierceEnd = 0f;
            }
            if (now >= _blastEnd)
            {
                _blastEnd = 0f;
            }
            SetVerticesDirty();
        }
    }

    /// <summary>효과 시작과 종료는 별도 통지를 따르고 준비 중인 연속 동작과 반복 프레임의 변화를 구분한다.</summary>
    private bool NeedsRedraw(float now)
    {
        if (_aura == SpiritCue.Phantom || _aimMarks > 0 || _burstEnd > 0f ||
            _sigilEnd > 0f || _pierceEnd > 0f || _blastEnd > 0f || _focus == SpiritCue.Seal)
        {
            return true;
        }
        if ((_volley != null && now <= _start + _delay) ||
            (_focus == SpiritCue.Thorn && now <= _focusStart + _focusDuration / 9f))
        {
            return true;
        }
        if ((_volley != null || _focus != SpiritCue.None) && _drawnFrame != SpiritAbilityArt.GetLoopFrame(now))
        {
            return true;
        }
        return (_marks > 0 || _focus != SpiritCue.None) && _target != null &&
            _drawnCenter != GetCenter((RectTransform)_target.transform);
    }

    /// <summary>현재 장착한 능력에 맞춰 천체 또는 공용 시트의 프레임을 기존 UI 메시로 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float now = Time.time;
        if (_eclipse.Active)
        {
            _eclipse.Draw(mesh, now);
            return;
        }
        if (_abilitySheet == null)
        {
            return;
        }
        var art = new SpiritAbilityArt(mesh, now);
        _drawnFrame = SpiritAbilityArt.GetLoopFrame(now);
        if (_target != null && _target.IsCurrentTarget(_targetData))
        {
            RectTransform body = (RectTransform)_target.transform;
            Vector2 center = GetCenter(body);
            _drawnCenter = center;
            if (_focus != SpiritCue.None)
            {
                art.DrawFocus(center, _focus, _layers, (now - _focusStart) / _focusDuration);
            }
            float progress = Mathf.Clamp01((now - _start) / Mathf.Max(0.001f, _delay));
            if (_marks > 0)
            {
                art.DrawMarks(center, _marks, 0f);
            }
            if (_aimMarks > 0)
            {
                art.DrawAim(center, _aimMarks, progress);
            }
            if (_volley != null)
            {
                art.DrawVolley(_volley, _launched, progress);
            }
            if (_sigilEnd > now)
            {
                Vector2 bottom = rectTransform.InverseTransformPoint(body.TransformPoint(new Vector2(body.rect.center.x, body.rect.yMin)));
                art.DrawSigil(Vector2.Lerp(center, bottom, 0.72f), progress, Mathf.Clamp01((_sigilEnd - now) / 0.16f));
            }
        }
        if (_aura != SpiritCue.None || _charge > 0f)
        {
            art.DrawAura(_aura, _charge);
        }
        if (_burstEnd > now)
        {
            art.DrawBurst(_contact, _burst, 1f - (_burstEnd - now) / BurstDuration);
        }
        if (_pierceEnd > now)
        {
            art.DrawPierce(_piercePoint, _extension, 1f - (_pierceEnd - now) / TrailDuration);
        }
        if (_blastEnd > now)
        {
            art.DrawBlast(_blastPoint, _power, 1f - (_blastEnd - now) / BlastDuration);
        }
    }
}
