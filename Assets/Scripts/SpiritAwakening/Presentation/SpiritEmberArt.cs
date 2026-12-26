using UnityEngine;

/// <summary>화상 중첩과 피해 시각을 몬스터 피격 셰이더의 청염 강도로 변환한다.</summary>
internal sealed class SpiritEmberArt
{
    private const float FrameDuration = 1f / 20f; // 청염의 도트 애니메이션 간격이다.
    private const float PulseDuration = 0.22f; // 화상 피해로 결이 밝아지는 시간이다.
    private const float IgnitionDuration = 0.46f; // 최대 중첩에 처음 닿을 때의 점화 시간이다.
    private float _strength; // 현재 화상의 최대 중첩 대비 비율이다.
    private float _pulse; // 직전 화상 피해의 남은 발광량이다.
    private float _ignition; // 최대 중첩 점화의 남은 진행률이다.
    private float _elapsed; // 이 대상에서 화상이 유지된 전투 시간이다.
    private int _frame = -1; // 같은 도트 프레임을 다시 보내지 않도록 기억한다.

    /// <summary>이미 최대 중첩인 상태에서 평타가 들어오면 점화를 반복하지 않는다.</summary>
    internal void SetLayers(int count, int maximum)
    {
        float strength = Mathf.Clamp01(count / (float)maximum);
        if (_strength < 1f && strength >= 1f)
        {
            _ignition = 1f;
        }
        _strength = strength;
    }

    /// <summary>표시할 프레임이 바뀌거나 화상 피해가 발생할 때만 전용 머티리얼을 갱신한다.</summary>
    internal void Tick(Monster target, float elapsed, bool damageTick)
    {
        _elapsed += elapsed;
        _pulse = damageTick ? 1f : Mathf.Max(0f, _pulse - elapsed / PulseDuration);
        _ignition = Mathf.Max(0f, _ignition - elapsed / IgnitionDuration);
        int frame = Mathf.FloorToInt(_elapsed / FrameDuration);
        if (!damageTick && frame == _frame)
        {
            return;
        }
        _frame = frame;
        float ignition = 4f * _ignition * (1f - _ignition);
        target.SetBurnVisual(new Vector4(_strength, _pulse * _pulse, ignition, frame * FrameDuration));
    }

    /// <summary>만료, 장착 해제 또는 전투 전환 때 이전 대상의 청염을 지운다.</summary>
    internal void Clear(Monster target)
    {
        if (_strength > 0f && target != null)
        {
            target.SetBurnVisual(Vector4.zero);
        }
        _strength = 0f;
        _pulse = 0f;
        _ignition = 0f;
        _elapsed = 0f;
        _frame = -1;
    }
}
