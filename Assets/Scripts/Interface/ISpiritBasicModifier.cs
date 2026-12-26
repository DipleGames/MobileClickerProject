/// <summary>추가타 대신 본체의 일반 공격 주기와 투사체를 바꾼다.</summary>
public interface ISpiritBasicModifier : ISpiritAbilityTrigger
{
    /// <summary>현재 증폭을 반영한 한 발의 정보를 만든다.</summary>
    SpiritBasicShot CreateShot(double rate);

    /// <summary>발사 직전까지의 정규화된 진행률에 맞춰 표시한다.</summary>
    void UpdateWindup(SpiritAbilityGraphic effects, float progress);
}
