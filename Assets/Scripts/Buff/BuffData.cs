using System;

[Serializable]
public class BuffData
{
    public BuffType buffType; // 저장한 축복 종류다.
    public long expiresAtUtcTicks; // 오프라인에서도 경과하는 UTC 만료 시각이다.
}
