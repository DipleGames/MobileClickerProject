using UnityEngine;
using static PatternMesh;

/// <summary>보스의 예고 표시와 아군 디버프를 실제 발동 대상에 그린다.</summary>
public sealed partial class BossPatternGraphic
{
    /// <summary>보스 강화와 아군 약화의 계열마다 일관된 색을 고른다.</summary>
    private Color GetCastColor()
    {
        if (_casting is CounterPattern counter)
        {
            return GetCounterColor(counter.kind);
        }
        if (_casting is DebuffPattern debuff)
        {
            return debuff.kind switch
            {
                DebuffKind.Weakness or DebuffKind.CriticalSeal => Red,
                DebuffKind.SpiritChain => Ember,
                DebuffKind.Stun or DebuffKind.TimeDistortion => Gold,
                _ => Violet
            };
        }
        return _boss.style switch
        {
            LayerBossStyle.Volkarn => _casting is BuffPattern { kind: BuffKind.IronSkin } ? _armorColor : _absorbColor,
            LayerBossStyle.Nereia => _casting is BuffPattern { kind: BuffKind.Shield } ? _pearlColor : Violet,
            LayerBossStyle.Erdanok => _forestColor,
            LayerBossStyle.Chronos => _clockColor,
            LayerBossStyle.Selene when _casting is BuffPattern { kind: BuffKind.ReverseMana } => Violet,
            _ => _eclipseColor
        };
    }

    /// <summary>상징물에 빛을 응축하고 체력바 아래에 시전명과 실제 남은 시간에 맞는 게이지를 그린다.</summary>
    private void DrawCast(PatternMesh pen)
    {
        Color tint = GetCastColor();
        Vector2 origin = GetOrigin();
        Vector2 title = GetCenter(_health) + Vector2.down * 98f;
        Vector2 icon = title + Vector2.left * (_titleWidth * 0.5f);
        float age = _casting.windup * _progress;
        for (int i = 0; i < 14; i++)
        {
            float d = 1f - Mathf.Repeat(age * 1.19f + i * 0.077f, 1f);
            Vector2 point = origin + Direction(i * 2.4f + age * 3f) * (24f + d * 76f);
            pen.Star(point, 4f + d * 6f, Tint(tint, 1f - 0.6f * d));
        }
        pen.Disc(origin, 122f, Tint(tint, _progress * 0.78f));
        pen.Star(origin, 38f * _progress * _progress, Highlight);
        if (_casting is DebuffPattern debuff)
        {
            DrawTransfer(pen, debuff.kind, origin, tint);
        }
        else if (_casting is CounterPattern { kind: CounterKind.SpiritChain })
        {
            DrawTransfer(pen, DebuffKind.SpiritChain, origin, tint);
        }
        else if (_boss.style == LayerBossStyle.Chronos)
        {
            pen.Clock(origin, 62f, -age * 6f, Gold);
        }

        pen.Backdrop(title + Vector2.down * 10f, Tint(Ink, 0.87f));
        switch (_casting)
        {
            case CounterPattern { kind: CounterKind.SpiritChain }:
                pen.Link(icon - new Vector2(8f, 7f), Direction(0.8f), true, 1f);
                pen.Link(icon + new Vector2(8f, 7f), Direction(0.8f), true, 1f);
                break;
            case DebuffPattern { kind: DebuffKind.Stun }:
                pen.Line(icon + new Vector2(10f, 20f), icon + Vector2.left * 9f, 6f, Gold);
                pen.Band(icon, 24f, 6f, Gold);
                pen.Line(icon + Vector2.right * 9f, icon - new Vector2(10f, 20f), 6f, Gold);
                break;
            case DebuffPattern { kind: DebuffKind.TimeDistortion }:
            case BuffPattern { kind: BuffKind.TimeRewind }:
                pen.Clock(icon, 21f, -age * 4f, Gold);
                break;
            case BuffPattern { kind: BuffKind.Regeneration or BuffKind.Purify }:
                pen.Band(icon, 34f, 9f, _forestColor);
                pen.Band(icon, 9f, 34f, _forestColor);
                break;
            case CounterPattern:
                pen.Gem(icon, 17f, tint);
                break;
            case BuffPattern:
                pen.Shield(icon, 21f, tint);
                break;
            default:
                pen.Gem(icon, 17f, tint);
                pen.Line(icon - Vector2.one * 19f, icon + Vector2.one * 19f, 5f, Ink);
                pen.Line(icon - Vector2.one * 19f, icon + Vector2.one * 19f, 3f, tint);
                break;
        }

        Vector2 bar = title + Vector2.down * 38f;
        Vector2 start = bar + Vector2.left * 184f;
        Vector2 tip = start + Vector2.right * (368f * _progress);
        pen.Band(bar, 368f, 7f, new Color32(88, 67, 76, 255));
        pen.Line(start, tip, 6f, tint);
        pen.Line(start + Vector2.up * 2f, tip + Vector2.up * 2f, 2f, Highlight);
        pen.Gem(start, 6f, tint);
        pen.Gem(bar + Vector2.right * 184f, 6f, tint);
        pen.Disc(tip, 35f, Tint(tint, 0.85f));
        pen.Star(tip, 12f, Highlight);
    }

    /// <summary>사슬은 무기를 감싼 후 정령으로, 다른 약화는 대상에 맞춰 빛줄기로 이동한다.</summary>
    private void DrawTransfer(PatternMesh pen, DebuffKind kind, Vector2 origin, Color tint)
    {
        if (kind == DebuffKind.Stun)
        {
            return;
        }
        bool chain = kind == DebuffKind.SpiritChain;
        if (chain)
        {
            // 망치가 가장 높이 올라온 순간에도 사슬 윗부분은 시전 게이지 아래에 둔다.
            origin.y = Mathf.Min(origin.y, GetCenter(_health).y - 178f);
            float span = _boss.style == LayerBossStyle.Volkarn ? 274f : 146f;
            int links = Mathf.RoundToInt(span / 17f);
            for (int i = 0; i <= links; i++)
            {
                float u = (float)i / links;
                if (u > _progress * 1.5f)
                {
                    break;
                }
                Vector2 p = origin + new Vector2((u - 0.5f) * span, 62f * u - 38f - Mathf.Sin(Mathf.PI * u) * 22f);
                pen.Link(p, new Vector2(span, 62f - 69f * Mathf.Cos(Mathf.PI * u)).normalized, i % 2 == 0, 1f);
            }
        }
        float progress = 1f - (1f - _progress) * _casting.windup / (chain ? 0.27f : 0.35f);
        if (progress <= 0f)
        {
            return;
        }
        Vector2 target = kind switch
        {
            DebuffKind.SpiritChain or DebuffKind.SpiritWeakness or DebuffKind.TimeDistortion => GetCenter(_spirit),
            DebuffKind.ManaDisruption or DebuffKind.Silence => GetSlotTarget(kind),
            _ => GetCenter(_hero)
        };
        Vector2 bend = chain ? Vector2.left * 92f : Vector2.up * 84f;
        DrawTrail(pen, origin, target, bend, progress, tint, chain);
    }

    /// <summary>빛이나 고리를 같은 곡선의 서로 다른 지점에 놓아 잔상을 표현한다.</summary>
    private static void DrawTrail(PatternMesh pen, Vector2 start, Vector2 end, Vector2 bend, float progress, Color tint, bool chain = false)
    {
        if (progress < 0f || progress > 1.2f)
        {
            return;
        }
        for (int i = 0; i < 12; i++)
        {
            float t = progress - i * (chain ? 0.033f : 0.018f);
            if (t < 0f || t > 1f)
            {
                continue;
            }
            Vector2 point = Vector2.Lerp(start, end, t) + bend * (4f * t * (1f - t));
            if (chain)
            {
                pen.Link(point, (end - start + bend * (4f - 8f * t)).normalized, i % 2 == 0, 1f - i / 12f);
            }
            else
            {
                pen.Gem(point, 9f - i * 0.6f, Tint(tint, 1f - i / 12f));
            }
            if (i == 0)
            {
                pen.Disc(point, 62f, Tint(tint, 0.8f));
                pen.Star(point, 15f, Highlight);
            }
        }
    }

    /// <summary>교란은 쿨타임이 진행 중인 칸을 우선하고 침묵은 장착 칸의 중심을 가리킨다.</summary>
    private Vector2 GetSlotTarget(DebuffKind kind)
    {
        int count = 0;
        Vector2 sum = Vector2.zero;
        for (int i = 0; i < _slots.Count; i++)
        {
            SkillExecutor slot = _slots[i];
            if (slot.Skill == null)
            {
                continue;
            }
            Vector2 point = GetCenter((RectTransform)slot.transform);
            if (kind == DebuffKind.ManaDisruption && slot.Skill.RemainingCoolTime > 0f)
            {
                return point;
            }
            sum += point;
            count++;
        }
        return count == 0 ? GetCenter(_hero) : sum / count;
    }

    /// <summary>기존 낙뢰와 별, 쇠약 아이콘을 유지하고 정령 사슬은 전용 터치 컴포넌트에 맡긴다.</summary>
    private void DrawDebuff(PatternMesh pen, DebuffPattern debuff, float age)
    {
        DebuffKind kind = debuff.kind;
        if (kind is DebuffKind.Silence or DebuffKind.ManaDisruption)
        {
            DrawSkillSlots(pen, debuff, age);
            return;
        }
        if (kind == DebuffKind.SpiritChain)
        {
            return;
        }
        Vector2 point = GetCenter(kind is DebuffKind.TimeDistortion or DebuffKind.SpiritWeakness ? _spirit : _hero);
        switch (kind)
        {
            case DebuffKind.Stun:
                pen.Burst(point - Vector2.up * 58f, age, 88f, Aqua);
                break;
            case DebuffKind.CriticalSeal:
                point += new Vector2(56f, -6f);
                pen.Burst(point, age, 86f, Red);
                pen.Disc(point, 28f, Tint(Ink, 0.87f), false);
                pen.Gem(point, 21f, Red);
                pen.Line(point - Vector2.one * 21f, point + Vector2.one * 21f, 10f, Ink);
                pen.Line(point - Vector2.one * 21f, point + Vector2.one * 21f, 5f, Red);
                break;
            case DebuffKind.Weakness:
            case DebuffKind.SpiritWeakness:
                Color shade = kind == DebuffKind.Weakness ? Red : Violet;
                pen.Burst(point, age, 82f, shade);
                for (int i = 0; i < 5; i++)
                {
                    float drift = Mathf.Repeat(age * 1.33f + i * 0.2f, 1f);
                    Vector2 tip = point + new Vector2(Mathf.Cos(i * 2.4f) * 53f, 66f - drift * 115f);
                    Color tail = Tint(shade, Mathf.Sin(Mathf.PI * drift));
                    pen.Line(tip + Vector2.up * 25f, tip, 3f, tail);
                    pen.Line(tip + new Vector2(-8f, 8f), tip, 3f, tail);
                    pen.Line(tip + new Vector2(8f, 8f), tip, 3f, tail);
                }
                break;
            case DebuffKind.TimeDistortion:
                pen.Burst(point, age, 88f, Gold);
                pen.Arc(point, 54f, 0f, Circle, 2f, Gold);
                pen.Star(point + Direction(-age * 1.3f) * 54f, 9f, Highlight);
                pen.Clock(point + new Vector2(44f, 38f), 23f, -age * 1.3f, Gold);
                break;
        }
    }

    /// <summary>침묵은 장착된 스킬을 잠그고 교란은 남은 초를 가리지 않도록 외곽에만 그린다.</summary>
    private void DrawSkillSlots(PatternMesh pen, DebuffPattern debuff, float age)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            SkillExecutor slot = _slots[i];
            if (slot.Skill == null || !slot.gameObject.activeInHierarchy)
            {
                continue;
            }
            RectTransform rect = (RectTransform)slot.transform;
            Vector2 point = GetCenter(rect);
            float radius = Mathf.Min(rect.rect.width, rect.rect.height) * 0.39f;
            if (debuff.kind == DebuffKind.Silence)
            {
                pen.Disc(point, radius, Tint(Ink, 0.78f), false);
                pen.Arc(point, radius, Mathf.PI * 0.5f, Circle * (1f - age / debuff.duration), 4f, Violet);
                pen.Arc(point + Vector2.up * 5f, 14f, 0f, Mathf.PI, 5f, Highlight);
                pen.Band(point - Vector2.up * 6f, 36f, 24f, Violet);
                pen.Band(point - Vector2.up * 6f, 5f, 12f, Ink);
                pen.Burst(point, age, 77f, Violet);
            }
            else if (slot.Skill.RemainingCoolTime > 0f)
            {
                for (int j = 0; j < 3; j++)
                {
                    float angle = Circle * j / 3f - age;
                    pen.Arc(point, radius, angle, 1.33f, 3f, Violet);
                    pen.Star(point + Direction(angle) * radius, 6f, Highlight);
                }
                pen.Clock(point + new Vector2(0.81f, 0.77f) * radius, 23f, -age * 1.65f, Violet);
            }
        }
    }
}
