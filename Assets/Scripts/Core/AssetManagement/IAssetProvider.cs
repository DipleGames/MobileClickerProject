using System;

/// <summary>게임의 편성 관리와 실제 로컬 에셋 로딩 방식을 분리한다.</summary>
public interface IAssetProvider
{
    /// <summary>비동기 요청을 시작하고 호출자가 반환할 핸들을 제공한다.</summary>
    IAssetHandle<T> Load<T>(string key) where T : UnityEngine.Object;
}

/// <summary>하나의 로컬 요청을 사용한 뒤 Dispose로 반환한다.</summary>
public interface IAssetHandle<out T> : IDisposable where T : UnityEngine.Object
{
    string Key { get; }
    bool IsReady { get; }
    bool HasFailed { get; }

    /// <summary>준비된 에셋을 받거나 아직 로드 중이면 완료를 기다린다.</summary>
    T GetAsset();
}
