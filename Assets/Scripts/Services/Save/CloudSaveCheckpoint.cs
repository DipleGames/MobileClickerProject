using System;

/// <summary>
/// 계정별 백업이 클라우드와 마지막으로 일치했던 진행을 식별한다.
/// </summary>
[Serializable]
internal sealed class CloudSaveCheckpoint
{
    public string contentHash; // 마지막 조회에서 선택한 진행의 해시이며 서버 반영 확정을 뜻하지 않는다.
    public int hashFormat; // 비교 알고리즘 버전이며 저장 진행 번호가 아니다.
    public string pendingContentHash; // SDK 요청 전 기록하며 조회로 일치가 확인되기 전까지 보존한다.
}
