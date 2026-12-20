using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritStorm")]
public sealed class SpiritStorm : SpiritSkillEffect
{
    public override int HitCount => Mathf.Clamp(
        Mathf.RoundToInt((float)(3d / StatManager.Instance.Spirit.AttackInterval.CurrentValue.ToDouble())), 1, 10);

    /// <summary>시전 시 정령 공격 간격으로 타격 수를 정하고 각 타격을 정령 스킬로 처리한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        int hits = HitCount;
        SkillManager.Instance.StartRepeatedAttack(hits, 0.1f, i =>
        {
            Monster monster = StageManager.Instance.CurrentMonster;
            RectTransform target = (RectTransform)monster.transform;
            float height = hits == 1 ? 0f : Mathf.Lerp(-110f, 110f, (float)i / (hits - 1));
            Vector2 offset = new(Mathf.Sin(i * 2.4f) * 76f, height);
            SkillEffectPlayer.PlayImpact(this, monster, target.TransformPoint(target.rect.center + offset));
            monster.ApplyDamage(damage, DamageType.Skill, source: DamageSource.SpiritSkill);
        });
    }
}
