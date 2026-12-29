using System;
using UnityEngine;
using UnityEngine.UI;
using static PatternMesh;

/// <summary>정령 주변의 사슬을 터치한 순서대로 끊고 입력은 실제 평타 경로에서만 받는다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SpiritChainView : MaskableGraphic
{
    [SerializeField] private RectTransform _spirit; // 구속 중 따라다닐 정령의 위치
    [SerializeField] private AudioClip _breakSound; // 사슬 하나를 끊을 때의 짧은 파열음
    [SerializeField] private AudioClip _releaseSound; // 마지막 사슬을 풀었을 때의 해방음
    private readonly float[] _brokenAt = new float[10]; // 연타 시에도 각 구간의 파편을 따로 재생할 시각
    private int _hits; // 남은 터치 횟수
    private int _total; // 이번 구속 시작 시 필요한 터치 횟수
    private float _elapsed; // 빙결을 제외한 구속 연출 시간
    private float _releasedAt; // 모든 사슬이 풀린 시각
    public RectTransform Spirit => _spirit;

    /// <summary>남은 횟수가 줄어든 구간만 분리하고 입력은 평타 레이어로 통과시킨다.</summary>
    public void SetHits(int hits)
    {
        if (_hits == hits)
        {
            return;
        }
        if (hits > _hits)
        {
            _elapsed = 0f;
            _total = hits;
            Array.Fill(_brokenAt, -1f);
            gameObject.SetActive(true);
            FollowSpirit();
        }
        else
        {
            for (int i = _total - _hits; i < Mathf.Min(_total - hits, _brokenAt.Length); i++)
            {
                _brokenAt[i] = _elapsed;
            }
            if (hits == 0)
            {
                _releasedAt = _elapsed;
            }
        }

        _hits = hits;
        raycastTarget = false;
        SetVerticesDirty();
    }

    /// <summary>전투 종료 시 해방 잔상과 터치 판정을 즉시 지운다.</summary>
    public void ClearChain()
    {
        _hits = _total = 0;
        raycastTarget = false;
        gameObject.SetActive(false);
    }

    /// <summary>빙결 시 정지하는 대응 시계로 해방 파편을 재생한다.</summary>
    public void Advance(float deltaTime)
    {
        if (_total == 0)
        {
            return;
        }
        _elapsed += deltaTime;
        if (_hits == 0 && _elapsed - _releasedAt > 0.45f)
        {
            ClearChain();
            return;
        }
        SetVerticesDirty();
    }

    /// <summary>전투 화면이 흔들릴 때도 사슬이 정령의 중심을 따라가게 한다.</summary>
    private void LateUpdate()
    {
        FollowSpirit();
    }

    /// <summary>정령 중심을 사슬의 월드 위치에 맞춘다.</summary>
    private void FollowSpirit()
    {
        rectTransform.position = _spirit.TransformPoint(_spirit.rect.center);
    }

    /// <summary>평타 경로에서 해제가 확인된 경우에만 고리 파손음 또는 해방음을 낸다.</summary>
    public void PlayHit()
    {
        AudioManager.Instance?.PlaySoundEffect(_hits == 0 ? _releaseSound : _breakSound);
    }

    /// <summary>얼굴을 비운 원형 사슬과 터치별 파편, 해방 시 푸른 섬광을 그린다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_total == 0)
        {
            return;
        }
        var pen = new PatternMesh(mesh);
        int count = Mathf.Min(_brokenAt.Length, _total);
        float radius = 60f + 14f * (1f - Mathf.Clamp01(_elapsed * 6f));
        if (_hits > 0)
        {
            pen.Arc(Vector2.zero, radius - 8f, _elapsed, 2f * Mathf.PI, 2f, Tint(Ember, 0.72f));
            pen.Burst(Vector2.zero, _elapsed, 90f, Ember);
        }
        else
        {
            float age = _elapsed - _releasedAt;
            pen.Burst(Vector2.zero, age, 120f, Aqua);
            pen.Arc(Vector2.zero, 26f + age * 185f, 0f, 2f * Mathf.PI, 3f, Tint(Aqua, 1f - age / 0.45f));
        }
        int links = Mathf.Max(2, Mathf.RoundToInt(25f / count));
        for (int i = 0; i < count; i++)
        {
            float angle = Mathf.PI * 0.5f - 2f * Mathf.PI * i / count;
            bool intact = _brokenAt[i] < 0f;
            if (_hits > 0)
            {
                pen.Gem(new Vector2((i - (count - 1) * 0.5f) * 22f, -76f), 8f, intact ? Gold : Ink);
            }
            float age = intact ? 0f : _elapsed - _brokenAt[i];
            if (age >= 0.42f)
            {
                continue;
            }
            if (!intact)
            {
                pen.Burst(Direction(angle - Mathf.PI / count) * radius, age, 76f, Gold);
            }
            float fade = 1f - age / 0.42f;
            for (int j = 0; j < links; j++)
            {
                float theta = angle - 2f * Mathf.PI * j / (links * count);
                Vector2 point = Direction(theta) * (radius + age * (102f + 19f * j)) + Vector2.down * (age * age * 220f);
                pen.Link(point, Direction(theta + Mathf.PI * 0.5f + age * (j - 2)), j % 2 == 0, fade);
                if (j == 0)
                {
                    pen.Gem(point, 10f, Tint(Gold, fade));
                }
            }
        }
    }
}
