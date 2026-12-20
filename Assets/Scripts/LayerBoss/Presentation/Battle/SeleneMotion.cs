using UnityEngine;
using UnityEngine.UI;

/// <summary>세레네의 전투 초상과 빛을 움직이고 퇴장 시 공유 피격 머티리얼을 원상 복구한다.</summary>
public sealed class SeleneMotion
{
    private const string PortraitKeyword = "SELENE_PORTRAIT"; // 세레네를 표시할 때만 쓰는 셰이더 변형이다.
    private static readonly int _phaseId = Shader.PropertyToID("_SelenePhase"); // 눈빛, 흑일, 가슴의 별 순서로 누적되는 외형 단계다.
    private static readonly int _poseId = Shader.PropertyToID("_SelenePose"); // 호흡, 머리카락, 손과 눈꺼풀의 자세다.
    private static readonly int _castId = Shader.PropertyToID("_SeleneCast"); // 손 들기, 고개 숙이기, 낙뢰 충전, 시선의 섬광
    private Vector4 _cast; // 처치 시 마지막 시전 자세에서 자연스럽게 힘을 뺀다.
    private static readonly int _fallId = Shader.PropertyToID("_SeleneFall"); // 고개, 별의 섬광, 소멸과 낙하량이다.
    private readonly Image _portrait; // 전투 중 피격 머티리얼을 제공하는 초상이다.
    private readonly Image _aura; // 기존 Idle 및 Hit 클립의 발광 부분이다.
    private readonly Image _rays; // 흑일 뒤에서 퍼지는 빛살이다.
    private Material _material; // 이번 전투에서만 사용하는 피격 머티리얼 참조다.
    private int _frame; // 마지막으로 반영한 12fps 자세다.
    private Vector4 _pose; // 마지막 대기 자세에서 퇴장 동작을 이어간다.

    /// <summary>씬의 초상, 발광 애니메이션과 광선을 연결한다.</summary>
    public SeleneMotion(Image portrait, Image aura, Image rays)
    {
        _portrait = portrait;
        _aura = aura;
        _rays = rays;
    }

    /// <summary>첫 체력 단계와 눈을 뜬 기본 자세를 적용한다.</summary>
    public void BeginBattle(int phase)
    {
        _material = _portrait.material;
        _material.EnableKeyword(PortraitKeyword);
        SetHealthPhase(phase);
        _frame = -1;
        UpdatePose(0f, BossGesture.Idle, 0f, false);
    }

    /// <summary>전투에서 전달한 외형 단계를 이번 초상의 피격 머티리얼에 적용한다.</summary>
    public void SetHealthPhase(int phase)
    {
        _material.SetFloat(_phaseId, phase);
    }

    /// <summary>공용 시전은 손의 빛을 들어 올리고 역마력은 눈을 뜨며 보호막은 흑일을 펼친다.</summary>
    public void UpdatePose(float elapsed, BossGesture gesture, float strength, bool hasHit)
    {
        int frame = Mathf.FloorToInt(elapsed * 12f);
        if (_frame == frame)
        {
            return;
        }

        _frame = frame;
        float time = frame / 12f;
        float phase = time * Mathf.PI * 0.5f;
        int cycle = frame % 113;
        int distance = Mathf.Min(Mathf.Abs(cycle - 36), Mathf.Abs(cycle - 99));
        float blink = Mathf.Clamp01(1f - distance * 0.5f);
        blink *= 1f - strength;

        if (gesture == BossGesture.Guard)
        {
            float flash = hasHit ? strength : 0f;
            if (!hasHit)
            {
                blink = Mathf.Max(blink, Mathf.SmoothStep(0f, 1f, strength * 1.65f));
            }
            _cast = new Vector4(0f, strength, 0f, flash);
        }
        else if (gesture == BossGesture.Burst)
        {
            _cast = new Vector4(0.18f * strength, 0f, 0f, strength);
        }
        else
        {
            _cast = new Vector4(strength, 0f, strength, 0f);
        }
        _material.SetVector(_castId, _cast);
        _pose = new Vector4(Mathf.Sin(phase), Mathf.Sin(phase - 0.8f), Mathf.Sin(phase - 1.4f), blink);
        _material.SetVector(_poseId, _pose);
        _aura.canvasRenderer.SetAlpha((1f - blink) * Mathf.Clamp01(1f - strength * 4f));
        float light = 0.85f + 0.15f * _pose.x;
        _rays.canvasRenderer.SetAlpha(light * (1f - _cast.y * 0.85f) + _cast.w);
        _rays.rectTransform.localScale = Vector3.one * (1f - 0.13f * _cast.y + 0.31f * _cast.w);
        _rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, time * 2.5f);
    }

    /// <summary>남은 시전 자세와 눈빛을 거두고 가슴의 별에서 금빛 조각으로 소멸시킨다.</summary>
    public void UpdateDefeat(float time)
    {
        float bow = Mathf.SmoothStep(0f, 1f, time / 0.64f);
        float flare = Mathf.SmoothStep(0f, 1f, (time - 0.24f) / 0.4f) * Mathf.Clamp01((1.02f - time) / 0.38f);
        float dissolve = Mathf.Clamp01((time - 0.63f) / 1.15f);
        Vector4 pose = Vector4.Lerp(_pose, new Vector4(-1f, 0.7f, -1f, 1f), bow);
        pose.w = Mathf.Max(pose.w, Mathf.SmoothStep(0f, 1f, (time - 0.1f) / 0.24f));
        _material.SetVector(_castId, _cast * (1f - bow));
        _material.SetVector(_poseId, pose);
        _material.SetVector(_fallId, new Vector4(bow, flare, dissolve, dissolve * dissolve));
        _aura.canvasRenderer.SetAlpha((1f - pose.w) * Mathf.Clamp01(1f - (_cast.x + _cast.y) * 4f * (1f - bow)));
        _rays.canvasRenderer.SetAlpha((0.7f + 1.9f * flare) * (1f - dissolve));
        _rays.rectTransform.localScale = Vector3.one * (1f + 0.35f * flare + 0.62f * dissolve);
    }

    /// <summary>승리, 시간 초과와 강제 이동 시 시전과 외형 단계, 자세와 광선을 복원한다.</summary>
    public void ResetPose()
    {
        if (_material == null)
        {
            return;
        }
        _material.DisableKeyword(PortraitKeyword);
        _material.SetFloat(_phaseId, 0f);
        _material.SetVector(_castId, Vector4.zero);
        _material.SetVector(_poseId, Vector4.zero);
        _material.SetVector(_fallId, Vector4.zero);
        _material = null;
        _aura.canvasRenderer.SetAlpha(1f);
        _rays.canvasRenderer.SetAlpha(1f);
        _rays.rectTransform.localRotation = Quaternion.identity;
        _rays.rectTransform.localScale = Vector3.one;
    }
}
