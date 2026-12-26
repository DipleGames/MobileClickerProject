/// <summary>공유 설정에서 장착한 정령 전용의 발동 상태를 만든다.</summary>
public interface ISpiritAbilityTrigger
{
    /// <summary>중첩과 지속 시간이 다른 전투나 다른 정령에 공유되지 않도록 새 상태를 반환한다.</summary>
    SpiritAbilityState CreateState();
}
