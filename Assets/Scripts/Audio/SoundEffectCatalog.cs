using UnityEngine;

public enum SoundEffectId
{
    AttackImpact, MonsterDefeat, BossDefeat, GoldCollect, SkillCast,
    SkillImpact, BossAppear, BossTimeout, ArtifactUnlock, RewardClaim,
    RefinementSuccess, RefinementFailure, RefinementMaintain,
    SkillEquip, SkillUnequip
}

[CreateAssetMenu(menuName = "Audio/Sound Effect Catalog")]
public class SoundEffectCatalog : ScriptableObject
{
    [SerializeField] private AudioClip _attackImpact; // 기본 공격 적중 소리다.
    [SerializeField] private AudioClip _monsterDefeat; // 일반 몬스터 처치 소리다.
    [SerializeField] private AudioClip _bossDefeat; // 보스 처치 소리다.
    [SerializeField] private AudioClip _goldCollect; // 골드 정산 소리다.
    [SerializeField] private AudioClip _skillCast; // 기본 스킬 시전 소리다.
    [SerializeField] private AudioClip _skillImpact; // 스킬 피해 적중 소리다.
    [SerializeField] private AudioClip _bossAppear; // 보스 등장 소리다.
    [SerializeField] private AudioClip _bossTimeout; // 보스 제한시간 만료 소리다.
    [SerializeField] private AudioClip _artifactUnlock; // 유물 해금 팝업 소리다.
    [SerializeField] private AudioClip _rewardClaim; // 보상 적용과 표시 소리다.
    [SerializeField] private AudioClip _refinementSuccess; // 무기 재련 성공 소리다.
    [SerializeField] private AudioClip _refinementFailure; // 무기 재련 실패 소리다.
    [SerializeField] private AudioClip _refinementMaintain; // 무기 재련 단계 유지 소리다.

    [SerializeField] private AudioClip _skillEquip; // 스킬 장착, 이동 또는 교체를 완료한 소리다.
    [SerializeField] private AudioClip _skillUnequip; // 길게 눌러 장착을 해제한 소리다.

    /// <summary>
    /// 스킬 장착과 해제를 포함해 요청한 효과음에 연결된 클립을 반환한다.
    /// </summary>
    public AudioClip GetClip(SoundEffectId id)
    {
        return id switch
        {
            SoundEffectId.AttackImpact => _attackImpact,
            SoundEffectId.MonsterDefeat => _monsterDefeat,
            SoundEffectId.BossDefeat => _bossDefeat,
            SoundEffectId.GoldCollect => _goldCollect,
            SoundEffectId.SkillCast => _skillCast,
            SoundEffectId.SkillImpact => _skillImpact,
            SoundEffectId.BossAppear => _bossAppear,
            SoundEffectId.BossTimeout => _bossTimeout,
            SoundEffectId.ArtifactUnlock => _artifactUnlock,
            SoundEffectId.RewardClaim => _rewardClaim,
            SoundEffectId.RefinementSuccess => _refinementSuccess,
            SoundEffectId.RefinementFailure => _refinementFailure,
            SoundEffectId.RefinementMaintain => _refinementMaintain,
            SoundEffectId.SkillEquip => _skillEquip,
            SoundEffectId.SkillUnequip => _skillUnequip,
            _ => null
        };
    }
}
