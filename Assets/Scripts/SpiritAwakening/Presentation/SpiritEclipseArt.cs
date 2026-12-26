using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>일식과 월식의 전환, 축적, 적중 프레임을 정령의 기존 UI 메시 한 장에 합친다.</summary>
[Serializable]
internal sealed class SpiritEclipseArt
{
    [SerializeField] private Texture2D _sheet; // 천체와 두 종류의 타격을 담은 8행 8열 PixelFX 시트다.
    [SerializeField] private Vector2 _offset = new(0f, 102f); // 정령 중심부터 마력 구슬 위 천체까지의 거리다.
    [SerializeField, Min(1f)] private float _size = 84f; // 천체 셀의 표시 크기다.
    [SerializeField, Min(1f)] private float _sunHitSize = 132f; // 평타마다 짧게 번쩍이는 태양의 크기다.
    [SerializeField, Min(1f)] private float _moonHitSize = 274f; // 방출 시 달빛이 휘어지는 영역의 크기다.
    private const int Columns = 8; // 시트 한 줄의 셀 수다.
    private const int OpeningFrames = 7; // 천체가 교대할 때만 재생하는 프레임 수다.
    private const int CycleFrames = 16; // 각 천체가 반복하는 프레임 수다.
    private const float FrameRate = 20f; // 천체와 적중 잔상의 갱신 빈도다.
    private const float SunDuration = 0.25f; // 즉발 섬광은 짧게 유지한다.
    private const float MoonDuration = 0.4f; // 축적 방출은 두 호가 교차할 때까지 유지한다.
    private float _start; // 현재 천체가 떠오르기 시작한 시각이다.
    private int _drawnFrame = -1; // 직전 메시 갱신에서 그린 시간 순번이다.
    private int _light; // 표시할 달빛 수다. 실제 피해 누적과 별개다.
    private SpiritCue _phase; // 현재 해 또는 달의 상태다.
    private Impact _sun; // 교대 직후에도 달빛 방출과 동시에 보일 수 있는 즉발 잔상이다.
    private Impact _moon; // 다음 해가 뜬 뒤에도 끝까지 재생할 달빛 잔상이다.

    private struct Impact
    {
        internal Vector2 Center; // 적중 당시 정령 기준 위치다.
        internal float End; // 잔상이 사라지는 전투 시각이다.
    }

    internal Texture2D Sheet => _sheet;
    internal bool Active => _phase is SpiritCue.Sun or SpiritCue.Moon;

    /// <summary>천체가 바뀌면 교대 모션을 시작하고 달이 유지될 때는 별 수만 바꾼다.</summary>
    internal void SetPhase(SpiritCue phase, int light)
    {
        if (_phase != phase)
        {
            _phase = phase;
            _start = Time.time;
            _drawnFrame = -1;
            if (!Active)
            {
                _sun = default;
                _moon = default;
            }
        }
        _light = Mathf.Clamp(light, 0, 8);
    }

    /// <summary>태양의 즉발과 달빛의 방출은 서로의 적중 잔상을 지우지 않는다.</summary>
    internal void PlayImpact(SpiritCue cue, Vector2 center)
    {
        if (cue == SpiritCue.Moon)
        {
            _moon = new Impact { Center = center, End = Time.time + MoonDuration };
        }
        else
        {
            _sun = new Impact { Center = center, End = Time.time + SunDuration };
        }
    }

    /// <summary>프레임이 바뀔 때만 기존 정령 메시를 다시 그린다.</summary>
    internal bool NeedsRedraw(float now)
    {
        return _drawnFrame != Mathf.FloorToInt((now - _start) * FrameRate);
    }

    /// <summary>천체를 마력 구슬 위에 띄우고 누적 별은 초승달의 바깥 호에 정렬한다.</summary>
    internal void Draw(VertexHelper mesh, float now)
    {
        _drawnFrame = Mathf.FloorToInt((now - _start) * FrameRate);
        if (_sheet == null)
        {
            return;
        }

        bool lunar = _phase == SpiritCue.Moon;
        bool opening = _drawnFrame < OpeningFrames;
        int cycle = Mathf.Max(0, _drawnFrame - OpeningFrames) % CycleFrames;
        int frame = opening ? (lunar ? 56 : 48) + _drawnFrame : (lunar ? 16 : 0) + cycle;
        float rise = opening ? (_drawnFrame + 1f) / (OpeningFrames + 1f) : 1f;
        Vector2 center = _offset + Vector2.up * ((rise - 1f) * 9f);
        DrawCell(mesh, frame, center, _size * (0.72f + 0.28f * rise));

        if (lunar)
        {
            for (int i = 0; i < _light; i++)
            {
                float angle = (155f - 130f * i / 7f) * Mathf.Deg2Rad;
                Vector2 orbit = new(Mathf.Cos(angle), Mathf.Sin(angle));
                float twinkle = 0.5f + 0.5f * Mathf.Cos((cycle - i * 2) * Mathf.PI / 8f);
                DrawCell(mesh, 63, center + orbit * (_size * 0.43f), 11f + 5f * twinkle);
            }
        }
        DrawImpact(mesh, _moon, 40, _moonHitSize, MoonDuration, now);
        DrawImpact(mesh, _sun, 32, _sunHitSize, SunDuration, now);
    }

    /// <summary>각 적중 연출의 재생 시간에 맞춰 여덟 프레임을 한 번만 읽는다.</summary>
    private static void DrawImpact(VertexHelper mesh, Impact impact, int rowStart, float size, float duration, float now)
    {
        if (impact.End <= now)
        {
            return;
        }
        int frame = Mathf.Clamp((int)((1f - (impact.End - now) / duration) * Columns), 0, Columns - 1);
        DrawCell(mesh, rowStart + frame, impact.Center, size);
    }

    /// <summary>좌상단부터 기록된 시트에서 한 셀을 골라 사각형 하나로 그린다.</summary>
    private static void DrawCell(VertexHelper mesh, int index, Vector2 center, float size)
    {
        const float step = 1f / Columns;
        float u = index % Columns * step;
        float v = 1f - (index / Columns + 1) * step;
        float r = size * 0.5f;
        int start = mesh.currentVertCount;
        mesh.AddVert(center + new Vector2(-r, -r), Color.white, new Vector2(u, v));
        mesh.AddVert(center + new Vector2(-r, r), Color.white, new Vector2(u, v + step));
        mesh.AddVert(center + new Vector2(r, r), Color.white, new Vector2(u + step, v + step));
        mesh.AddVert(center + new Vector2(r, -r), Color.white, new Vector2(u + step, v));
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start + 2, start + 3, start);
    }
}
