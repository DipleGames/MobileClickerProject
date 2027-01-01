using UnityEngine;
using UnityEngine.EventSystems;
using static PatternMesh;

/// <summary>대응 도형과 입력 좌표를 같은 전투 캔버스에서 계산한다.</summary>
public sealed partial class BossPatternGraphic
{
    private static readonly Color FlameRed = new Color32(255, 47, 42, 255); // 분노의 붉은 경계
    private static readonly Color RiftBlue = new Color32(54, 161, 255, 255); // 균열의 일치 기준
    private static readonly Vector2[] Fissure = // 중심이 갈라지는 픽셀 균열의 양 끝과 꺾이는 지점
    {
        new(-52f, -84f), new(-38f, -44f), new(-48f, -40f), new(-6f, 0f),
        new(-17f, 11f), new(23f, 35f), new(15f, 44f), new(57f, 83f)
    };
    private BossCounterController _counters; // 현재 도전의 입력 판정과 시간
    private CounterPattern _visibleCounter; // 상단 안내와 일치하는 설정
    private int _shownHits; // 마지막으로 그린 진행 단계
    private CounterResult _shownResult; // 결과 문구 중복 방지
    private Vector2 _center; // 그린 원과 실제 판정이 공유하는 중심
    private Vector2 _previousCenter; // 직전 불꽃이 터진 위치
    private float _radius; // 터치 및 타이밍 기준 반경
    private Texture2D _flames; // 분노 강탈 중에만 쓰는 아틀라스

    public override Texture mainTexture => _flames != null ? _flames : base.mainTexture;

    /// <summary>새 전투를 시작할 때 직전 대응 UI의 진행 단계를 지운다.</summary>
    public void BindCounters(BossCounterController counters)
    {
        _counters = counters;
        _visibleCounter = null;
    }

    /// <summary>표시된 원의 내부만 인정하고 다음 불꽃이 화면에 나오기 전 중복 터치를 무시한다.</summary>
    public bool ContainsCounter(PointerEventData input)
    {
        if (_counters == null || !_counters.Waiting || _visibleCounter == null
            || _visibleCounter.kind == CounterKind.ManaCharge
            || (_visibleCounter.kind == CounterKind.RageTheft && _shownHits != _counters.Hits))
        {
            return false;
        }
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, input.position,
            input.pressEventCamera, out Vector2 point) && (point - _center).sqrMagnitude <= _radius * _radius;
    }

    /// <summary>색상은 예고, 상단 게이지와 대응 범위에 공통으로 사용한다.</summary>
    private static Color GetCounterColor(CounterKind kind)
    {
        return kind switch
        {
            CounterKind.SpiritChain => Ember,
            CounterKind.RageTheft => FlameRed,
            CounterKind.Rift => RiftBlue,
            _ => Violet
        };
    }

    /// <summary>현재 원을 기준으로 너무 가깝거나 멀지 않은 다음 중심을 고른다.</summary>
    private Vector2 PickFlame(bool first)
    {
        float width = Mathf.Min(rectTransform.rect.width, 1080f);
        float top = GetCenter(_health).y - 306f;
        float bottom = Mathf.Min(top - 180f, GetCenter(_hero).y + 143f);
        float left = -width * 0.5f + _radius + 104f;
        float right = width * 0.5f - _radius - 38f;
        float nearest = _radius * 2.3f;
        float farthest = width * 0.51f;
        Vector2 best = new Vector2((_center.x < (left + right) * 0.5f) ? right : left, _center.y);
        for (int i = 0; i < 16; i++)
        {
            Vector2 next = new Vector2(Random.Range(left, right), Random.Range(bottom, top));
            float distance = Vector2.Distance(next, _center);
            if (first || (distance >= nearest && distance <= farthest))
            {
                return next;
            }
        }
        return Vector2.MoveTowards(_center, best, farthest);
    }

    /// <summary>시전 종료와 대응 시작이 같은 프레임이어도 제목과 도형을 함께 전환한다.</summary>
    private void UpdateCounter()
    {
        CounterPattern pattern = _counters?.Showing == true ? _counters.Pattern : null;
        if (pattern == null)
        {
            if (_visibleCounter != null)
            {
                _visibleCounter = null;
                _title.gameObject.SetActive(_casting != null);
                _flames = null;
                SetMaterialDirty();
            }
            return;
        }

        bool first = pattern != _visibleCounter;
        if (first)
        {
            _visibleCounter = pattern;
            _flames = pattern.kind == CounterKind.RageTheft ? pattern.flameSheet : null;
            SetMaterialDirty();
            _radius = pattern.kind == CounterKind.SpiritChain ? 87f : 108f;
        }
        if (pattern.kind == CounterKind.SpiritChain)
        {
            _center = GetCenter(_spirit);
        }
        else if (pattern.kind == CounterKind.Rift)
        {
            _center = GetPoint(new Vector2(0.72f, 0.54f));
        }
        if (first || _shownHits != _counters.Hits || _shownResult != _counters.Result)
        {
            if (pattern.kind == CounterKind.RageTheft && (first || _shownHits != _counters.Hits))
            {
                _previousCenter = _center;
                if (_counters.Waiting)
                {
                    _center = PickFlame(first);
                }
            }
            _shownHits = _counters.Hits;
            _shownResult = _counters.Result;
            _title.gameObject.SetActive(true);
            SetCounterTitle(pattern);
        }
    }

    /// <summary>대응 안내와 성공·실패 문구를 기존 시전명 한 줄에만 표시한다.</summary>
    private void SetCounterTitle(CounterPattern pattern)
    {
        if (!_counters.Waiting)
        {
            _title.text = _shownResult switch
            {
                CounterResult.Perfect => "PERFECT",
                CounterResult.Good => "GOOD",
                CounterResult.Miss => "MISS",
                CounterResult.Failed when pattern.kind == CounterKind.SpiritChain => "구속 지속",
                CounterResult.Failed when pattern.kind == CounterKind.ManaCharge => "보스 체력 회복",
                CounterResult.Failed => "저지 실패",
                _ when pattern.kind == CounterKind.SpiritChain => "정령 해방",
                _ when pattern.kind == CounterKind.ManaCharge => "응축 저지",
                _ => "강탈 저지"
            };
            return;
        }
        switch (pattern.kind)
        {
            case CounterKind.SpiritChain:
                _title.SetText("정령 구속  {0:0}/{1:0}", _shownHits, pattern.chainStatus.chainHits);
                break;
            case CounterKind.RageTheft:
                _title.SetText("분노 강탈  {0:0}/{1:0}", _shownHits, pattern.flameCount);
                break;
            case CounterKind.ManaCharge:
                _title.text = "스킬로 응축 저지";
                break;
            case CounterKind.Rift:
                _title.text = "원이 겹칠 때 터치";
                break;
        }
    }

    /// <summary>입력 시간, 해제 잔상과 판정 결과를 한 캔버스에 표시한다.</summary>
    private void DrawCounter(PatternMesh pen)
    {
        CounterPattern pattern = _counters.Pattern;
        Color color = GetCounterColor(pattern.kind);
        Vector2 title = GetCenter(_health) + Vector2.down * 98f;
        pen.Backdrop(title + Vector2.down * 10f, Tint(Ink, 0.89f));
        if (!_counters.Waiting)
        {
            Color result = _counters.Result is CounterResult.Failed or CounterResult.Miss ? Red : Gold;
            pen.Gem(title + Vector2.left * 193f, 8f, result);
            pen.Gem(title + Vector2.right * 193f, 8f, result);
            Vector2 origin = pattern.kind == CounterKind.ManaCharge ? GetOrigin() : _center;
            pen.Burst(origin, _counters.ResultAge, 155f, result);
            return;
        }
        float age = _counters.Elapsed;
        Vector2 bar = title + Vector2.down * 38f;
        Vector2 start = bar + Vector2.left * 184f;
        Vector2 tip = start + Vector2.right * (368f * Mathf.Clamp01(1f - age / pattern.duration));
        pen.Band(bar, 368f, 7f, Ink);
        pen.Line(start, tip, 6f, color);
        pen.Star(tip, 11f, Highlight);
        if (pattern.kind == CounterKind.ManaCharge)
        {
            DrawCharge(pen, age, age / pattern.duration);
            return;
        }
        CounterRing.Draw(pen, _center, _radius, color, age);
        if (pattern.kind == CounterKind.RageTheft)
        {
            DrawFire(pen, age);
        }
        else if (pattern.kind == CounterKind.Rift)
        {
            DrawRift(pen, age, pattern);
        }
    }

    /// <summary>불꽃 시트와 별도의 불티를 재생하고 직전 위치에 잔상을 남긴다.</summary>
    private void DrawFire(PatternMesh pen, float age)
    {
        if (_shownHits > 0)
        {
            pen.Burst(_previousCenter, age - _counters.LastTap, 105f, Gold);
        }
        pen.Disc(_center, 108f, Tint(Ember, 0.48f));
        if (_flames != null)
        {
            pen.Flame(_center, age);
        }
        else
        {
            pen.Gem(_center, 42f, Ember);
        }
        for (int i = 0; i < 11; i++)
        {
            float p = Mathf.Repeat(age * 1.56f + i * 0.39f, 1f);
            Vector2 pt = _center + new Vector2(49f * Mathf.Sin(i * 2.4f + p), 94f * p - 8f);
            pen.Band(pt, 3f, 7f, Tint(Gold, 1f - p));
        }
    }

    /// <summary>응축하는 마력과 실제로 시전 가능한 장착 슬롯의 보라색 모서리만 강조한다.</summary>
    private void DrawCharge(PatternMesh pen, float age, float progress)
    {
        Vector2 origin = GetOrigin();
        pen.Disc(origin, 130f, Tint(Violet, 0.82f));
        pen.Star(origin, 17f + 33f * progress, Highlight);
        for (int j = 0; j < 14; j++)
        {
            float phase = Mathf.Repeat(age + j * 0.39f, 1f);
            pen.Gem(origin + Direction(age * 2f + j * 2.4f) * (134f - 114f * phase), 3f + 5f * phase, Violet);
        }
        foreach (SkillExecutor slot in _slots)
        {
            if (!ManaChargeCounter.IsReady(slot))
            {
                continue;
            }
            RectTransform rect = (RectTransform)slot.transform;
            Vector2 center = GetCenter(rect);
            float size = rect.rect.width * 0.47f + 4f * Mathf.Cos(age * 9f);
            for (int k = 0; k < 4; k++)
            {
                Vector2 dir = new Vector2(k % 2 == 0 ? 1f : -1f, k < 2 ? 1f : -1f);
                Vector2 corner = center + dir * size;
                pen.Disc(corner, 31f, Violet);
                pen.Line(corner, corner - Vector2.right * (dir.x * 39f), 8f, Violet);
                pen.Line(corner, corner - Vector2.up * (dir.y * 39f), 8f, Violet);
                pen.Star(corner, 13f, Highlight);
            }
        }
    }

    /// <summary>수축 반경은 실제 판정 오차와 같은 시계를 사용하며 일치 시 기준선에 닿는다.</summary>
    private void DrawRift(PatternMesh pen, float age, CounterPattern pattern)
    {
        float offset = pattern.targetTime - age;
        float r = Mathf.Max(15f, _radius + offset * 70f);
        Color color = Mathf.Abs(offset) <= pattern.perfectWindow ? Highlight : Aqua;
        pen.Arc(_center, r, 0f, Circle, 5f, color);
        pen.Disc(_center, 99f, Tint(RiftBlue, 0.75f));
        for (int j = 1; j < Fissure.Length; j++)
        {
            Vector2 a = _center + Fissure[j - 1];
            Vector2 b = _center + Fissure[j];
            float width = 6f + Mathf.Sin((j - 0.5f) * Mathf.PI / (Fissure.Length - 1)) * 17f;
            pen.Line(a, b, width + 6f, color);
            pen.Line(a, b, width, Ink);
            pen.Line(a, b, 3f, RiftBlue);
        }
        for (int j = 0; j < 8; j++)
        {
            float phase = Mathf.Repeat(age * 0.77f + 0.37f * j, 1f);
            Vector2 shard = _center + Direction(j * 2.4f) * (36f + 52f * phase);
            pen.Gem(shard, 7f - 4f * phase, Tint(color, 1f - phase));
        }
        pen.Star(_center, 8f + 6f * Mathf.Cos(age * 9f), Highlight);
    }
}
