using UnityEngine;

/// <summary>한 무기의 전투 모션만 모아 로비의 재련 정보와 분리한다.</summary>
[CreateAssetMenu(menuName = "Config/Weapon Motion")]
public sealed class WeaponMotion : ScriptableObject
{
    public AnimationClip Idle; // 대기 모션이다.
    public AnimationClip Attack1; // 첫 번째 평타다.
    public AnimationClip Attack2; // 두 번째 평타다.
    public AnimationClip Attack3; // 세 번째 평타다.
    public AnimationClip Attack4; // 네 번째 평타다.
    public Sprite[] TrailFrames; // 평타 1~4에서 잔상이 합성된 프레임이다.
    public Material TrailMaterial; // 네 동작의 잔상 마스크를 담은 용사 전용 머티리얼 원본이다.
    public AnimationClip SkillAttack; // 공격 스킬 모션이다.
    public AnimationClip BuffMotion; // 축복과 저주 시전 모션이다.

    /// <summary>원본 용사 클립 이름에 대응하는 무기 모션을 찾고 나머지 상태는 원본을 유지한다.</summary>
    public AnimationClip GetClip(string originalName)
    {
        return originalName switch
        {
            "Player_Idle" => Idle,
            "Player_Attack1" => Attack1,
            "Player_Attack2" => Attack2,
            "Player_Attack3" => Attack3,
            "Player_Attack4" => Attack4,
            "Player_Skill_Attack" => SkillAttack,
            "Player_BuffMotion" => BuffMotion,
            _ => null
        };
    }

    /// <summary>재련으로 결정된 외형 번호를 해당 무기의 모션 경로로 바꾼다.</summary>
    public static string GetPath(int index)
    {
        return $"WeaponMotions/Weapon_{index:D2}";
    }
}
