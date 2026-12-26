using UnityEngine;

/// <summary>전투 상태와 분리한 픽셀 표시의 종류다.</summary>
internal enum SpiritCue
{
    None, Thorn, Phantom, Seal, Twin, Charge, Sun, Moon
}

/// <summary>누적 수, 남은 시간, 발사 진행률을 공용 PixelFX 시트의 위치와 밝기로 표현한다.</summary>
internal readonly partial struct SpiritAbilityArt
{
    /// <summary>대상에 붙은 가시, 시계와 별을 표시한다. 가시는 최대 다섯 개만 그린다.</summary>
    public void DrawFocus(Vector2 center, SpiritCue cue, int count, float elapsed)
    {
        switch (cue)
        {
            case SpiritCue.Thorn:
                int visible = Mathf.Min(count, 5);
                for (int i = 0; i < visible; i++)
                {
                    float angle = 0.5f * Mathf.PI + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 0.78f;
                    Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                    float offset = i == visible - 1 ? 31f * (1f - Mathf.Clamp01(elapsed * 9f)) : 0f;
                    Vector2 root = center + direction * (94f + offset);
                    DrawQuad(Cell.Thorn, root, -direction, 96f, 93f, (_frame + i) % Frames);
                }
                break;
            case SpiritCue.Seal:
                DrawClock(center, Mathf.Clamp01(elapsed));
                break;
            case SpiritCue.Twin:
                DrawCell(Cell.Twins, center + Vector2.up * 97f, 122f, _frame);
                break;
        }
    }

    /// <summary>실제 봉인 경과 시간에 맞춰 시곗바늘을 돌려 해제 순간에 정오를 가리킨다.</summary>
    private void DrawClock(Vector2 center, float progress)
    {
        float angle = (0.25f - progress) * 2f * Mathf.PI;
        Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
        float radius = Mathf.Lerp(111f, 95f, progress);
        DrawCell(Cell.Clock, center, radius * 2.8f, _frame);
        DrawQuad(Cell.Hand, center + direction * (radius * 0.43f), direction, radius, 47f);
        DrawCell(Cell.GoldStar, center + direction * (radius * 0.92f), 35f);
        DrawCell(Cell.GoldStar, center, 24f);
    }

    /// <summary>환영의 발사 위치를 따라가는 영혼불과 정령의 응축 궤도를 표시한다.</summary>
    public void DrawAura(SpiritCue cue, float charge)
    {
        if (charge > 0f)
        {
            DrawCell(Cell.Windup, Vector2.zero, 198f - 42f * charge, GetFrame(charge), charge);
            DrawCell(Cell.RoseStar, new Vector2(0f, 54f), 49f * charge, alpha: charge);
        }
        if (cue == SpiritCue.Phantom)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 origin = PhantomShotAction.GetOrigin(i);
                Cell cell = i == 0 ? Cell.BlueEcho : Cell.VioletEcho;
                DrawCell(cell, origin + Vector2.down * 17f, 133f, (_frame + 4 * i) % Frames);
            }
        }
    }

    /// <summary>준비 문양에 맞춰 결정 파쇄, 봉인 해제, 쌍성 교차 또는 응축 폭발을 한 번 그린다.</summary>
    public void DrawBurst(Vector2 center, SpiritCue cue, float t)
    {
        int frame = GetFrame(t);
        float fade = Mathf.Clamp01((1f - t) * 2.4f);
        switch (cue)
        {
            case SpiritCue.Thorn:
                DrawCell(Cell.Fracture, center, 282f, frame, fade);
                break;
            case SpiritCue.Seal:
                DrawCell(Cell.Break, center, 292f, frame, fade);
                break;
            case SpiritCue.Twin:
                DrawCell(Cell.Cross, center, 212f, frame, fade);
                break;
            case SpiritCue.Charge:
                DrawCell(Cell.Smash, center, 316f, frame, fade);
                break;
        }
    }
}
