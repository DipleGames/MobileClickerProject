using System;

/// <summary>
/// 계정별 백업이 클라우드와 마지막으로 일치했던 진행을 식별한다.
/// </summary>
[Serializable]
internal sealed class CloudSaveCheckpoint
{
    public string contentHash; // 저장 시각을 제외한 클라우드 진행 해시
}
