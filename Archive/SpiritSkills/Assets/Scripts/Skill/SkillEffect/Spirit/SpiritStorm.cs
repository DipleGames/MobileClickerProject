using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritStorm")]
public sealed class SpiritStorm : SpiritSkillEffect
{
    public override int HitCount => CalculateHitCount(StatManager.Instance.Spirit.AttackInterval.CurrentValue.ToDouble());

    /// <summary>전투와 전투력 계산에서 같은 공격 간격으로 폭풍의 타격 수를 구한다.</summary>
    public static int CalculateHitCount(double attackInterval)
    {
        return Mathf.Clamp(Mathf.RoundToInt((float)(3d / attackInterval)), 1, 10);
    }

    /// <summary>시전 시 정령 공격 간격으로 타격 수를 정하고 정령 스킬 직격 요청을 타격마다 전달한다.</summary>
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
            monster.ApplyDamage(DamageRequest.CreateSkill(damage, DamageSource.SpiritSkill));
        });
    }
}
