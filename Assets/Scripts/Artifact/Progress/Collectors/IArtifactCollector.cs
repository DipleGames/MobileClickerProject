using System;

/// <summary>진행도 저장과 분리해 게임 이벤트의 구독 수명을 관리한다.</summary>
internal interface IArtifactCollector
{
    /// <summary>담당 이벤트를 진행도 기록 함수에 연결한다.</summary>
    void Subscribe(Action<ArtifactEvent> record);

    /// <summary>구독 당시의 대상에서 이벤트를 해제한다.</summary>
    void Unsubscribe();
}
