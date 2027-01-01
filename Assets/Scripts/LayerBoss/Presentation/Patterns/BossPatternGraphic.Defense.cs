using UnityEngine;
using static PatternMesh;

/// <summary>공용 디버프와 동시에 유지될 수 있는 계층 보스 전용 방어 연출이다.</summary>
public sealed partial class BossPatternGraphic
{
    [Header("보스 강화 색상")]
    [SerializeField] private Color _absorbColor = new Color32(255, 145, 49, 255); // 공격 흡수 광륜
    [SerializeField] private Color _armorColor = new Color32(128, 208, 255, 255); // 강철 피부 반사광
    [SerializeField] private Color _pearlColor = new Color32(101, 231, 255, 255); // 진주 장막의 물빛
    [SerializeField] private Color _forestColor = new Color32(112, 255, 167, 255); // 정화와 초재생
    [SerializeField] private Color _clockColor = new Color32(255, 202, 87, 255); // 시간 회귀와 스킬 저항
    [SerializeField] private Color _eclipseColor = new Color32(255, 187, 63, 255); // 흑일 외곽의 햇살

    /// <summary>보스 단위 시간과 실제 남은 효과를 함께 사용해 각 패턴을 독립적으로 종료한다.</summary>
    private void DrawBossEffects(PatternMesh pen)
    {
        Vector2 core = GetPoint(_boss.target);
        for (int i = 0; i < _defense.Active.Count; i++)
        {
            var state = _defense.Active[i];
            float age = Mathf.Max(0f, state.buff.duration - (state.end - _time));
            switch (state.buff.kind)
            {
                case BuffKind.IronSkin:
                    DrawArmor(pen, age);
                    break;
                case BuffKind.AttackAbsorption:
                    DrawAbsorption(pen, age);
                    break;
                case BuffKind.SoulFeast:
                    DrawOrbit(pen, GetOrigin(), 61f, Violet, -age);
                    break;
                case BuffKind.Purify:
                    DrawPurify(pen, core, age);
                    break;
                case BuffKind.Regeneration:
                    DrawRegeneration(pen, core, age);
                    break;
                case BuffKind.SkillResistance:
                    DrawResistance(pen, core, age);
                    break;
                case BuffKind.ReverseMana:
                    DrawOrbit(pen, GetOrigin(), 67f, Violet, -age);
                    break;
            }
        }
        if (_shieldRatio > 0f)
        {
            DrawBarrier(pen, _time - _shieldStart);
        }
        if (_time - _rewind < 1.35f)
        {
            DrawRewind(pen, _time - _rewind);
        }
        if (_time - _blocked < 0.42f)
        {
            pen.Burst(GetPalm(), _time - _blocked, 104f, _absorbColor);
        }
        if (_time - _drained < 0.53f)
        {
            DrawTrail(pen, core, GetOrigin(), Vector2.up * 125f, (_time - _drained) / 0.43f, Violet);
        }
        if (_time - _recharged < 0.88f)
        {
            DrawTrail(pen, _skillOrigin, GetOrigin(), Vector2.up * 262f, (_time - _recharged) / 0.46f, Violet);
            pen.Burst(GetOrigin(), _time - _recharged - 0.46f, 137f, Violet);
        }
        pen.Burst(core, _time - _healed, 135f, _forestColor);
    }

    /// <summary>손을 내미는 모션 위에 방어 문양과 횟수의 어두운 받침을 표시한다.</summary>
    private void DrawAbsorption(PatternMesh pen, float age)
    {
        Vector2 palm = GetPalm();
        float hit = Mathf.Clamp01(1f - (_time - _blocked) / 0.24f);
        float radius = 99f + 22f * hit;
        DrawOrbit(pen, palm, radius, _absorbColor, age * 1.5f);
        pen.Disc(palm, radius, Tint(Ink, 0.87f));
        pen.Band(palm, 154f, 60f, Tint(Ink, 0.74f));
        pen.Shield(palm + Vector2.left * 43f, 35f, Color.Lerp(_absorbColor, Highlight, hit));
    }

    /// <summary>네 갈래의 짧은 광륜을 회전시킨다.</summary>
    private static void DrawOrbit(PatternMesh pen, Vector2 point, float radius, Color color, float time)
    {
        for (int i = 0; i < 4; i++)
        {
            float angle = i * Mathf.PI * 0.5f - time * 0.66f;
            pen.Arc(point, radius, angle, 1.06f, 3f, color);
            pen.Arc(point, radius + 8f, angle + 0.2f, 0.4f, 2f, Tint(Highlight, color.a * 0.72f));
            Vector2 spark = point + Direction(angle) * radius;
            pen.Disc(spark, 49f, Tint(color, 0.55f));
            pen.Star(spark, 13f, color);
        }
    }

    /// <summary>어깨 갑옷을 따라 차가운 반사광이 순차적으로 흐른다.</summary>
    private void DrawArmor(PatternMesh pen, float age)
    {
        Vector2 shoulder = GetPoint(new Vector2(0.76f, 0.63f));
        for (int i = 0; i < 4; i++)
        {
            Vector2 plate = shoulder + new Vector2(i * 11f, -i * 39f);
            float phase = Mathf.Repeat(age * 0.74f - i * 0.13f, 1f);
            float alpha = Mathf.Sin(phase * Mathf.PI);
            pen.Arc(plate, 115f, 0.32f, 2.12f, 4f, Tint(_armorColor, alpha));
            pen.Star(plate + Direction(2.44f - phase * 2.12f) * 115f, 16f * alpha, Highlight);
        }
        pen.Shield(shoulder, 42f, _armorColor);
        pen.Burst(shoulder, age, 122f, _armorColor);
    }

    /// <summary>보호막 종류에 따라 진주, 역마력 충전, 흑일을 구분하고 잔량을 외곽 호에 반영한다.</summary>
    private void DrawBarrier(PatternMesh pen, float age)
    {
        Vector2 center = GetPoint(new Vector2(0.55f, 0.54f));
        if (_boss.style == LayerBossStyle.Nereia)
        {
            float radius = Mathf.SmoothStep(127f, 283f, age / 0.39f);
            DrawOrbit(pen, center, radius, _pearlColor, age);
            pen.Arc(center, radius - 6f, Mathf.PI * 0.5f, -Circle * _shieldRatio, 3f, Tint(_pearlColor, 0.8f));
            for (int i = 0; i < 13; i++)
            {
                Vector2 gem = center + Direction(Circle * i / 13f - age * 0.28f) * radius;
                pen.Disc(gem, 38f, Tint(_pearlColor, 0.71f));
                pen.Disc(gem, 8f, _pearlColor, false);
                pen.Star(gem + new Vector2(-2f, 3f), 7f, Highlight);
            }
        }
        else if (_eclipse)
        {
            Vector2 sun = GetOrigin();
            float radius = Mathf.SmoothStep(42f, 82f, age);
            pen.Disc(sun, 170f, Tint(_eclipseColor, 0.8f));
            pen.Disc(sun, radius, Tint(Ink, 0.94f), false);
            pen.Arc(sun, radius, 0f, Circle, 4f, _eclipseColor);
            for (int i = 0; i < 20; i++)
            {
                Vector2 dir = Direction(age * 0.75f + i * Circle / 20f);
                pen.Line(sun + dir * radius, sun + dir * (radius + 9f + 14f * (i % 2)), 3f, _eclipseColor);
            }
            pen.Star(sun + Direction(age * 2f) * radius, 23f, Highlight);
            DrawOrbit(pen, center, 289f, _eclipseColor, age * 0.46f);
        }
        else
        {
            DrawOrbit(pen, center, 237f, Violet, _time);
        }
    }

    /// <summary>잎과 정화 파동을 저주 면역이 끝날 때까지 위로 올린다.</summary>
    private void DrawPurify(PatternMesh pen, Vector2 core, float age)
    {
        pen.Burst(core, age, 241f, _forestColor);
        for (int i = 0; i < 24; i++)
        {
            float t = Mathf.Repeat(i * 0.12f + age * 0.58f, 1f);
            Vector2 offset = new((i - 12) * 32f + Mathf.Sin(i * 2f + age * 4f) * 43f, 460f * t - 195f);
            pen.Gem(core + offset, 8f, Tint(_forestColor, Mathf.Sin(t * Mathf.PI)));
        }
        for (int i = 0; i < 3; i++)
        {
            float t = Mathf.Repeat(age * 0.76f + i / 3f, 1f);
            pen.Arc(core + Vector2.up * (128f + t * 340f), 341f, -2.39f, 1.62f, 4f, Tint(_forestColor, Mathf.Sin(t * Mathf.PI)));
        }
    }

    /// <summary>초재생 동안 회복 십자를 띄운다. 실제 회복의 파편은 별도로 재생한다.</summary>
    private void DrawRegeneration(PatternMesh pen, Vector2 core, float age)
    {
        for (int i = 0; i < 12; i++)
        {
            float t = Mathf.Repeat(age * 0.8f + i * 0.31f, 1f);
            Vector2 pos = core + new Vector2((i - 6) * 55f, t * 344f - 180f);
            Color tint = Tint(_forestColor, Mathf.Sin(t * Mathf.PI));
            pen.Band(pos, 18f, 5f, tint);
            pen.Band(pos, 5f, 18f, tint);
        }
    }

    /// <summary>스킬과 저주를 줄이는 다섯 방패를 보스 앞에 펼친다.</summary>
    private void DrawResistance(PatternMesh pen, Vector2 core, float age)
    {
        for (int i = 0; i < 5; i++)
        {
            float angle = 0.22f + i * 0.64f + Mathf.Sin(age) * 0.1f;
            Vector2 point = core + Direction(angle) * 170f;
            pen.Arc(core, 170f, angle - 0.28f, 0.56f, 3f, Tint(_clockColor, 0.63f));
            pen.Shield(point, 26f, _clockColor);
        }
        pen.Burst(core, age, 196f, _clockColor);
    }

    /// <summary>회귀한 체력을 따라 시계가 거꾸로 회전하고 체력바로 빛이 이동한다.</summary>
    private void DrawRewind(PatternMesh pen, float age)
    {
        Vector2 center = GetPoint(new Vector2(0.53f, 0.57f));
        float fade = Mathf.Clamp01((1.35f - age) / 0.46f);
        Color color = Tint(_clockColor, fade);
        pen.Clock(center, 211f, age * 8f - 1.55f, color);
        for (int i = 0; i < 12; i++)
        {
            float theta = age * 3f + i * Circle / 12f;
            pen.Arc(center, 227f, theta, 0.25f, 3f, color);
            pen.Star(center + Direction(theta) * 227f, 11f * fade, color);
        }
        DrawTrail(pen, center, GetCenter(_health), Vector2.up * 52f, (age - 0.25f) / 0.53f, color);
    }
}
