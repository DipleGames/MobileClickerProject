using UnityEngine;

public enum ItemType
{
    [InspectorName("재료")] Material = 0,
    [InspectorName("소비 아이템")] Consumable = 1
}

/// <summary>프로필별 수량과 분리해 모든 화면에서 공유하는 아이템 정의다.</summary>
[CreateAssetMenu(menuName = "Item/Item Config")]
public sealed class ItemConfig : ScriptableObject
{
    [SerializeField, Min(1)] private int _itemId; // 출시 후 변경하거나 재사용하지 않는 저장 ID다.
    [SerializeField] private string _displayName; // 보상표와 아이템 목록에 표시할 이름이다.
    [SerializeField] private Sprite _icon; // 아이템을 나타내는 공통 아이콘이다.
    [SerializeField, TextArea, Tooltip("재련석 설명에서 {bonus}는 연결한 효과의 확률 보정값입니다.")]
    private string _description; // 사용 방법과 효과를 표시할 문구다.
    [SerializeField] private ItemType _type; // 재료는 해당 기능에서, 소비 아이템은 인벤토리에서 사용한다.
    [SerializeField] private ItemEffect _effect; // 직접 소비하거나 재료로 사용할 때 해당 기능에서 읽을 효과다.

    public int ItemId => _itemId;
    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public string Description => _effect != null ? _effect.FormatDescription(_description) : _description;
    public ItemType Type => _type;
    public ItemEffect Effect => _effect;
    public bool IsValid => _itemId > 0 && !string.IsNullOrWhiteSpace(_displayName) && _icon != null &&
        ((_type == ItemType.Material && !(_effect is IConsumableEffect)) ||
         (_type == ItemType.Consumable && _effect is IConsumableEffect));
}
