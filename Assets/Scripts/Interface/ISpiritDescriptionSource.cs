/// <summary>발동 조건에 따라 달라지는 설명의 자리표시자를 실제 전투 설정으로 채운다.</summary>
public interface ISpiritDescriptionSource
{
    /// <summary>이 조건이 소유한 수치만 설명 원문에 반영한다.</summary>
    string FormatDescription(string template);
}
