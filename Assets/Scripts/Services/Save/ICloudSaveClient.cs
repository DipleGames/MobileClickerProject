using System;

/// <summary>
/// 저장 동기화 흐름에서 사용하는 클라우드 읽기와 조건부 쓰기 계약이다.
/// </summary>
public interface ICloudSaveClient
{
    /// <summary>
    /// 계정 저장을 읽고 서버 충돌은 전달받은 선택 함수로 처리한다.
    /// </summary>
    void Read(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict, Func<bool> isActive);

    /// <summary>
    /// 서버 원문이 예상과 일치하면 기록하고 성공 여부와 충돌 여부를 전달한다.
    /// </summary>
    void Write(string expectedJson, string json, Action<bool, bool> completed, Func<bool> isActive);
}
