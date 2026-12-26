/// <summary>공지 또는 보상 한 건을 첨부한 전체 우편이다. ID 0은 공지 전용이다.</summary>
public sealed class InboxMessage
{
    public int Id { get; }
    public string Title { get; }
    public string Body { get; }
    public PlayerReward Reward { get; }

    /// <summary>검사한 본문과 지급 정보를 한 메시지로 고정한다.</summary>
    internal InboxMessage(string title, string body, int id, PlayerReward reward)
    {
        Id = id;
        Title = title;
        Body = body;
        Reward = reward;
    }

    /// <summary>글의 수정이나 우편 보상 변경 여부를 비교한다.</summary>
    internal bool HasSameContent(InboxMessage other)
    {
        return other != null && Id == other.Id && Title == other.Title && Body == other.Body &&
            Reward.Type == other.Reward.Type && Reward.Item == other.Reward.Item && Reward.Amount == other.Reward.Amount;
    }
}
